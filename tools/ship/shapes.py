"""Block shapes in a unit cell ([-0.5, 0.5] on each axis), as flat faces, built to match the armour family names.
Each shape is drawn in a canonical frame; build_mesh.py works out, from the ship itself, which of the 24 axis-aligned
turns of that frame the game means (the one where the shape's flat faces sit against neighbouring blocks)."""
import itertools
import numpy as np
from scipy.spatial import ConvexHull

CUBE = np.array([[x, y, z] for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)])


def wedge(height=1.0, base=-0.5):
    """Bottom (y = base) full, back (z = +0.5) up to base + height, sloping down to the front edge (z = -0.5)."""
    top = base + height
    return np.array([[x, base, z] for x in (-.5, .5) for z in (-.5, .5)] + [[x, top, .5] for x in (-.5, .5)])


def corner(height=1.0, base=-0.5):
    """A tetrahedron in the bottom-back-right corner."""
    top = base + height
    return np.array([[.5, base, .5], [-.5, base, .5], [.5, base, -.5], [.5, top, .5]])


def inv_corner(height=1.0, base=-0.5):
    """The cube with the corner opposite the corner block's apex cut off."""
    top = base + height
    pts = [[x, y, z] for x in (-.5, .5) for y in (base, top) for z in (-.5, .5)]
    return np.array([p for p in pts if not (p[0] == -.5 and p[1] == top and p[2] == -.5)])


def faces_of(points):
    hull = ConvexHull(points)
    groups = {}
    for simplex, eq in zip(hull.simplices, hull.equations):
        key = tuple(np.round(eq, 4))
        tri = points[simplex]
        if np.dot(np.cross(tri[1] - tri[0], tri[2] - tri[0]), eq[:3]) < 0:
            tri = tri[[0, 2, 1]]
        groups.setdefault(key, []).append(tri)
    return [(np.array(t), np.array(k[:3])) for k, t in groups.items()]


def full_faces(points):
    """Local axis directions on which the shape has a whole cell face."""
    out = []
    for axis in range(3):
        for sign in (-1, 1):
            on = points[np.isclose(points[:, axis], 0.5 * sign)]
            if len(on) >= 4:
                others = [a for a in range(3) if a != axis]
                span = on[:, others]
                if np.ptp(span[:, 0]) > 0.99 and np.ptp(span[:, 1]) > 0.99 and len(np.unique(np.round(span, 3), axis=0)) == 4:
                    d = np.zeros(3); d[axis] = sign
                    out.append(d)
    return out


SHAPES = {
    "cube": CUBE,
    "half": CUBE * [1, .5, 1] + [0, -.25, 0],
    "slope": wedge(),
    "half_long_slope": wedge(0.5),
    "half_tall_slope": wedge(1.0) * [1, 1, 1],            # refined by calibration like the others
    "wide_half_slope": wedge(0.5, 0.0),
    "corner": corner(),
    "inv_corner": inv_corner(),
    "corner_tip": corner(0.5),
    "corner_base": inv_corner(0.5),
}

TURNS = [np.array(m) for m in set(
    tuple(map(tuple, np.array(p) * np.array(s)[:, None]))
    for p in itertools.permutations(np.eye(3).tolist()) for s in itertools.product((-1, 1), repeat=3))
    if np.isclose(np.linalg.det(np.array(m)), 1)]
assert len(TURNS) == 24
