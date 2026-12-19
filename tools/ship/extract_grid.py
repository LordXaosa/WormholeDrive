"""Streams a Space Engineers 2 grid.json (hundreds of MB) into a compact block list: definition index, position (m),
orientation (quaternion), paint colour (HSV offsets). Reads only; the file is data.
    python extract_grid.py <grid.json> <ship_defs.json> <out.npz>"""
import json, re, sys
import numpy as np

src, defs_path, out = sys.argv[1:4]
defs = json.load(open(defs_path))
order = list(defs.keys())
index = {g: i for i, g in enumerate(order)}
num = re.compile(r'"([XYZW])":\s*(-?[0-9.eE+-]+)')
rows = []
cur = None
section = None
with open(src, encoding="utf-8") as h:
    for line in h:
        s = line.strip()
        if s.startswith('"Definition": "'):
            if cur and "p" in cur:
                rows.append(cur)
            g = s[15:51]
            cur = {"d": index.get(g, -1)}
            section = None
        elif cur is None:
            continue
        elif s.startswith('"Position"'):
            section = "p"; cur["p"] = {}
        elif s.startswith('"Orientation"'):
            section = "q"; cur["q"] = {}
        elif s.startswith('"Values"') and '"Color"' not in s:
            section = "c"; cur["c"] = {}
        elif s.startswith('"EulerHint"') or s.startswith('"BuildProgress"'):
            section = None
        else:
            m = num.match(s)
            if m and section in ("p", "q", "c") and m.group(1) not in cur[section]:
                cur[section][m.group(1)] = float(m.group(2))
    if cur and "p" in cur:
        rows.append(cur)

rows = [r for r in rows if r["d"] >= 0 and not defs[order[r["d"]]]["file"].startswith("Content/System/")]
d = np.array([r["d"] for r in rows], np.int16)
p = np.array([[r["p"].get(k, 0) for k in "XYZ"] for r in rows], np.float32)
q = np.array([[r.get("q", {}).get(k, 0 if k != "W" else 1) for k in "XYZW"] for r in rows], np.float32)
c = np.array([[r.get("c", {}).get(k, 0) for k in "XYZ"] for r in rows], np.float32)
np.savez_compressed(out, d=d, p=p, q=q, c=c, order=np.array(order))
print(len(rows), "blocks; bounds", p.min(0), p.max(0))
cols, counts = np.unique(np.round(c, 2), axis=0, return_counts=True)
for i in np.argsort(-counts)[:10]:
    print("colour", cols[i], counts[i])
