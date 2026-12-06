"""Draws the team's own pixel art: Arman, robots, drones, station, traps, UI, icon.

Colours follow Kenney's Tiny packs so that both sets look like one.
Every sprite is made of rectangles on a small grid; the dark outline is added last.
Run from the project root:  python Tools/gen_art.py
"""
import math
import os
import random
from PIL import Image, ImageColor, ImageDraw
import buildings

OUT = "Assets/_Game/Art"
DARK = (63, 38, 49, 255)
SKIN, SKIN2 = "#f3cda0", "#dba678"
HAIR, HAIR2 = "#6b4038", "#8d5a48"
ORANGE, ORANGE2, RED = "#ff9a3c", "#e06a2b", "#e2452f"
NAVY, NAVY2 = "#3f5a8c", "#314872"
WHITE, GREY, GREY2 = "#f0f4f8", "#b4b8cc", "#8e93ac"
CYAN, CYAN2 = "#2fc6f6", "#1590c8"
YELLOW, YELLOW2, YELLOW3 = "#f5b81c", "#ffe27a", "#c98a12"
GREEN, GREEN2 = "#34e37a", "#2fb083"


BLUE = "#4fb3e8"


def new(w, h=None):
    im = Image.new("RGBA", (w, h or w))
    return im, ImageDraw.Draw(im)


def box(d, x, y, w, h, c):
    d.rectangle([x, y, x + w - 1, y + h - 1], fill=c)


def outline(im, colour=DARK):
    """One dark pixel around everything that is not transparent."""
    src, out = im.load(), im.copy()
    dst = out.load()
    for y in range(im.height):
        for x in range(im.width):
            if src[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < im.width and 0 <= ny < im.height and src[nx, ny][3]:
                    dst[x, y] = colour
                    break
    return out


def save(im, name):
    path = os.path.join(OUT, name + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)
    return im


# ---------------------------------------------------------------- Arman, 24x24, seen from above at an angle

def arman(view, step=0):
    """view: down, up or side (looks right). step: 0 stands, 1..4 walks."""
    im, d = new(24)
    y = -1 if step in (2, 4) else 0
    lift = {1: (2, 0), 3: (0, 2)}.get(step, (0, 0))      # how high each leg is raised
    if view == "side":
        stride = {1: (-2, 2), 3: (2, -2)}.get(step, (0, 0))
        for x, dx, c in ((9, stride[0], NAVY2), (11, stride[1], NAVY)):
            box(d, x + dx, 19, 3, 3, c); box(d, x + dx, 22, 4, 1, WHITE)
        box(d, 5, 13 + y, 4, 6, GREY2); box(d, 5, 14 + y, 2, 1, GREEN); box(d, 5, 7 + y, 1, 6, GREY)   # radio
        box(d, 8, 13 + y, 7, 6, ORANGE); box(d, 8, 17 + y, 7, 2, ORANGE2); box(d, 10, 14 + y, 3, 3, ORANGE2)
        box(d, 7, 4 + y, 10, 9, SKIN); box(d, 7, 11 + y, 10, 2, SKIN2)
        box(d, 6, 2 + y, 11, 4, HAIR); box(d, 8, 2 + y, 7, 1, HAIR2); box(d, 6, 5 + y, 4, 5, HAIR)
        box(d, 9, 1 + y, 4, 1, RED); box(d, 8, 6 + y, 3, 4, RED); box(d, 9, 7 + y, 1, 2, YELLOW2)
        box(d, 12, 8 + y, 1, 2, DARK); box(d, 15, 8 + y, 1, 2, DARK)
        return outline(im)
    for x, up, c in ((8, lift[0], NAVY), (13, lift[1], NAVY)):
        box(d, x, 19, 3, 3 - up, c); box(d, x, 22 - up, 3, 1, WHITE)
    if view == "down":
        box(d, 17, 7 + y, 1, 6, GREY)                                           # antenna of the radio on the back
        box(d, 7, 13 + y, 10, 6, ORANGE); box(d, 7, 17 + y, 10, 2, ORANGE2); box(d, 11, 13 + y, 2, 6, YELLOW2)
        box(d, 5, 14 + y, 2, 3, ORANGE2); box(d, 17, 14 + y, 2, 3, ORANGE2)
        box(d, 5, 17 + y, 2, 1, SKIN); box(d, 17, 17 + y, 2, 1, SKIN)
        box(d, 6, 4 + y, 12, 9, SKIN); box(d, 6, 11 + y, 12, 2, SKIN2)
        box(d, 6, 2 + y, 12, 4, HAIR); box(d, 8, 2 + y, 8, 1, HAIR2); box(d, 6, 5 + y, 2, 3, HAIR); box(d, 16, 5 + y, 2, 3, HAIR)
        box(d, 9, 8 + y, 1, 2, DARK); box(d, 14, 8 + y, 1, 2, DARK)
    else:
        box(d, 7, 13 + y, 10, 6, ORANGE); box(d, 7, 17 + y, 10, 2, ORANGE2)
        box(d, 5, 14 + y, 2, 3, ORANGE2); box(d, 17, 14 + y, 2, 3, ORANGE2)
        box(d, 6, 3 + y, 12, 10, HAIR); box(d, 8, 2 + y, 8, 1, HAIR2); box(d, 8, 12 + y, 8, 1, SKIN2)
        box(d, 8, 13 + y, 8, 5, GREY2); box(d, 9, 14 + y, 3, 2, GREEN); box(d, 13, 14 + y, 2, 2, DARK); box(d, 6, 7 + y, 1, 6, GREY)
    box(d, 8, 1 + y, 8, 1, RED); box(d, 5, 6 + y, 2, 4, RED); box(d, 17, 6 + y, 2, 4, RED)                  # headphones
    return outline(im)


def blaster():
    """Points right, the pivot is at the left end."""
    im, d = new(16, 10)
    box(d, 1, 3, 9, 3, GREY); box(d, 1, 5, 9, 1, GREY2); box(d, 2, 6, 3, 2, NAVY2); box(d, 10, 2, 2, 5, CYAN2); box(d, 12, 3, 2, 3, CYAN)
    return outline(im)


def bullet(colour, light):
    im, d = new(12)
    d.ellipse([1, 2, 10, 9], fill=colour); d.ellipse([4, 4, 9, 7], fill=light)
    return im


# ---------------------------------------------------------------- enemies, look right

def robot(step=0, mode="walk", heavy=False):
    im, d = new(24)
    off = ((0, 0), (-1, 1), (0, 0), (1, -1))[step]
    for x, o in ((6, off[0]), (14, off[1])):
        box(d, x + o, 19, 3, 3, GREY2); box(d, x + o - 1, 21, 5, 2, GREY)
    eye, glow = (CYAN, WHITE) if mode == "walk" else (RED, YELLOW2)
    body, shade = (YELLOW, YELLOW3) if mode != "warn" else (WHITE, GREY)
    top = YELLOW2 if mode != "warn" else WHITE
    if heavy and mode != "warn":
        body, shade, top = "#5d6b7a", "#3f4a57", "#8fa0b0"
    box(d, 4, 8, 15, 11, body)
    box(d, 4, 8, 15, 2, top)
    box(d, 4, 17, 15, 2, shade)
    box(d, 9, 11, 9, 5, DARK)
    box(d, 13, 12, 4, 3, eye); box(d, 15, 12, 1, 1, glow)
    box(d, 5, 12, 2, 2, shade)
    box(d, 8, 5, 1, 3, GREY); box(d, 7, 3, 3, 2, eye)
    if heavy:                                                        # armour and a warning stripe
        box(d, 3, 7, 4, 4, GREY2); box(d, 16, 7, 4, 4, GREY2)
        for x in range(4, 19, 4):
            box(d, x, 17, 2, 2, YELLOW)
    if mode == "dash":
        box(d, 19, 13, 3, 2, GREY); box(d, 21, 12, 1, 4, WHITE)
    return outline(im)


def broken_robot(body=YELLOW, shade=YELLOW3):
    im, d = new(24)
    box(d, 4, 16, 15, 5, body); box(d, 4, 19, 15, 2, shade); box(d, 9, 17, 9, 2, DARK)
    box(d, 4, 21, 5, 2, GREY); box(d, 14, 21, 5, 2, GREY)
    return outline(im)


def drone(frame=0, mode="fly", big=False):
    im, d = new(24)
    body, shade, light = ("#8e6bd8", "#6443ad", "#c3a8ff") if not big else (RED, "#a52a2a", "#ff8a66")
    if mode == "warn":
        body, shade, light = WHITE, GREY, WHITE
    eye = RED if mode != "fly" else CYAN
    if big and mode == "fly":
        eye = YELLOW
    # rotors
    w = (8, 4)[frame]
    for cx in (5, 18):
        box(d, cx - w // 2, 5, w, 1, WHITE)
        box(d, cx, 6, 1, 4, GREY2)
    box(d, 4, 10, 16, 3, GREY)
    box(d, 7, 8, 10, 10, body); box(d, 6, 10, 12, 6, body)
    box(d, 8, 8, 8, 2, light); box(d, 7, 15, 10, 3, shade)
    box(d, 9, 10, 8, 5, DARK); box(d, 12, 11, 4, 3, eye); box(d, 14, 11, 1, 1, WHITE)
    box(d, 9, 18, 1, 2, GREY2); box(d, 14, 18, 1, 2, GREY2)
    return outline(im)


def broken_drone(big=False):
    im, d = new(24)
    c = RED if big else "#8e6bd8"
    box(d, 6, 15, 12, 6, c); box(d, 9, 17, 8, 2, DARK); box(d, 3, 19, 4, 1, WHITE); box(d, 17, 20, 5, 1, WHITE)
    return outline(im)


def spark(i):
    im, d = new(24)
    r = (3, 6, 9, 10)[i]
    for k, (dx, dy) in enumerate(((1, 0), (-1, 0), (0, 1), (0, -1), (.7, .7), (-.7, .7), (.7, -.7), (-.7, -.7))):
        x, y = int(12 + dx * r), int(12 + dy * r)
        s = (4, 3, 2, 1)[i]
        box(d, x - s // 2, y - s // 2, s, s, (YELLOW2, ORANGE)[k % 2])
    if i < 2:
        box(d, 10, 10, 4, 4, WHITE)
    return im


# ---------------------------------------------------------------- items, 18x18

def nut(i):
    """A small golden nut that turns around, 14x14."""
    im, d = new(12)
    d.polygon([(3, 1), (8, 1), (11, 5), (11, 6), (8, 10), (3, 10), (0, 6), (0, 5)], fill=YELLOW)
    d.polygon([(3, 1), (8, 1), (9, 3), (2, 3)], fill=YELLOW2); d.polygon([(2, 8), (9, 8), (8, 10), (3, 10)], fill=YELLOW3)
    d.rectangle([4, 4, 7, 7], fill=(0, 0, 0, 0))
    w = (12, 8, 4, 8)[i]
    out = Image.new("RGBA", (14, 14)); out.alpha_composite(im.resize((w, 12), 0), (7 - w // 2, 1))
    return outline(out)


def tool(kind):
    """The four repair tools, 20x20, with a white edge so that they are easy to see."""
    im, d = new(20)
    if kind == "wrench":
        d.ellipse([5, 2, 14, 10], fill=GREY); box(d, 8, 2, 4, 4, (0, 0, 0, 0)); box(d, 8, 10, 4, 8, RED); box(d, 8, 10, 1, 8, "#ff8a7a")
    elif kind == "hammer":
        box(d, 3, 3, 13, 5, GREY); box(d, 3, 3, 13, 1, WHITE); box(d, 3, 7, 13, 1, GREY2)
        box(d, 8, 8, 4, 10, "#c98a4b"); box(d, 8, 8, 1, 10, "#e8b878"); box(d, 8, 14, 4, 4, BLUE)
    elif kind == "gear":
        for x, y in ((8, 2), (8, 14), (2, 8), (14, 8)):
            box(d, x, y, 4, 4, CYAN2)
        for x, y in ((4, 4), (13, 4), (4, 13), (13, 13)):
            box(d, x, y, 3, 3, CYAN2)
        d.ellipse([4, 4, 15, 15], fill=CYAN); d.ellipse([7, 7, 12, 12], fill=(0, 0, 0, 0)); box(d, 6, 5, 4, 1, CYAN2)
    else:
        for q, c in ((7, ORANGE2), (6, ORANGE), (4, ORANGE2), (3, ORANGE)):                # a coil of cable
            d.ellipse([9 - q, 8 - q, 9 + q, 8 + q], fill=c)
        d.ellipse([7, 6, 11, 10], fill=(0, 0, 0, 0)); box(d, 13, 13, 2, 2, ORANGE); box(d, 12, 15, 5, 2, WHITE); box(d, 13, 17, 1, 1, GREY2); box(d, 15, 17, 1, 1, GREY2)
    return outline(outline(im), (255, 255, 255, 255))


def glow():
    """Light behind a tool."""
    im, d = new(34)
    for k in range(8):
        a = math.pi * k / 4
        d.polygon([(17, 17)] + [(17 + 16 * math.cos(a + o), 17 + 16 * math.sin(a + o)) for o in (-.17, .17)], fill=(255, 240, 150, 130))
    d.ellipse([8, 8, 25, 25], fill=(255, 240, 150, 110)); d.ellipse([11, 11, 22, 22], fill=(255, 250, 210, 150))
    return im


# ---------------------------------------------------------------- trees and rocks: irregular on purpose

LEAVES = {"valley": ("#3f9a4b", "#63c25a", "#2b6f45", None), "forest": ("#2f7d5b", "#4ba36f", "#215a4c", "#f4faff"),
          "mountain": ("#e08a2c", "#ffc04f", "#b35a2a", None)}


def shaded(mask, colours, seed, spots):
    """Colours a shape: light from the top left, shadow at the bottom, a few leaves, snow on top."""
    base, light, dark, snow = colours
    w, h = mask.size; m = mask.load(); out = Image.new("RGBA", mask.size); o = out.load()
    rng = random.Random(seed)
    inside = lambda x, y: 0 <= x < w and 0 <= y < h and m[x, y]
    for y in range(h):
        for x in range(w):
            if not m[x, y]:
                continue
            c = base
            if not inside(x + 2, y + 4): c = dark
            elif not inside(x - 2, y - 3): c = light
            if snow and not inside(x, y - 3): c = snow
            o[x, y] = ImageColor.getrgb(c) + (255,)
    d = ImageDraw.Draw(out)
    for _ in range(spots):
        x, y = rng.randrange(w), rng.randrange(h)
        if inside(x, y) and inside(x + 3, y + 3) and inside(x - 1, y - 3):
            box(d, x, y, 2, 1, rng.choice((light, dark))); box(d, x + 1, y + 1, 2, 1, rng.choice((light, dark)))
    return out


def tree(theme, kind):
    """0 big oak, 1 small oak, 2 tall pine, 3 small pine, 4 bush."""
    w, h, trunk = ((42, 46, 9), (30, 33, 7), (28, 48, 7), (22, 33, 5), (22, 17, 0))[kind]
    mask = Image.new("1", (w, h)); d = ImageDraw.Draw(mask)
    if kind in (0, 1):
        r = w // 4
        for x, y in ((.5, .3), (.3, .42), (.7, .4), (.36, .62), (.66, .62), (.5, .5)):
            x, y = x * w, y * (h - trunk) + 1
            d.ellipse([x - r, y - r, x + r, y + r], fill=1)
    elif kind in (2, 3):
        rows = 4 if kind == 2 else 3
        for k in range(rows):
            top = 2 + k * (h - trunk - 10) // rows; half = 5 + k * (w // 2 - 7) // (rows - 1)
            d.polygon([(w // 2, top), (w // 2 - half, top + 13), (w // 2 + half, top + 13)], fill=1)
    else:
        for x, y, r in ((7, 9, 5), (14, 8, 6), (10, 7, 5)):
            d.ellipse([x - r, y - r, x + r, y + r], fill=1)
    im = Image.new("RGBA", (w, h)); d = ImageDraw.Draw(im)
    if trunk:
        box(d, w // 2 - 2, h - trunk - 4, 5, trunk + 3, "#9a5b3a"); box(d, w // 2 - 2, h - trunk - 4, 2, trunk + 3, "#c98a4b")
    im.alpha_composite(shaded(mask, LEAVES[theme], kind, w // 2))
    return outline(im)


def rock(theme, kind):
    w, h = ((24, 18), (34, 26), (18, 13))[kind]
    mask = Image.new("1", (w, h)); d = ImageDraw.Draw(mask)
    d.polygon([(2, h - 3), (4, h // 2), (w // 3, 3), (w * 2 // 3, 2), (w - 5, h // 3), (w - 3, h - 5), (w - 7, h - 2), (6, h - 2)], fill=1)
    snow = "#f4faff" if theme == "forest" else None
    base = ("#9c8f8a", "#c4b8ae", "#746a70") if theme == "mountain" else ("#8e93ac", "#b4b8cc", "#6f7594")
    return outline(shaded(mask, base + (snow,), kind, 3))


def battery():
    im, d = new(14)
    box(d, 5, 1, 4, 1, GREY)
    box(d, 3, 2, 8, 10, GREEN); box(d, 3, 2, 2, 10, "#a8ffca"); box(d, 9, 2, 2, 10, GREEN2)
    box(d, 7, 3, 2, 3, WHITE); box(d, 5, 6, 4, 1, WHITE); box(d, 5, 7, 2, 3, WHITE)
    return outline(im)


def station(i):
    """The broken antenna: 0 and 1 blink red, 2 is repaired."""
    im, d = new(32)
    box(d, 8, 22, 16, 8, GREY2); box(d, 8, 22, 16, 2, GREY); box(d, 11, 25, 4, 3, DARK); box(d, 18, 25, 3, 1, YELLOW); box(d, 18, 27, 3, 1, ORANGE)
    box(d, 14, 14, 4, 8, GREY)
    for k, (x, w) in enumerate(((4, 24), (5, 22), (7, 18), (10, 12))):
        box(d, x, 9 + k, w, 1, (WHITE, GREY, GREY, GREY2)[k])
    box(d, 15, 4, 2, 5, GREY)
    box(d, 14, 1, 4, 4, (RED, "#8c3a34", CYAN)[i])
    if i < 2:
        box(d, 24, 10, 3, 2, DARK); box(d, 20, 15, 2, 1, ORANGE)
    return outline(im)


def wave():
    im, d = new(48)
    for r in (10, 16, 22):
        d.arc([24 - r, 24 - r, 24 + r, 24 + r], 200, 340, fill=CYAN, width=2)
    return im


def medkit():
    im, d = new(16)
    box(d, 5, 2, 6, 2, GREY2); box(d, 2, 4, 12, 9, WHITE); box(d, 2, 12, 12, 1, GREY)
    box(d, 7, 5, 2, 6, RED); box(d, 5, 7, 6, 2, RED)
    return outline(im)


def trap(mode, i=0):
    """A torn cable on the floor."""
    im, d = new(18)
    box(d, 3, 3, 12, 12, GREY2); box(d, 4, 4, 10, 10, "#6f7594"); box(d, 5, 8, 3, 2, YELLOW); box(d, 10, 8, 3, 2, YELLOW)
    im = outline(im); d = ImageDraw.Draw(im)
    if mode != "safe":
        c = YELLOW2 if mode == "warn" else CYAN
        pts = [[(2, 5), (6, 9), (8, 5), (12, 12), (16, 8)], [(3, 14), (7, 7), (9, 12), (13, 4), (15, 13)]][i]
        d.line(pts, fill=c, width=1 if mode == "warn" else 2)
        if mode == "on":
            d.line([(9, 1), (7, 6), (11, 9), (8, 16)][:: 1 - 2 * i], fill=WHITE)
    return im


def arrow():
    im, d = new(14)
    d.polygon([(3, 2), (3, 11), (11, 7), (11, 6)], fill=YELLOW)
    return outline(im)


def bar(colour):
    im, d = new(18, 4)
    box(d, 0, 0, 18, 4, colour)
    return im


def lock():
    im, d = new(18)
    box(d, 6, 2, 6, 2, GREY); box(d, 5, 3, 2, 6, GREY); box(d, 11, 3, 2, 6, GREY)
    box(d, 3, 8, 12, 8, YELLOW); box(d, 3, 8, 12, 2, YELLOW2); box(d, 8, 10, 2, 4, DARK)
    return outline(im)


# ---------------------------------------------------------------- UI

def panel(base, light, shade, size=24, radius=3):
    """9-slice frame with a 6 px border."""
    im, d = new(size)
    d.rounded_rectangle([0, 0, size - 1, size - 1], radius, fill=DARK)
    d.rounded_rectangle([2, 2, size - 3, size - 3], radius - 1, fill=base)
    box(d, 3, 2, size - 6, 2, light); box(d, 3, size - 5, size - 6, 3, shade)
    return im


def star(full):
    im, d = new(18)
    pts = [(9, 1), (11, 6), (16, 6), (12, 10), (14, 15), (9, 12), (4, 15), (6, 10), (2, 6), (7, 6)]
    d.polygon(pts, fill=YELLOW if full else "#6f7594")
    if full:
        box(d, 7, 6, 2, 3, YELLOW2)
    return outline(im)


def glyph(kind):
    """White symbols for the round buttons, 18x18."""
    im, d = new(18)
    if kind == "fire":
        d.ellipse([3, 3, 14, 14], outline=WHITE, width=2); box(d, 8, 1, 2, 5, WHITE); box(d, 8, 12, 2, 5, WHITE)
        box(d, 1, 8, 5, 2, WHITE); box(d, 12, 8, 5, 2, WHITE)
    elif kind == "pause":
        box(d, 5, 4, 3, 10, WHITE); box(d, 10, 4, 3, 10, WHITE)
    elif kind in ("sound_on", "sound_off"):
        box(d, 3, 7, 3, 4, WHITE); d.polygon([(6, 7), (9, 3), (9, 14), (6, 10)], fill=WHITE)
        if kind == "sound_on":
            box(d, 11, 7, 1, 4, WHITE); box(d, 13, 5, 1, 8, WHITE)
        else:
            d.line([(11, 6), (15, 11)], fill=RED, width=2); d.line([(15, 6), (11, 11)], fill=RED, width=2)
    return im


def round_button(base="#5b6488", light="#6d769c"):
    im, d = new(32)
    d.ellipse([0, 0, 31, 31], fill=DARK); d.ellipse([2, 2, 29, 29], fill=base)
    d.ellipse([4, 3, 27, 24], fill=light)
    return im


# ---------------------------------------------------------------- tower and icon

def tower(height=120):
    """The broken radio tower for the menu."""
    im, d = new(72, height)
    for y in range(14, height):
        k = (y - 14) / (height - 14)
        half = int(5 + 22 * k)
        box(d, 36 - half, y, 3, 1, GREY); box(d, 34 + half, y, 3, 1, GREY2)
    step, y = 16, 18
    while y < height - 4:
        a = int(5 + 22 * (y - 14) / (height - 14)); b = int(5 + 22 * (min(y + step, height - 1) - 14) / (height - 14))
        d.line([(37 - a, y), (35 + b, min(y + step, height - 1))], fill=ORANGE2, width=2)
        d.line([(35 + a, y), (37 - b, min(y + step, height - 1))], fill=ORANGE2, width=2)
        box(d, 36 - a, y, 2 * a, 2, GREY)
        y += step
    box(d, 35, 3, 2, 14, GREY); box(d, 33, 1, 6, 4, RED)
    return outline(im)


def icon():
    im = Image.new("RGBA", (64, 64), "#84c669")
    d = ImageDraw.Draw(im)
    for x, y in ((6, 8), (20, 52), (50, 56), (38, 4), (4, 40)):
        box(d, x, y, 3, 1, "#63ab3f"); box(d, x + 4, y + 2, 2, 1, "#63ab3f")
    im.alpha_composite(tower(72).resize((54, 54), 0), (22, 2))
    for r in (7, 12, 17):
        d.arc([49 - r, 5 - r, 49 + r, 5 + r], 100, 260, fill=CYAN2, width=2)
    im.alpha_composite(arman("side").resize((48, 48), 0), (-2 + 2, 15))
    gun = blaster().resize((32, 20), 0)
    im.alpha_composite(gun, (24, 43))
    return im.resize((512, 512), 0)


def main():
    for view in ("down", "up", "side"):
        save(arman(view), f"Player/arman_{view}_idle_0")
        for i in range(4):
            save(arman(view, i + 1), f"Player/arman_{view}_walk_{i}")
    save(blaster(), "Player/blaster")
    save(bullet(CYAN2, "#d6f6ff"), "Player/bullet_player"); save(bullet(RED, YELLOW2), "Enemies/bullet_enemy")
    for heavy, n in ((False, "robot"), (True, "heavyrobot")):
        for i in range(4):
            save(robot(i, "walk", heavy), f"Enemies/{n}_walk_{i}")
        save(robot(0, "warn", heavy), f"Enemies/{n}_warn_0"); save(robot(0, "dash", heavy), f"Enemies/{n}_warn_1")
        save(robot(1, "dash", heavy), f"Enemies/{n}_attack_0"); save(robot(3, "dash", heavy), f"Enemies/{n}_attack_1")
        save(broken_robot(*(("#5d6b7a", "#3f4a57") if heavy else ())), f"Enemies/{n}_dead_0")
    for big, n in ((False, "drone"), (True, "bigdrone")):
        for i in range(2):
            save(drone(i, "fly", big), f"Enemies/{n}_walk_{i}")
            save(drone(i, ("warn", "dive")[i], big), f"Enemies/{n}_warn_{i}")
            save(drone(i, "dive", big), f"Enemies/{n}_attack_{i}")
        save(broken_drone(big), f"Enemies/{n}_dead_0")
    for i in range(4):
        save(spark(i), f"Effects/spark_{i}"); save(nut(i), f"Items/part_{i}")
    for k in ("wrench", "hammer", "gear", "cable"):
        save(tool(k), "Items/tool_" + k)
    save(glow(), "Items/glow")
    for theme in LEAVES:
        for i in range(5):
            save(tree(theme, i), f"Nature/{theme}_tree_{i}")
        for i in range(3):
            save(rock(theme, i), f"Nature/{theme}_rock_{i}")
    for theme in LEAVES:
        for kind in buildings.PLANS:
            save(buildings.base(kind, theme), f"Buildings/{theme}_{kind}_base")
        for name in buildings.PROPS:
            save(buildings.prop(name, theme == "forest"), f"Buildings/{theme}_{name}")
    save(battery(), "Items/battery"); save(medkit(), "Items/medkit"); save(wave(), "Items/wave"); save(arrow(), "Items/arrow")
    for i in range(3):
        save(station(i), f"Items/station_{i}")
    save(trap("safe"), "Items/trap_safe_0")
    for i in range(2):
        save(trap("warn", i), f"Items/trap_warn_{i}"); save(trap("on", i), f"Items/trap_on_{i}")
    save(bar(DARK), "Items/bar_back"); save(bar(GREEN), "Items/bar_fill")
    save(panel("#eef1f7", "#ffffff", "#c3c8da"), "UI/panel")
    save(panel(YELLOW, YELLOW2, YELLOW3), "UI/button_yellow")
    save(panel("#4fb3e8", "#9fe0ff", "#2b83b8"), "UI/button_blue")
    save(panel("#8e93ac", "#b4b8cc", "#6f7594"), "UI/button_grey")
    save(round_button(), "UI/round"); save(round_button(GREY, WHITE), "UI/knob")
    save(star(True), "UI/star_full"); save(star(False), "UI/star_empty"); save(lock(), "UI/lock")
    for k in ("fire", "pause", "sound_on", "sound_off"):
        save(glyph(k), "UI/icon_" + k)
    save(tower(), "Items/tower"); save(icon(), "UI/app_icon")


if __name__ == "__main__":
    main()
