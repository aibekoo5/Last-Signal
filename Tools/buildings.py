"""Plans and pictures of the ruined buildings. Used by gen_levels.py (plans) and gen_art.py (pictures).

The buildings have no roofs: the storm took them, so the player sees from outside what is inside.
Plan:  H wall   W window   D door   G hole in the wall (walkable)   _ floor   . grass
"""
import math
import random
from PIL import Image, ImageColor, ImageDraw

T = 16                                          # pixels in a tile
DARK = (63, 38, 49, 255)

PLANS = {
    "cottage":   ("wood", ["HHHHHHHH", "H______H", "H______H", "H______G", "H______H", "HWHDDHWH"]),
    "ruin":      ("stone", ["HHHGGHHHH", "H_______H", "H_______H", "G_______H", "H_______G", "HWHHDDHHH"]),
    "warehouse": ("metal", ["HHHHHHHHHH", "H________H", "H________H", "H________G", "H________H", "HHHDDDDHHH"]),
    "shed":      ("wood", ["HHHHHH", "H____H", "H____G", "H____H", "HHDDHH"]),
    "bunker":    ("concrete", ["HHHHHHHH", "H______H", "H______H", "H______H", "HWHDDHWH"]),
    "tower":     ("stone", ["HHGHHHH", "H_____H", "H_____H", "H_____H", "G_____H", "H_____H", "HHDDHWH"]),
    "shop":      ("brick", ["HHHHHHHH", "H______H", "G______H", "H______H", "H______H", "HWWDDWWH"]),
    "yurt":      ("felt", [".HHHHHH.", "H______H", "H______H", "H______H", ".HHDDHH."]),
}

WALLS = {"wood": ("#b5713f", "#d89a5c", "#8a5030"), "stone": ("#8e93ac", "#b8bccb", "#6b7090"), "metal": ("#7d93a3", "#a9bcc8", "#5c7182"),
         "concrete": ("#a7a598", "#c9c7b8", "#7f7d74"), "brick": ("#b5533f", "#d97a5c", "#863a33"), "felt": ("#e6dcc4", "#f7f0de", "#c2b394")}

def rgb(c):
    return ImageColor.getrgb(c) + (255,) if isinstance(c, str) else c


def edge(im, colour=DARK):
    """Draws a dark line around everything that is not transparent."""
    src = im.copy(); s, d = src.load(), im.load()
    for y in range(im.height):
        for x in range(im.width):
            if s[x, y][3] == 0 and any(0 <= x + i < im.width and 0 <= y + j < im.height and s[x + i, y + j][3] for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                d[x, y] = colour
    return im


def blob(rng, cx, cy, r):
    """A ragged round hole."""
    n = 11
    return [(cx + math.cos(2 * math.pi * k / n) * r * rng.uniform(.65, 1.2), cy + math.sin(2 * math.pi * k / n) * r * rng.uniform(.65, 1.2)) for k in range(n)]


def wall_face(style, w, rng):
    base, light, dark = map(rgb, WALLS[style])
    im = Image.new("RGBA", (w, T), base); d = ImageDraw.Draw(im)
    if style == "wood":
        for y in range(0, T, 4):
            d.line([(0, y), (w, y)], fill=light); d.line([(0, y + 3), (w, y + 3)], fill=dark)
            for x in range(rng.randrange(9), w, 19): d.line([(x, y), (x, y + 2)], fill=dark)
    elif style in ("stone", "brick"):
        size = 9 if style == "stone" else 7
        for k, y in enumerate(range(0, T, 4)):
            d.line([(0, y + 3), (w, y + 3)], fill=dark)
            for x in range(-(k % 2) * size // 2, w, size):
                d.line([(x, y), (x, y + 2)], fill=dark)
                if rng.random() < .35: d.rectangle([x + 1, y, x + size - 1, y + 1], fill=light)
    elif style == "metal":
        for x in range(0, w, 4): d.line([(x, 0), (x, T)], fill=light); d.line([(x + 3, 0), (x + 3, T)], fill=dark)
    elif style == "concrete":
        d.rectangle([0, 10, w, 12], fill="#d8b04a")
        for x in range(0, w, 8): d.polygon([(x, 12), (x + 3, 10), (x + 6, 10), (x + 3, 12)], fill=DARK)
    else:
        d.rectangle([0, 4, w, 8], fill="#c4473a")
        for x in range(0, w, 8): d.polygon([(x, 6), (x + 3, 4), (x + 6, 6), (x + 3, 8)], fill="#f2c14e")
    if style in ("metal", "concrete", "stone"):
        for _ in range(w // 28):                                    # rust and dirt
            x, y = rng.randrange(w), rng.randrange(2, 10)
            d.rectangle([x, y, x + rng.randrange(2, 5), y + rng.randrange(2, 5)], fill="#a0603c" if style == "metal" else dark)
    d.line([(0, 0), (w, 0)], fill=light); d.line([(0, 1), (w, 1)], fill=light); d.line([(0, T - 1), (w, T - 1)], fill=dark)
    return im


def floor(style, w, h, rng):
    if style in ("wood", "felt", "brick"):
        im = Image.new("RGBA", (w, h), "#b98a60"); d = ImageDraw.Draw(im)
        for y in range(0, h, 5):
            d.line([(0, y), (w, y)], fill="#96683f")
            for x in range(rng.randrange(20), w, 27): d.line([(x, y), (x, y + 4)], fill="#96683f")
        for _ in range(w * h // 2200):                              # missing boards
            x, y = rng.randrange(w - 12), rng.randrange(h // 5 - 1) * 5
            d.rectangle([x, y + 1, x + rng.randrange(6, 14), y + 4], fill="#5f4432")
    else:
        im = Image.new("RGBA", (w, h), "#a09a94"); d = ImageDraw.Draw(im)
        for x in range(0, w, 16): d.line([(x, 0), (x, h)], fill="#89827e")
        for y in range(0, h, 16): d.line([(0, y), (w, y)], fill="#89827e")
        for _ in range(w * h // 1800):                              # cracks
            x, y = rng.randrange(w), rng.randrange(h)
            d.line([(x, y), (x + rng.randrange(-5, 6), y + 4), (x + rng.randrange(-8, 9), y + 9)], fill="#6f6966")
    return im


def stones(d, rng, x, y, w, h, colours, count):
    for _ in range(count):
        a, b, s = x + rng.randrange(w), y + rng.randrange(h), rng.randrange(2, 6)
        d.rectangle([a - 1, b - 1, a + s + 1, b + s], fill=DARK); d.rectangle([a, b, a + s, b + s - 1], fill=rng.choice(colours))


def base(kind, theme):
    style, plan = PLANS[kind]
    rng = random.Random(kind)
    cols, rows = len(plan[0]), len(plan)
    w, h = cols * T, rows * T
    at = lambda c, r: plan[r][c] if 0 <= c < cols and 0 <= r < rows else "."
    ground = floor(style, w, h, rng)
    for r in range(rows):
        for c in range(cols):
            if plan[r][c] == ".": ground.paste((0, 0, 0, 0), (c * T, r * T, c * T + T, r * T + T))
    if kind == "yurt":
        d = ImageDraw.Draw(ground)
        d.ellipse([w // 2 - 24, h // 2 - 16, w // 2 + 24, h // 2 + 14], fill="#b23b3b"); d.ellipse([w // 2 - 18, h // 2 - 11, w // 2 + 18, h // 2 + 9], fill="#e0a83e")
        d.ellipse([w // 2 - 11, h // 2 - 7, w // 2 + 11, h // 2 + 5], fill="#b23b3b")

    walls = Image.new("RGBA", (w, h)); d = ImageDraw.Draw(walls)
    body, light, dark = map(rgb, WALLS[style])
    front, back = wall_face(style, w, rng), wall_face(style, w, rng)
    for r in range(rows):
        for c in range(cols):
            if plan[r][c] not in "HW": continue
            box = (c * T, r * T, c * T + T, r * T + T)
            if r in (0, rows - 1):
                walls.paste((back if r == 0 else front).crop((c * T, 0, c * T + T, T)), box[:2])
            else:                                                   # a side wall from above
                d.rectangle([c * T + (1 if c == 0 else 5), r * T, c * T + (10 if c == 0 else 14), r * T + T], fill=body)
                d.line([(c * T + (1 if c == 0 else 5), r * T), (c * T + (1 if c == 0 else 5), r * T + T)], fill=light)
    for c in range(cols):
        x, y = c * T, (rows - 1) * T
        if plan[-1][c] == "W":                                      # a broken or boarded window
            d.rectangle([x + 2, y + 3, x + 13, y + 11], fill=dark); d.rectangle([x + 3, y + 4, x + 12, y + 10], fill=DARK)
            if rng.random() < .5:
                d.line([(x + 2, y + 4), (x + 13, y + 10)], fill="#c98a4b", width=2); d.line([(x + 2, y + 9), (x + 13, y + 5)], fill="#9a5b3a", width=2)
            else:
                d.polygon([(x + 3, y + 10), (x + 6, y + 6), (x + 8, y + 10)], fill="#9fe0ff"); d.polygon([(x + 12, y + 4), (x + 12, y + 8), (x + 9, y + 4)], fill="#9fe0ff")

    # Broken places: holes next to the gaps and an uneven top of the walls.
    for r in range(rows):
        for c in range(cols):
            if plan[r][c] == "G": d.polygon(blob(rng, c * T + 8, r * T + 8, 12), fill=(0, 0, 0, 0))
    most = {"stone": 9, "felt": 4}.get(style, 6)
    for y in (0, (rows - 1) * T):
        cut = 3
        for x in range(0, w, 3):
            cut = max(0, min(most, cut + rng.choice((-3, -2, 0, 2, 3))))
            if cut and not (y and plan[-1][x // T] == "W"): d.rectangle([x, y, x + 2, y + cut - 1], fill=(0, 0, 0, 0))
    walls = edge(walls)
    ground.alpha_composite(walls)
    d = ImageDraw.Draw(ground)
    doors = [c for c in range(cols) if plan[-1][c] == "D"]
    x0, x1, y = doors[0] * T, doors[-1] * T + T - 1, (rows - 1) * T
    d.rectangle([x0, y, x1, y + T - 1], fill="#4a3440"); d.rectangle([x0, y + 12, x1, y + 15], fill="#7a5a48")
    d.rectangle([x0, y, x0 + 1, y + 15], fill=dark); d.rectangle([x1 - 1, y, x1, y + 15], fill=dark)

    rubble = [body, light, dark]
    for r in range(rows):
        for c in range(cols):
            if plan[r][c] == "G": stones(d, rng, c * T + 1, r * T + 2, 10, 10, rubble, 5)
    stones(d, rng, T + 3, T + 4, w - 2 * T - 8, h - 2 * T - 8, rubble, cols * 2)
    beams = Image.new("RGBA", (w, h)); bd = ImageDraw.Draw(beams)   # pieces of the fallen roof
    for _ in range(cols // 3 + 1):
        x, y = rng.randrange(T + 4, w - T - 36), rng.randrange(T + 14, h - T - 8)
        x2, y2 = x + rng.randrange(20, 34), y + rng.randrange(-8, 9)
        bd.line([(x, y), (x2, y2)], fill="#8a5030", width=4); bd.line([(x, y - 1), (x2, y2 - 1)], fill="#b5713f", width=1)
    ground.alpha_composite(edge(beams))
    if kind == "yurt":                                              # the walls follow the round roof
        dome = Image.new("1", (w, h)); dd = ImageDraw.Draw(dome)
        dd.pieslice([1, 0, w - 2, 2 * (rows - 1) * T - 20], 180, 360, fill=1); dd.rectangle([1, (rows - 1) * T - 11, w - 2, h], fill=1)
        round_base = Image.new("RGBA", (w, h)); round_base.paste(ground, (0, 0), dome)
        ground = edge(round_base); d = ImageDraw.Draw(ground)
    if theme == "forest":                                           # snow on the floor and on the walls
        for r in range(rows):
            for c in range(cols):
                if plan[r][c] == "G" or (rng.random() < .15 and plan[r][c] == "_"):
                    d.ellipse([c * T + rng.randrange(4), r * T + 5, c * T + 12 + rng.randrange(5), r * T + 13], fill="#e8f1fa")
        px, wx = ground.load(), walls.load()
        for x in range(w):
            for y0 in (0, (rows - 1) * T):
                y = next((y for y in range(y0, y0 + T) if wx[x, y][3] and wx[x, y] != DARK), None)
                if y is not None and px[x, y][3] and not x0 <= x <= x1:
                    for k in range(3): px[x, min(h - 1, y + k)] = rgb("#f4faff")
    elif theme == "valley":                                         # grass grows through the floor
        for _ in range(cols):
            x, y = rng.randrange(T, w - T - 4), rng.randrange(T, h - T - 3)
            d.rectangle([x, y, x + 3, y + 1], fill="#63a04a"); d.rectangle([x + 1, y - 2, x + 1, y], fill="#7cc25a")
    return ground


# ---------------------------------------------------------------- things outside: name -> width of the solid base in tiles

PROPS = {"car": 3, "pipes": 3, "excavator": 4, "bricks": 2, "watertower": 2, "pole": 1}


def prop(name, snow=False):
    size = {"car": (50, 32), "pipes": (46, 30), "excavator": (70, 52), "bricks": (34, 26), "watertower": (40, 72), "pole": (30, 62)}[name]
    im = Image.new("RGBA", size); d = ImageDraw.Draw(im); w, h = size
    if name == "car":
        d.rectangle([3, 13, 46, 24], fill="#a0603c"); d.rectangle([3, 13, 46, 15], fill="#c98a5c"); d.polygon([(12, 13), (17, 4), (34, 4), (39, 13)], fill="#8a5030")
        d.polygon([(15, 12), (19, 6), (25, 6), (25, 12)], fill=DARK); d.polygon([(27, 12), (27, 6), (32, 6), (36, 12)], fill=DARK)
        d.rectangle([5, 20, 12, 24], fill="#6f8797"); d.rectangle([44, 16, 46, 19], fill="#ffe27a")
        for x in (9, 35): d.ellipse([x, 20, x + 9, 29], fill=DARK); d.ellipse([x + 3, 23, x + 6, 26], fill="#8e93ac")
    elif name == "pipes":
        for x, y in ((2, 16), (14, 16), (26, 16), (8, 5), (20, 5)):
            d.ellipse([x, y, x + 12, y + 11], fill="#b8bccb"); d.ellipse([x + 3, y + 3, x + 9, y + 8], fill=DARK)
            d.line([(x + 12, y + 6), (x + 17, y + 6)], fill="#8e93ac", width=6)
    elif name == "excavator":
        d.rectangle([10, 38, 48, 49], fill="#5b5563"); d.rectangle([13, 41, 45, 46], fill=DARK)
        for x in range(14, 44, 8): d.ellipse([x, 41, x + 5, 46], fill="#8e93ac")
        d.rectangle([10, 24, 46, 37], fill="#f2b51d"); d.rectangle([10, 24, 46, 26], fill="#ffe27a"); d.rectangle([10, 34, 46, 37], fill="#c98a14")
        d.rectangle([28, 10, 45, 25], fill="#f2b51d"); d.rectangle([31, 13, 42, 22], fill=DARK); d.polygon([(32, 21), (36, 14), (38, 21)], fill="#9fe0ff")
        d.line([(44, 26), (54, 6), (63, 22)], fill="#c98a14", width=5); d.polygon([(57, 22), (68, 22), (66, 34), (58, 30)], fill="#8e93ac")
        d.rectangle([14, 28, 22, 31], fill="#a0603c")
    elif name == "bricks":
        for r, n in enumerate((4, 4, 3, 2)):
            for k in range(n):
                x, y = 2 + (4 - n) * 4 + k * 7 + (r % 2), 19 - r * 5
                d.rectangle([x, y, x + 6, y + 4], fill="#b5533f"); d.line([(x, y), (x + 6, y)], fill="#d97a5c"); d.line([(x + 6, y), (x + 6, y + 4)], fill="#863a33")
    elif name == "watertower":
        for x in (6, 31): d.rectangle([x, 30, x + 2, 69], fill="#8a5030")
        d.line([(8, 34), (31, 66)], fill="#9a5b3a", width=2); d.line([(31, 34), (8, 66)], fill="#9a5b3a", width=2)
        d.rectangle([3, 10, 36, 32], fill="#7d93a3"); d.rectangle([3, 10, 8, 32], fill="#a9bcc8"); d.rectangle([30, 10, 36, 32], fill="#5c7182")
        d.polygon([(2, 10), (19, 2), (37, 10)], fill="#a0603c"); d.rectangle([14, 16, 22, 25], fill="#a0603c"); d.polygon(blob(random.Random(1), 25, 24, 4), fill=DARK)
    else:
        d.polygon([(13, 60), (17, 60), (19, 4), (15, 4)], fill="#9a5b3a"); d.line([(14, 60), (16, 4)], fill="#c98a4b")
        d.line([(5, 14), (28, 9)], fill="#9a5b3a", width=3)
        for x, y in ((6, 10), (26, 6)): d.rectangle([x, y, x + 2, y + 3], fill="#b8bccb")
        d.line([(27, 10), (26, 26), (22, 34)], fill=DARK)                                  # a torn wire
    im = edge(im)
    if snow:
        px = im.load()
        for x in range(w):
            y = next((y for y in range(h) if px[x, y][3] and px[x, y] != DARK), None)
            if y is not None:
                for k in range(3):
                    if y + k < h and px[x, y + k][3]: px[x, y + k] = rgb("#f4faff")
    return im
