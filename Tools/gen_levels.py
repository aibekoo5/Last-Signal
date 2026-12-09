"""Writes the three level maps and checks them.

A level is an open field with ruined buildings, dirt paths between them, trees, rocks and abandoned machines.
The result is a plain text map, so it can also be edited by hand.
After a change run in Unity: Tools > Last Signal > Build levels from maps.

  #  edge of the map (forest)    T  tree      R  rock      .  grass      ,  path     B  invisible wall
  H W  wall of a building   D  door   G  hole in the wall   _  floor   c  crate   s  shelf   t  table

Lines after the map:  Prefab x,y x,y ...        x from the left, y from the bottom
                      Building x,y kind         the plans are in buildings.py
                      Prop x,y name
                      Sign x,y text
Run from the project root:  python Tools/gen_levels.py
"""
import heapq
import random
from collections import deque
from buildings import PLANS, PROPS

OUT = "Assets/_Game/Levels/Maps/level_%d.txt"
TOOLS = ("ToolWrench", "ToolHammer", "ToolGear", "ToolCable")
EDGE = 2                # width of the solid edge, tiles

# buildings: x, y, kind, what is inside, what is near the door.  field: what is placed anywhere.
LEVELS = {
    1: dict(
        size=(84, 58), start=(8, 28), station=(72, 29), trees=46, rocks=20, parts=20,
        props="car pipes bricks pole pole excavator bricks",
        buildings=[(18, 42, "yurt", "ToolWrench", "Robot"), (48, 44, "cottage", "ToolHammer Robot", "Robot"), (20, 10, "shed", "ToolGear", "Robot Robot"),
                   (54, 9, "ruin", "ToolCable Robot Battery", "Robot"), (38, 25, "shop", "Medkit Robot", "Robot")],
        field="Battery Battery Robot Robot Robot Medkit Medkit", tower=None, boss=None, traps=[],
        signs=[(12, 31, "Move with the stick on the left. The yellow arrow shows the way."),
               (24, 31, "Hold FIRE. The blaster aims at the nearest enemy by itself."),
               (67, 32, "The 4 tools are in the ruins. Bring them here to repair the antenna.")]),
    2: dict(
        size=(98, 68), start=(8, 8), station=(86, 33), trees=80, rocks=26, parts=30,
        props="car car pipes pole pole pole watertower excavator bricks",
        buildings=[(12, 48, "cottage", "ToolWrench Robot", "Robot Drone"), (40, 51, "warehouse", "Battery Medkit Drone", "Robot"), (72, 51, "ruin", "ToolHammer HeavyRobot", "Drone Drone"),
                   (30, 26, "tower", "ToolGear Robot", "Robot Drone"), (60, 30, "shed", "Medkit", "Robot"), (64, 8, "shop", "ToolCable Drone", "Robot HeavyRobot")],
        field="Battery Battery Robot Robot Robot Drone Drone Medkit Medkit Medkit", tower=None, boss=None, traps=[0, 2, 5],
        signs=[(12, 12, "Drones keep their distance and shoot ahead of you. Change direction!"),
               (25, 20, "Broken cables lie in some ruins: walk when they stop sparking.")]),
    3: dict(
        size=(112, 76), start=(8, 37), station=(94, 39), trees=70, rocks=60, parts=40,
        props="excavator excavator pipes pipes bricks bricks watertower pole pole car",
        buildings=[(14, 58, "bunker", "ToolWrench HeavyRobot", "Robot Drone"), (48, 60, "warehouse", "ToolHammer Drone Battery", "Robot HeavyRobot Drone"),
                   (80, 60, "yurt", "Medkit Robot", "Robot"), (16, 11, "cottage", "ToolGear Robot Robot", "Drone Drone"), (46, 9, "ruin", "ToolCable HeavyRobot", "Robot Drone Robot"),
                   (76, 10, "shed", "Medkit", "Drone"), (36, 34, "shop", "Medkit Medkit Robot", "Robot Drone")],
        field="Battery Battery Robot Robot Robot Drone Drone Medkit Medkit Medkit", tower=(94, 43), boss=(90, 33), traps=[1, 3, 4],
        signs=[(12, 41, "The last antenna. The Big Drone guards it in the east."),
               (78, 42, "The Big Drone gets angry when it is half broken. Hide behind the rocks!")]),
}


def size_of(kind):
    plan = PLANS[kind][1]
    return len(plan[0]), len(plan)


def build(n, spec):
    rng = random.Random(n * 100 + 7)
    width, height = spec["size"]
    grid = [["." for _ in range(width)] for _ in range(height)]
    objects, used = {}, set()

    def near(x, y, r):
        return [(x + i, y + j) for i in range(-r, r + 1) for j in range(-r, r + 1)]

    def place(name, x, y, space=0):
        assert grid[y][x] in ".,_DG" and (x, y) not in used, f"level {n}: {name} at {x},{y} is not free"
        objects.setdefault(name, []).append((x, y))
        used.update(near(x, y, space))

    for x in range(width):
        for y in range(height):
            if x < EDGE or y < EDGE or x >= width - EDGE or y >= height - EDGE:
                grid[y][x] = "#"

    closed, walls = set(), set()        # no tree or rock close to a building, no path through it
    doors = []
    for x, y, kind, *_ in spec["buildings"]:
        w, h = size_of(kind)
        plan = PLANS[kind][1]
        for j in range(h):
            for i in range(w):
                grid[y + j][x + i] = plan[h - 1 - j][i]
        closed.update((i, j) for i in range(x - 2, x + w + 1) for j in range(y - 2, y + h + 2))
        walls.update((i, j) for i in range(x - 1, x + w + 1) for j in range(y, y + h + 1))
        doors.append((x + plan[-1].index("D") + plan[-1].count("D") // 2 - 1, y - 2))

    station = spec["station"]
    place("Player", *spec["start"], 3)
    place("RepairStation", *station, 2)
    blocked = walls | set(near(*station, 1))
    if spec["tower"]:
        tx, ty = spec["tower"]
        for i in range(-2, 3):
            grid[ty][tx + i] = "B"      # the base of the tower, only a collider
            grid[ty + 1][tx + i] = "B"
        objects["Tower"] = [(tx, ty)]
        blocked |= {(tx + i, ty + j) for i in range(-4, 5) for j in range(-2, 3)}
    if spec["boss"]:
        place("BigDrone", *spec["boss"], 2)

    # Paths: the cheapest way from every door to the paths that already exist, so they join like real ones.
    def track(x, y):
        return [(x + i, y + j) for i in (0, 1) for j in (0, 1)]

    def free_track(x, y):
        return EDGE + 1 <= x < width - EDGE - 2 and EDGE + 1 <= y < height - EDGE - 2 and not any(c in blocked for c in track(x, y))

    bumps = {(x, y): rng.random() * 2 for x in range(width) for y in range(height)}     # makes the path bend
    path = set(track(*spec["start"]))
    goals = [(station[0] - 4, station[1])] + doors
    for goal in goals:
        assert free_track(*goal), f"level {n}: no path from {goal}"
        queue, cost, back = [(0, goal)], {goal: 0}, {}
        while queue:
            c, cell = heapq.heappop(queue)
            if cell in path:
                break
            for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                to = (cell[0] + i, cell[1] + j)
                if not free_track(*to):
                    continue
                turn = 0 if cell not in back or (cell[0] - back[cell][0], cell[1] - back[cell][1]) == (i, j) else 4
                price = c + 1 + bumps[(to[0] // 4, to[1] // 4)] + turn
                if price < cost.get(to, 1e9):
                    cost[to] = price; back[to] = cell; heapq.heappush(queue, (price, to))
        else:
            raise AssertionError(f"level {n}: no way from {goal}")
        while True:
            path.add(cell)
            if cell == goal:
                break
            cell = back[cell]
    for x, y in list(path):
        for i, j in track(x, y):
            if grid[j][i] == ".":
                grid[j][i] = ","
    for x, y in doors:                  # from the door to the path
        for i in (0, 1):
            for j in (0, 1):
                grid[y + j][x + i] = ","

    signs = []
    for x, y, text in spec["signs"]:    # the free grass tile closest to the wanted place
        x, y = min(((i, j) for i in range(width) for j in range(height) if grid[j][i] == "." and (i, j) not in used),
                   key=lambda c: abs(c[0] - x) + abs(c[1] - y))
        signs.append((x, y, text)); used.update(near(x, y, 1))

    # Trees and rocks: small groups with random gaps, never on a path or close to a door.
    def scatter(symbol, count, group, gap):
        done = 0
        for _ in range(5000):
            if done >= count:
                return
            cx, cy = rng.randrange(EDGE + 1, width - EDGE - 1), rng.randrange(EDGE + 1, height - EDGE - 2)
            for _ in range(rng.choice(group)):
                x, y = cx + round(rng.gauss(0, 2.2)), cy + round(rng.gauss(0, 2.2))
                if not (EDGE < x < width - EDGE - 1 and EDGE < y < height - EDGE - 1) or (x, y) in closed or (x, y) in used or grid[y][x] != ".":
                    continue
                if any(grid[b][a] in ",TRB" for a, b in near(x, y, gap) if 0 <= a < width and 0 <= b < height) or done >= count:
                    continue
                grid[y][x] = symbol; done += 1
        raise AssertionError(f"level {n}: no room for {symbol}")

    # Abandoned machines. Their base is solid, the picture is higher than the base.
    props = []
    for name in spec["props"].split():
        w = PROPS[name]
        free = [(x, y) for x in range(EDGE + 3, width - EDGE - w - 3) for y in range(EDGE + 2, height - EDGE - 6)
                if all(grid[y + j][x + i] == "." and (x + i, y + j) not in closed | used for i in range(-1, w + 1) for j in (-1, 0, 1))
                and all(abs(x - a) + abs(y - b) > 18 for a, b, _ in props)]
        x, y = rng.choice(free)
        for i in range(w):
            grid[y][x + i] = "B"
        props.append((x, y, name))

    scatter("T", spec["trees"], (1, 1, 2, 3, 5), 1)
    scatter("R", spec["rocks"], (1, 1, 2), 1)

    # Inside: furniture along the back wall, then the tool, the guards and the traps.
    for number, (x, y, kind, inside, outside) in enumerate(spec["buildings"]):
        w, h = size_of(kind)
        for i in rng.sample(range(1, w - 1), 2 + (w > 7)):
            if grid[y + h - 1][x + i] == "H":                       # not in front of a hole
                grid[y + h - 2][x + i] = rng.choice("cst")
        if number in spec["traps"]:
            for i in range(1, w - 1):
                place("ElectricTrap", x + i, y + 2)
        for name in inside.split():
            if name in TOOLS:
                place(name, x + rng.choice((2, w - 3)), y + h - 3)
            else:
                cells = [(i, j) for i in range(x + 1, x + w - 1) for j in range(y + 1, y + h - 1) if grid[j][i] == "_" and (i, j) not in used]
                place(name, *rng.choice(cells))
        for name in outside.split():
            cells = [(i, j) for i in range(x - 3, x + w + 3) for j in range(y - 5, y - 1)
                     if EDGE < i < width - EDGE - 1 and j > EDGE and grid[j][i] in ".," and (i, j) not in used]
            place(name, *rng.choice(cells), 1)

    # The rest lies in the field: enemies not too close to the start, batteries far from the paths.
    field = [(x, y) for x in range(EDGE + 1, width - EDGE - 1) for y in range(EDGE + 1, height - EDGE - 1) if grid[y][x] == "."]
    roads = [(x, y) for y in range(height) for x in range(width) if grid[y][x] == ","]
    from_road = {c: min(abs(c[0] - x) + abs(c[1] - y) for x, y in roads) for c in field}
    for name in spec["field"].split():
        cells = [c for c in field if c not in used and abs(c[0] - spec["start"][0]) + abs(c[1] - spec["start"][1]) > 14]
        if name == "Battery":
            others = objects.get("Battery", [])
            cells = [c for c in cells if from_road[c] >= 6 and all(abs(c[0] - x) + abs(c[1] - y) > 20 for x, y in others)]
        place(name, *rng.choice(cells), 2)

    # Parts: rows of three along the paths and lines in the grass.
    rows = []
    for y in range(height):
        for x in range(width - 2):
            row = [(x, y), (x + 1, y), (x + 2, y)]
            if all(grid[y][i] == "," for i, _ in row) or (rng.random() < .04 and all(grid[y][i] == "." for i, _ in row)):
                rows.append(row)
    rng.shuffle(rows)
    left, centres = spec["parts"], []
    for row in rows:
        take = row[:left]
        if take and all(c not in used for c in take) and all(abs(row[1][0] - x) + abs(row[1][1] - y) > 7 for x, y in centres):
            for cell in take:
                place("Part", *cell)
            left -= len(take); centres.append(row[1])
    assert left == 0, f"level {n}: {left} parts without a place"
    return grid, objects, signs, props


def check(n, spec, grid, objects):
    batteries = 3
    expected = dict(Player=1, RepairStation=1, Battery=batteries, Part=spec["parts"], **{tool: 1 for tool in TOOLS})
    for name, count in expected.items():
        assert len(objects.get(name, [])) == count, f"level {n}: {name} {len(objects.get(name, []))}, expected {count}"

    start = objects["Player"][0]
    steps, queue = {start: 0}, deque([start])
    while queue:
        x, y = queue.popleft()
        for to in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if grid[to[1]][to[0]] in ".,_DG" and to not in steps:
                steps[to] = steps[(x, y)] + 1; queue.append(to)
    for name, cells in objects.items():
        for cell in cells:
            assert name == "Tower" or cell in steps, f"level {n}: {name} at {cell} cannot be reached"
    areas = [(x, y, x + size_of(kind)[0], y + size_of(kind)[1]) for x, y, kind, *_ in spec["buildings"]]
    for tool in TOOLS:
        x, y = objects[tool][0]
        assert any(a < x < c and b < y < d for a, b, c, d in areas), f"level {n}: {tool} is not in a building"
    return {name: steps[objects[name][0]] for name in TOOLS + ("RepairStation",)}


for number, level in LEVELS.items():
    grid, objects, signs, props = build(number, level)
    distances = check(number, level, grid, objects)
    text = ["".join(row) for row in reversed(grid)]
    text += [name + "".join(" %d,%d" % c for c in cells) for name, cells in objects.items()]
    text += ["Building %d,%d %s" % (x, y, kind) for x, y, kind, *_ in level["buildings"]] + ["Prop %d,%d %s" % prop for prop in props]
    text += ["Sign %d,%d %s" % sign for sign in signs]
    with open(OUT % number, "w", newline="\n") as f:
        f.write("\n".join(text) + "\n")
    print("level", number, "ok", {k: len(v) for k, v in objects.items()}, "steps from the start:", distances)
