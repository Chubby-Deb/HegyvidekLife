"""Run the free vision critic on each downloaded KartaView photo. Resumable: skips photos already in critic.json."""
import json, os, subprocess, sys
W = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(W, '../../../..'))
P = json.load(open(f'{W}/kv.json'))
out_p = f'{W}/critic.json'; out = json.load(open(out_p)) if os.path.exists(out_p) else {}
PROMPT = """Street-level photo of Böszörményi út, Budapest (taken {date}). Identify the STREET TREES (trees growing in the sidewalk or verge along the road, not in gardens behind fences) that are clearly visible.
Allowed answers ONLY: Robinia pseudoacacia; Styphnolobium japonicum; Tilia tomentosa; Tilia sp.; Fraxinus sp.; Acer sp.; Celtis sp.; Aesculus hippocastanum; Populus nigra 'Italica'; unknown. If a tree clearly is something else, write OTHER: <name> and the cue.
Robinia and Styphnolobium both have pinnate leaves: only separate them if you see a decisive cue (Robinia: thorny twigs, deeply furrowed grey-brown criss-cross bark, white hanging flower racemes in May; Styphnolobium: smooth green twigs, upright creamy panicles in July-August, green bead-like pods). Otherwise answer "pinnate: Robinia or Styphnolobium" and confidence low.
Say "unknown" whenever unsure. Do not guess.
Answer as JSON only: {{"trees":[{{"side":"left|right","distance":"near(<10m)|mid(10-20m)|far(>20m)","species":"...","confidence":"high|medium|low","cues":"leaf/bark/crown/flower cues seen"}}]}}"""
for pid, p in P.items():
    img = f'{W}/img/{pid}.jpg'
    if pid in out or not os.path.exists(img): continue
    date = (p.get('shotDate') or p['dateAdded'])[:10]
    r = subprocess.run([sys.executable, f'{ROOT}/tools/ext/call_model.py', '--role', 'critic', '--image', img],
                       input=PROMPT.format(date=date), capture_output=True, text=True, cwd=ROOT)
    try: c = json.loads(r.stdout)['content']
    except Exception: c = 'ERROR ' + (r.stdout + r.stderr)[-300:]
    out[pid] = {'date': date, 'heading': p['heading'], 'raw': c, 'model': (json.loads(r.stdout).get('model') if r.stdout.startswith('{') else None)}
    json.dump(out, open(out_p, 'w'), ensure_ascii=False, indent=1)
    print(pid, date, c[:200].replace('\n', ' '), flush=True)
