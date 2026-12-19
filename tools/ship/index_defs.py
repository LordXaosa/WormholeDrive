"""Maps every definition GUID in the game's Vanilla content to its .def file (one pass), and prints the block types a
grid uses with their counts and files.  python index_defs.py <Vanilla folder> <defs counts file>"""
import json, os, re, sys
vanilla, counts = sys.argv[1], sys.argv[2]
guid = re.compile(r'"Guid":\s*"([0-9a-f-]{36})"')
index = {}
for root, _, files in os.walk(os.path.join(vanilla, "Content")):
    for f in files:
        if f.endswith(".def"):
            p = os.path.join(root, f)
            try:
                with open(p, encoding="utf-8", errors="ignore") as h:
                    m = guid.search(h.read(4096))
            except OSError:
                continue
            if m:
                index.setdefault(m.group(1), p)
out = {}
for line in open(counts):
    n, g = line.split()
    p = index.get(g)
    out[g] = {"count": int(n), "file": os.path.relpath(p, vanilla).replace("\\", "/") if p else None}
    print(f"{int(n):7d} {g} {out[g]['file']}")
json.dump(out, open(os.path.join(os.path.dirname(counts), "ship_defs.json"), "w"), indent=1)
