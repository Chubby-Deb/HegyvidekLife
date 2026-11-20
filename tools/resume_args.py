#!/usr/bin/env python3
"""Print the JSON `args` for relaunching the build workflow: which stages are already done.
Usage: python3 tools/resume_args.py   ->  {"done": [...], "reviewDry": false}
"""
import glob, json, os
P = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
done, dry = [], False
for f in sorted(glob.glob(os.path.join(P, 'docs', 'state', '*.json'))):
    try:
        d = json.load(open(f))
    except Exception:
        continue
    if d.get('status') == 'done':
        k = os.path.basename(f)[:-5]
        done.append(k)
        if k.startswith('review_') and d.get('confirmed') == 0:
            dry = True
print(json.dumps({'done': done, 'reviewDry': dry}))
