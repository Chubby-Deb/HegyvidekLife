#!/usr/bin/env python3
"""Bridge from the Claude Code workflow to the non-Claude agents of the educational layer.

Usage (prompt on stdin):
  python3 -I tools/ext/call_model.py <provider> [--model ID] [--system TEXT] [--temperature T]
  python3 -I tools/ext/call_model.py <provider> --list          # print the provider's model ids
  python3 -I tools/ext/call_model.py leonardo --out DIR [--model ID] [--width W --height H] [--n N]

Providers: deepseek, xai, perplexity (OpenAI-compatible chat), leonardo (image generation).
Keys are read from the macOS Keychain, service "hegyvidek-<provider>", account = $USER. The user adds them
once, without ever showing them to an agent:
  security add-generic-password -U -s hegyvidek-deepseek -a "$USER" -w
(-w as the last flag makes `security` prompt for the key.)
Default models come from docs/edu/models.json ({"deepseek": "<id>", ...}); --model overrides.
Chat output is one JSON object: {"provider", "model", "content", "citations"}.
Exit codes: 2 = key missing (stage is BLOCKED, not failed), 3 = no model configured, 1 = API error.
Standard library only.
"""
import argparse
import json
import os
import pathlib
import subprocess
import sys
import time
import urllib.error
import urllib.request
import ssl


def _ssl_context():
    # python.org builds ship without CA certificates; fall back to certifi or the macOS system bundle.
    try:
        import certifi
        return ssl.create_default_context(cafile=certifi.where())
    except ImportError:
        return ssl.create_default_context(cafile='/etc/ssl/cert.pem')

ROOT = pathlib.Path(__file__).resolve().parents[2]
MODELS_FILE = ROOT / "docs" / "edu" / "models.json"

CHAT = {
    "deepseek": ("https://api.deepseek.com/chat/completions", "https://api.deepseek.com/models"),
    "xai": ("https://api.x.ai/v1/chat/completions", "https://api.x.ai/v1/models"),
    "perplexity": ("https://api.perplexity.ai/chat/completions", None),
    # One OpenRouter key reaches DeepSeek, xAI Grok and Perplexity Sonar (ids checked 2026-11-18).
    "openrouter": ("https://openrouter.ai/api/v1/chat/completions", "https://openrouter.ai/api/v1/models"),
}
# Roles -> (provider, models.json key). `--role coder` etc. picks the provider and model together.
ROLES = {"coder": "role_coder", "tester": "role_tester", "grounding": "role_grounding", "reviewer": "role_reviewer", "critic": "role_critic"}
LEO = "https://cloud.leonardo.ai/api/rest/v1"


def key(provider):
    r = subprocess.run(
        ["security", "find-generic-password", "-s", f"hegyvidek-{provider}", "-a", os.environ.get("USER", ""), "-w"],
        capture_output=True, text=True)
    if r.returncode != 0 or not r.stdout.strip():
        print(json.dumps({"provider": provider, "status": "BLOCKED",
                          "reason": f"no Keychain item hegyvidek-{provider}"}))
        sys.exit(2)
    return r.stdout.strip()


def http(method, url, k, body=None, timeout=600):
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(url, data=data, method=method, headers={
        "Authorization": f"Bearer {k}", "Content-Type": "application/json", "Accept": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=timeout, context=_ssl_context()) as resp:
            return json.loads(resp.read().decode())
    except urllib.error.HTTPError as e:
        print(json.dumps({"status": "ERROR", "http": e.code, "body": e.read().decode()[:2000]}))
        sys.exit(1)


def default_model(provider):
    try:
        return json.loads(MODELS_FILE.read_text()).get(provider)
    except (FileNotFoundError, json.JSONDecodeError):
        return None


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("provider", nargs="?", choices=[*CHAT, "leonardo"])
    ap.add_argument("--role", choices=list(ROLES))
    ap.add_argument("--model")
    ap.add_argument("--system")
    ap.add_argument("--image", action="append", default=[], help="image file to attach (repeatable; vision models only)")
    ap.add_argument("--temperature", type=float)
    ap.add_argument("--list", action="store_true")
    ap.add_argument("--out")
    ap.add_argument("--width", type=int, default=1024)
    ap.add_argument("--height", type=int, default=1024)
    ap.add_argument("--n", type=int, default=1)
    a = ap.parse_args()
    if a.role:
        spec = default_model(ROLES[a.role]) or ""
        if "|" not in spec:
            print(json.dumps({"role": a.role, "status": "NO_MODEL",
                              "reason": f"set {ROLES[a.role]} as 'provider|model' in {MODELS_FILE}"}))
            sys.exit(3)
        a.provider, role_model = spec.split("|", 1)
        a.model = a.model or role_model
    if not a.provider:
        ap.error("give a provider or --role")
    k = key(a.provider)

    if a.provider == "leonardo":
        if a.list:
            print(json.dumps(http("GET", f"{LEO}/platformModels", k), indent=1))
            return
        model = a.model or default_model("leonardo")
        if not a.out:
            sys.exit("leonardo needs --out DIR")
        prompt = sys.stdin.read().strip()
        body = {"prompt": prompt, "width": a.width, "height": a.height, "num_images": a.n}
        if model:
            body["modelId"] = model
        gen = http("POST", f"{LEO}/generations", k, body)["sdGenerationJob"]["generationId"]
        for _ in range(60):
            time.sleep(5)
            g = http("GET", f"{LEO}/generations/{gen}", k)["generations_by_pk"]
            if g.get("status") == "COMPLETE":
                out = pathlib.Path(a.out)
                out.mkdir(parents=True, exist_ok=True)
                files = []
                for i, img in enumerate(g.get("generated_images", [])):
                    p = out / f"{gen}_{i}.png"
                    urllib.request.urlretrieve(img["url"], p)
                    files.append(str(p))
                (out / f"{gen}.json").write_text(json.dumps({"prompt": prompt, "model": model, "files": files}, indent=1))
                print(json.dumps({"provider": "leonardo", "generationId": gen, "files": files}))
                return
            if g.get("status") == "FAILED":
                print(json.dumps({"status": "ERROR", "generationId": gen}))
                sys.exit(1)
        print(json.dumps({"status": "ERROR", "reason": "timeout", "generationId": gen}))
        sys.exit(1)

    url, list_url = CHAT[a.provider]
    if a.list:
        if not list_url:
            print(json.dumps({"provider": a.provider, "note": "no model-list endpoint; see the provider's docs"}))
            return
        print(json.dumps([m["id"] for m in http("GET", list_url, k).get("data", [])]))
        return
    model = a.model or default_model(a.provider)
    if not model:
        print(json.dumps({"provider": a.provider, "status": "NO_MODEL",
                          "reason": f"set {a.provider} in {MODELS_FILE} or pass --model"}))
        sys.exit(3)
    text = sys.stdin.read()
    if a.image:
        import base64, mimetypes
        parts = [{"type": "text", "text": text}]
        for f in a.image:
            mt = mimetypes.guess_type(f)[0] or "image/png"
            b64 = base64.b64encode(pathlib.Path(f).read_bytes()).decode()
            parts.append({"type": "image_url", "image_url": {"url": f"data:{mt};base64,{b64}"}})
        user = {"role": "user", "content": parts}
    else:
        user = {"role": "user", "content": text}
    msgs = ([{"role": "system", "content": a.system}] if a.system else []) + [user]
    body = {"model": model, "messages": msgs}
    if a.temperature is not None:
        body["temperature"] = a.temperature
    r = http("POST", url, k, body)
    msg = r["choices"][0]["message"]
    print(json.dumps({"provider": a.provider, "model": r.get("model", model),
                      "content": msg.get("content"),
                      # Perplexity direct: citations/search_results; via OpenRouter: message.annotations (url_citation)
                      "citations": r.get("citations") or r.get("search_results") or msg.get("annotations") or []},
                     ensure_ascii=False))


if __name__ == "__main__":
    main()
