"""One-pass report of what each team agent posted after a timestamp. Usage: python3 -I team_activity.py <since_epoch>"""
import json, subprocess, sys, pathlib
T0 = int(sys.argv[1])
team = [l.rstrip("\n").split("\t") for l in open(pathlib.Path(__file__).with_name("team.tsv"))]
def buzz(*a):
    r = subprocess.run(["perl", "-e", "alarm 40; exec @ARGV", "buzz", *a], capture_output=True, text=True)
    try:
        d = json.loads(r.stdout); return d.get("messages", d) if isinstance(d, dict) else d
    except Exception:
        return []
for ch, cid, name, pk in team:
    msgs = [m for m in buzz("messages", "get", "--channel", cid, "--limit", "40") if m["created_at"] > T0]
    seen = {m["id"] for m in msgs}
    for m in list(msgs):
        for x in buzz("messages", "thread", "--channel", cid, "--event", m["id"]):
            if x["created_at"] > T0 and x["id"] not in seen:
                seen.add(x["id"]); msgs.append(x)
    mine = sorted([m for m in msgs if m["pubkey"] == pk], key=lambda m: m["created_at"])
    others = len(msgs) - len(mine)
    print(f"== {name} (#{ch}): {len(mine)} own msgs, {others} other msgs since T0")
    for m in mine[-3:]:
        print(f"   +{m['created_at']-T0}s: {m['content'][:700].replace(chr(10),' / ')}")
