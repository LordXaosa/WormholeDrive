"""Adds the ship's control seats to ship.json (for the preview's bridge views): where each sits, in the mesh's own
centred metres, and which way it faces. Reads the grid.json the ship came from; reads only, the file is data.
    python seats.py <grid.json> <ship_defs.json> <ship.json>"""
import json, re, sys
import numpy as np

src, defs_path, ship_path = sys.argv[1:4]
defs = json.load(open(defs_path))
seat_defs = {g for g, v in defs.items() if "ControlSeat" in (v["file"] or "")}
num = re.compile(r'"([XYZW])":\s*(-?[0-9.eE+-]+)')
found, cur, section = [], None, None
with open(src, encoding="utf-8") as h:
    for line in h:
        s = line.strip()
        if s.startswith('"Definition": "'):
            cur = {"p": {}, "q": {}} if s[15:51] in seat_defs else None
            section = None
            continue
        if cur is None:
            continue
        if s.startswith('"Position"'):
            section = "p"
        elif s.startswith('"Orientation"'):
            section = "q"
        elif s.startswith('"EulerHint"'):
            section = None
        else:
            m = num.match(s)
            if m and section and m.group(1) not in cur[section]:
                cur[section][m.group(1)] = float(m.group(2))
        if section == "q" and len(cur["q"]) == 4:
            found.append(cur)
            cur = None

ship = json.load(open(ship_path))
centre = np.array(ship["centre"])
seats = []
for f in found:
    x, y, z, w = (f["q"][k] for k in "XYZW")
    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    pos = np.array([f["p"][k] for k in "XYZ"]) - centre
    seats.append({"pos": pos.round(3).tolist(), "forward": (R @ [0, 0, -1]).round(3).tolist(), "up": (R @ [0, 1, 0]).round(3).tolist()})
seats.sort(key=lambda s: (s["pos"][2], s["pos"][0]))
ship["seats"] = seats
json.dump(ship, open(ship_path, "w"))
print(len(seats), "seats:", [s["pos"] for s in seats])
