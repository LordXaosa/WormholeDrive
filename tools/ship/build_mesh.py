"""Turns a ship's block list (extract_grid.py) into one mesh for the browser preview: each block's shape, oriented as the
game orients it, painted its colour, with faces pressed against neighbouring cubes left out.
    python build_mesh.py <blocks.npz> <ship_defs.json> <out folder>
Writes ship.bin (float32 positions, int8 normals, uint8 colours and material) and ship.json (counts, bounds)."""
import json, os, re, sys
import numpy as np
from shapes import SHAPES, TURNS, faces_of

blocks, defs_path, out = sys.argv[1:4]
data = np.load(blocks)
d, p, q, c, order = data["d"], data["p"].astype(float), data["q"].astype(float), data["c"].astype(float), list(data["order"])
defs = json.load(open(defs_path))

FAMILY = [("Armors/Cube/", "cube"), ("Armors/Half Long Slope/", "half_long_slope"), ("Armors/Half/", "half"),
          ("Armors/Slope/", "slope"), ("Armors/HalfTallSlope/", "half_tall_slope"), ("Armors/WideHalfSlope/", "wide_half_slope"),
          ("Armors/WideHalfCornerTip/", "corner_tip"), ("Armors/WideHalfCornerBase/", "corner_base"),
          ("Armors/Inverted Corner/", "inv_corner"), ("Armors/Corner/", "corner"), ("Armors/LongSlopeCornerTip/", "corner_tip"),
          ("Armors/LongSlopeInvertedCornerTip/", "corner_base"), ("Armors/LongSlopeInvertedCornerBase/", "corner_base"),
          ("Armors/Long Slope Corner Base/", "corner_base"), ("DetailingBlocks/Cube/", "cube"), ("DetailingBlocks/Slope/", "slope"),
          ("DetailingBlocks/Corner/", "corner"), ("DetailingBlocks/InvertedCorner/", "inv_corner")]
SKIP = ("Pillars/", "Handrail/", "Catwalks/", "Stairs/", "CoverWalls/", "Button/", "ControlSeat/", "Truss/", "System/")


def kind(path):
    """(shape, size in m, material): material 0 hull, 1 light, 2 glass, 3 engine."""
    size = float(re.search(r"/(\d+)/", path).group(1)) / 100 if re.search(r"/(\d+)/", path) else 2.5
    for key, shape in FAMILY:
        if key in path:
            return shape, size, 0
    if any(k in path for k in SKIP):
        return None, size, 0
    material = 1 if "Lights/" in path else 2 if "Windows/" in path else 3 if "Thrusters/" in path else 0
    return "cube", size, material


kinds = [kind(defs[g]["file"] or "") for g in order]

# Rotation matrices of the blocks (quaternion x, y, z, w), snapped to the grid's axes.
x, y, z, w = q.T
R = np.stack([np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], -1),
              np.stack([2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], -1),
              np.stack([2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], -1)], 1)
R = np.round(R)

# Which 0.5 m cells are filled, and which are filled by whole cubes.
CELL = 0.5
def cell_keys(points):
    k = np.floor(points / CELL + 1e-4).astype(np.int64) + 4096
    return (k[..., 0] << 26) | (k[..., 1] << 13) | k[..., 2]

filled, cubes, glass = [], [], []
for i, (shape, size, material) in enumerate(kinds):
    sel = np.where(d == i)[0]
    if shape is None or len(sel) == 0 or size < CELL:
        continue
    n = int(round(size / CELL))
    offs = (np.stack(np.meshgrid(*[np.arange(n)] * 3, indexing="ij"), -1).reshape(-1, 3) - (n - 1) / 2) * CELL
    keys = cell_keys(p[sel][:, None, :] + offs[None]).ravel()
    filled.append(keys)
    # Windows are see-through: the faces behind them must stay, so they don't count as cubes that hide faces.
    if shape == "cube" and material == 2:
        glass.append(keys)
    elif shape == "cube":
        cubes.append(keys)
filled = np.unique(np.concatenate(filled))
cubes = np.unique(np.concatenate(cubes))
glass = np.unique(np.concatenate(glass)) if glass else np.zeros(0, np.int64)
cubes_or_glass = np.unique(np.concatenate([cubes, glass]))
def occupied(points, table):
    k = cell_keys(points)
    pos = np.searchsorted(table, k)
    return (pos < len(table)) & (table[np.minimum(pos, len(table) - 1)] == k)

# Calibrate each family's frame: the turn whose cell-boundary faces press against filled cells most.
turn_of = {}
for shape in sorted({k[0] for k in kinds if k[0] and k[0] != "cube"}):
    sel = np.where(np.isin(d, [i for i, k in enumerate(kinds) if k[0] == shape and abs(k[1] - 0.5) < 1e-6]))[0]
    if len(sel) == 0:
        sel = np.where(np.isin(d, [i for i, k in enumerate(kinds) if k[0] == shape]))[0]
    faces = faces_of(SHAPES[shape])
    contact = []
    for tris, normal in faces:
        axis = np.argmax(np.abs(normal))
        if abs(abs(normal[axis]) - 1) < 1e-6 and np.allclose(tris[..., axis], 0.5 * np.sign(normal[axis])):
            area = 0.5 * np.linalg.norm(np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0]), axis=1).sum()
            contact.append((normal, area))
    slanted = [n for _, n in faces if np.max(np.abs(n)) < 0.999]
    size = kinds[d[sel[0]]][1]
    best = None
    for t, T in enumerate(TURNS):
        score = 0.0
        for normal, area in contact:
            dirs = np.einsum("nij,j->ni", R[sel], T @ normal)
            score += area * occupied(p[sel] + dirs * size, filled).sum()
        for normal in slanted:          # a slanted face should look out into open space
            dirs = np.round(np.einsum("nij,j->ni", R[sel], T @ normal))
            score -= 0.5 * occupied(p[sel] + dirs * size, filled).sum()
        if best is None or score > best[0]:
            best = (score, t)
    turn_of[shape] = TURNS[best[1]]
    print(f"{shape:16} {len(sel):6d} blocks: turn {best[1]:2d}, contact score {best[0] / max(1, len(sel)):.2f}")
turn_of["cube"] = np.eye(3)

# Emit triangles.
pos_out, nrm_out, col_out = [], [], []
def hsv(h, s, v):
    v = 0.10 + 0.62 * v                      # the game's paint value, as a surface brightness
    i = np.floor(h * 6) % 6; f = h * 6 - np.floor(h * 6)
    p_, q_, t_ = v * (1 - s), v * (1 - f * s), v * (1 - (1 - f) * s)
    table = np.stack([np.stack([v, t_, p_], -1), np.stack([q_, v, p_], -1), np.stack([p_, v, t_], -1),
                      np.stack([p_, q_, v], -1), np.stack([t_, p_, v], -1), np.stack([v, p_, q_], -1)], 0)
    return table[i.astype(int), np.arange(len(h))]

for i, (shape, size, material) in enumerate(kinds):
    sel = np.where(d == i)[0]
    if shape is None or len(sel) == 0:
        continue
    T = turn_of[shape]
    rgb = hsv(c[sel, 0], c[sel, 1], c[sel, 2])
    if material == 1: rgb = np.full_like(rgb, 1.0)
    for tris, normal in faces_of(SHAPES[shape]):
        local = np.einsum("ij,ktj->kti", T, tris) * size
        n_local = T @ normal
        world = np.einsum("nij,ktj->nkti", R[sel], local) + p[sel][:, None, None, :]
        n_world = np.einsum("nij,j->ni", R[sel], n_local)
        keep = np.ones(len(sel), bool)
        axis = np.argmax(np.abs(normal))
        if size >= CELL and abs(abs(normal[axis]) - 1) < 1e-6 and np.allclose(tris[..., axis], 0.5 * np.sign(normal[axis])):
            # pressed against a cube: never seen (a pane also hides its faces against the next pane)
            keep = ~occupied(p[sel] + n_world * size, cubes_or_glass if material == 2 else cubes)
        if not keep.any():
            continue
        k = len(tris)
        pos_out.append(world[keep].reshape(-1, 3))
        nrm_out.append(np.repeat(n_world[keep], k * 3, axis=0))
        col_out.append(np.concatenate([np.repeat(rgb[keep], k * 3, axis=0), np.full((keep.sum() * k * 3, 1), material / 3)], 1))

P = np.concatenate(pos_out).astype(np.float32)
N = np.clip(np.round(np.concatenate(nrm_out) * 127), -127, 127).astype(np.int8)
C = np.clip(np.round(np.concatenate(col_out) * 255), 0, 255).astype(np.uint8)
centre = (P.min(0) + P.max(0)) / 2
P -= centre
os.makedirs(out, exist_ok=True)
with open(os.path.join(out, "ship.bin"), "wb") as f:
    f.write(P.tobytes()); f.write(np.concatenate([N, np.zeros((len(N), 1), np.int8)], 1).tobytes()); f.write(C.tobytes())
json.dump({"vertices": int(len(P)), "centre": centre.tolist(), "min": P.min(0).tolist(), "max": P.max(0).tolist(), "note": "derived from the user's own subscribed workshop ship, for their local preview only"},
          open(os.path.join(out, "ship.json"), "w"))
print(len(P) // 3, "triangles;", f"{os.path.getsize(os.path.join(out, 'ship.bin')) / 1e6:.1f} MB; size {P.max(0) - P.min(0)}")
