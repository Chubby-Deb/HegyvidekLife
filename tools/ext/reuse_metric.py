#!/usr/bin/env python3
"""Code-reuse metric for Hegyvidek Life (owner goal 2026-11-24: as much new code as possible built from existing GitHub code).

Counts non-blank C# lines:
  own    = Assets/Scripts/**/*.cs                      (written by our agents)
  reused = Assets/ThirdParty/**/*.cs                   (vendored GitHub code, LICENSE kept next to it)
         + Library/PackageCache/<pkg>/**/*.cs for every package in Packages/manifest.json whose source is a git URL
           or that is listed in team/code-reuse/REGISTRY.md (UPM packages added for reuse)
Usage: reuse_metric.py baseline   -> writes team/code-reuse/baseline.json (run once)
       reuse_metric.py            -> prints the reuse share of code added since the baseline
"""
import json, pathlib, sys, re, datetime
ROOT = pathlib.Path(__file__).resolve().parents[2]
BASE = ROOT / "team/code-reuse/baseline.json"

def lines(paths):
    n = 0
    for p in paths:
        try:
            n += sum(1 for l in p.read_text(errors="ignore").splitlines() if l.strip())
        except OSError:
            pass
    return n

def reuse_packages():
    man = json.loads((ROOT / "Packages/manifest.json").read_text()).get("dependencies", {})
    reg = (ROOT / "team/code-reuse/REGISTRY.md")
    listed = set(re.findall(r"`(com\.[\w.\-]+)`", reg.read_text())) if reg.exists() else set()
    return sorted(k for k, v in man.items() if "github.com" in str(v) or str(v).endswith(".git") or k in listed)

def count():
    own = lines((ROOT / "Assets/Scripts").rglob("*.cs"))
    vend = lines((ROOT / "Assets/ThirdParty").rglob("*.cs"))
    pk = {}
    cache = ROOT / "Library/PackageCache"
    for name in reuse_packages():
        dirs = [d for d in cache.glob(name + "*") if d.is_dir()] if cache.exists() else []
        pk[name] = lines(f for d in dirs for f in d.rglob("*.cs"))
    return {"own": own, "vendored": vend, "packages": pk, "reused": vend + sum(pk.values())}

if __name__ == "__main__":
    c = count()
    if sys.argv[1:] == ["baseline"]:
        c["date"] = datetime.date.today().isoformat()
        BASE.write_text(json.dumps(c, indent=1)); print(json.dumps(c)); sys.exit()
    b = json.loads(BASE.read_text())
    d_own, d_re = c["own"] - b["own"], c["reused"] - b["reused"]
    tot = max(d_own, 0) + max(d_re, 0)
    share = (max(d_re, 0) / tot) if tot else None
    print(json.dumps({"since": b["date"], "new_own_lines": d_own, "new_reused_lines": d_re,
                      "reuse_share": None if share is None else round(share, 3), "now": c}, indent=1))
