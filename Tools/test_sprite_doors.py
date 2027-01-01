#!/usr/bin/env python3
"""Check door light masks in a composed Resources tree. Requires Pillow.

    python Tools/test_sprite_doors.py --resources <stage>/Resources
"""
import argparse
import json
from decimal import Decimal
from pathlib import Path

from PIL import Image


# The body and light RSIs have independent timelines. In particular,
# AirlockGlassXeno uses 15 body frames and 9 light frames in each direction.
AIRLOCKS = {
    "airlock-base": "",
    "airlock-external": "-external",
    "airlock-vault": "-vault",
    "exo-base": "-exo",
    "exo-xenoborg": "-exo-xenoborg",
    "firelock-base": "-firelock",
    "service-freezer": "-freezer",
    "shuttle-base": "-shuttle",
    "shuttle-xenoborg": "-shuttle-xenoborg",
}
DIRECTIONS = ("south", "north", "east", "west")


def frames(rsi, name, *, directions=None):
    """Return one timeline per RSI direction, with exact end times and visible pixels."""
    meta = json.loads((rsi / "meta.json").read_bytes(), parse_float=Decimal)
    state = next((s for s in meta["states"] if s["name"] == name), None)
    # Classic doors use the same front view at every rotation. Docking,
    # Exo and windoor tracks must still have distinct directional frames.
    classic = "Airlocks" in rsi.parts and not any(k in rsi.stem for k in ("shuttle", "exo"))
    count = directions or (1 if classic else 4)
    if not state or state.get("directions", 1) != count or meta["size"] != {"x": 32, "y": 32}:
        raise ValueError(f"{rsi}/{name}: expected {count} 32x32 directions")
    timings = state.get("delays", [[1]] * count)
    if len(timings) != count or any(not row or min(row) <= 0 for row in timings):
        raise ValueError(f"{rsi}/{name}: invalid delays")

    with Image.open(rsi / (name + ".png")) as image:
        sheet = image.convert("RGBA")
    if sheet.width % 32 or sheet.height % 32 or sheet.width * sheet.height < 1024 * sum(map(len, timings)):
        raise ValueError(f"{rsi}/{name}: invalid sheet size {sheet.size}")
    columns = sheet.width // 32
    index = 0
    result = []
    for row in timings:
        end = Decimal(0)
        timeline = []
        for duration in row:
            x, y = index % columns * 32, index // columns * 32
            cell = sheet.crop((x, y, x + 32, y + 32))
            end += duration
            timeline.append((end, cell))
            index += 1
        result.append(timeline)
    return result * (4 // count)


def mask(cell):
    return {i for i, alpha in enumerate(cell.getchannel("A").tobytes()) if alpha}


def check_power(body, lights, firelock):
    """The powered open state must illuminate both jambs, never the gap."""
    for position in ("open", "closed"):
        leaves = frames(body, position)
        lamps = frames(lights, position + "_unlit")
        for direction, leaf, lamp in zip(DIRECTIONS, leaves, lamps):
            label = f"{body}/{position}_unlit {direction}"
            if len(leaf) != 1 or len(lamp) != 1:
                raise ValueError(f"{label}: expected a single idle frame")
            cell = lamp[0][1]
            pixels = mask(cell)
            if firelock:
                # Firelocks have independent pressure and temperature warnings.
                if pixels:
                    raise ValueError(f"{label}: unexpected idle light on a firelock")
                continue
            if not pixels or not pixels <= mask(leaf[0][1]):
                raise ValueError(f"{label}: missing power indicator or pixels outside the door")
            if position == "closed":
                continue

            # A faint halo alone does not count as a functioning indicator.
            lit = [0, 0]
            for pixel in pixels:
                x, y = pixel % 32, pixel // 32
                colour = cell.getpixel((x, y))
                if colour[3] >= 128 and max(colour[:3]) >= 128:
                    fixed = not any(k in body.stem for k in ("shuttle", "exo"))
                    across = x if fixed or direction in ("south", "north") else y
                    lit[across // 16] += 1
            if min(lit) < 2:
                raise ValueError(f"{label}: missing bright lamp on one or both jambs ({lit})")


def check_motion(body, lights, action):
    leaves = frames(body, action)
    lamps = frames(lights, action + "_unlit")
    for direction, leaf, lamp in zip(DIRECTIONS, leaves, lamps):
        if leaf[-1][0] != lamp[-1][0] or leaf[-1][0] != Decimal("0.49"):
            raise ValueError(f"{body}/{action} {direction}: door and light must finish at 490 ms")
        if not any(frame.getbbox() for _, frame in lamp):
            raise ValueError(f"{lights}/{action}_unlit {direction}: no visible light frames")
        # A frame can change in either track. Inspect every interval between
        # distinct boundaries, even when it lasts less than a display tick.
        start = Decimal(0)
        i = j = 0
        while i < len(leaf) and j < len(lamp):
            stop = min(leaf[i][0], lamp[j][0])
            outside = mask(lamp[j][1]) - mask(leaf[i][1])
            if outside:
                raise ValueError(f"{body}/{action} {direction} {start}–{stop} s: "
                                 f"{len(outside)} lit pixels outside door, frames {i}/{j}")
            i += leaf[i][0] == stop
            j += lamp[j][0] == stop
            start = stop


def check_panel(body, lights):
    directional = body.stem.startswith(("exo", "shuttle"))
    panel = lights
    if not (panel / "panel_open.png").exists():
        # Shuttle Xenoborg uses shuttle panels. Exo shares the directional base sheet.
        panel = lights.parent / ("airlock-effects-shuttle.rsi" if body.stem.startswith("shuttle")
                                 else "airlock-effects.rsi")
    for action, track in (("closed", "panel_open"), ("opening", "panel_opening"), ("closing", "panel_closing")):
        panels = frames(panel, track, directions=4 if directional else 1)
        for direction, leaf, cover in zip(DIRECTIONS, frames(body, action), panels):
            label = f"{body}/{track} {direction}"
            if body.stem == "firelock-base" and action != "closed":
                # The vertical firelock splits across the panel. It retracts before the leaves move.
                if any(mask(c) for _, c in cover):
                    raise ValueError(f"{label}: panel remains in the passage")
                continue
            if not any(mask(c) for _, c in cover) or leaf[-1][0] != cover[-1][0]:
                raise ValueError(f"{label}: empty or mistimed panel")
            for time in sorted({end for end, _ in leaf + cover}):
                front = next(c for end, c in cover if end >= time)
                back = next(c for end, c in leaf if end >= time)
                if mask(front) - mask(back):
                    raise ValueError(f"{label}: panel outside the leaf at {time} s")


def check_windoor(rsi):
    # Each open indicator sits on the fixed post opposite the closed marker.
    # Checking only layer visibility misses a reused closed-state texture.
    for position, suffix in (("open", "_open_unlit"), ("closed", "_unlit")):
        leaves = frames(rsi, position)
        for label, colour in (("bolted", (238, 4, 4, 255)), ("emergency", (255, 212, 0, 255))):
            lamps = frames(rsi, label + suffix)
            for direction, leaf, lamp in zip(DIRECTIONS, leaves, lamps):
                pixels = mask(lamp[0][1])
                if len(leaf) != 1 or len(lamp) != 1 or len(pixels) != 2 or not pixels <= mask(leaf[0][1]):
                    raise ValueError(f"{rsi}/{label}{suffix} {direction}: expected two pixels on the post")
                for pixel in pixels:
                    x, y = pixel % 32, pixel // 32
                    if lamp[0][1].getpixel((x, y)) != colour:
                        raise ValueError(f"{rsi}/{label}{suffix} {direction}: wrong indicator colour")
                    along = {"south": x, "north": x, "east": y, "west": 31 - y}[direction]
                    expected = (1, 2) if position == "open" else (29, 30)
                    if along not in expected:
                        raise ValueError(f"{rsi}/{label}{suffix} {direction}: wrong post at {x},{y}")

    # Compare every moving light with the actual boundary between the sliding
    # panel and the dark rail. Include the intentionally dark denial interval.
    for action, colour in (
        ("opening", (23, 255, 45, 255)),
        ("closing", (255, 204, 0, 255)),
        ("closed", (255, 204, 0, 255)),
        ("open", (23, 255, 45, 255)),
        ("deny", (255, 30, 30, 255)),
    ):
        moving = action in ("opening", "closing")
        leaves = frames(rsi, "closed" if action == "deny" else action)
        lamps = frames(rsi, action + "_unlit")
        for d, (leaf, lamp) in enumerate(zip(leaves, lamps)):
            label = f"{rsi}/{action}_unlit {DIRECTIONS[d]}"
            if moving and (len(leaf) != 7 or [t for t, _ in leaf] != [t for t, _ in lamp]):
                raise ValueError(f"{label}: light motion out of sync")
            if not moving and len(lamp) != (3 if action == "deny" else 1):
                raise ValueError(f"{label}: incorrect frame count")
            line = [((u, 28), (u, 3), (28, u), (3, 31 - u))[d] for u in range(32)]
            for index, (_, cell) in enumerate(lamp):
                body = leaf[index if moving else 0][1]
                end = 2 if action == "open" else 30
                if moving:
                    rail = body.getpixel(line[-1])
                    end = max(i for i, point in enumerate(line) if body.getpixel(point) != rail)
                expected = set() if action == "deny" and index == 1 else set(line[end - 1:end + 1])
                actual = {(i % 32, i // 32) for i in mask(cell)}
                if actual != expected or any(
                    cell.getpixel(p) != colour or not body.getpixel(p)[3] for p in actual
                ):
                    raise ValueError(f"{label} frame {index}: wrong lamp colour or position {actual}")


def check_corners(structures):
    # CardinalCornerSpriteSmoothing uses separate indices for an adjacent
    # material (e.g. a window touching a door). Classic corners join either.
    count = 0
    for folder, prefix, models in (
        ("Walls", "wall", ("solid", "solid-rust", "solid-reinforced", "solid-reinforced-rust",
                           "shuttle", "plastitanium")),
        ("Windows", "window", ("window-base", "window-base-reinf", "window-tinted", "window-plasma",
                              "window-plasma-reinf", "window-uranium", "window-uranium-reinf",
                              "window-shuttle", "window-plastitanium")),
    ):
        for model in models:
            path = structures / folder / (model + ".rsi")
            states = [frames(path, prefix + str(i)) for i in range(14)]
            for i, equivalent in ((3, 1), (4, 2), (7, 6), (8, 5), (9, 5), (10, 5), (11, 6), (12, 6), (13, 6)):
                for a, b in zip(states[i], states[equivalent]):
                    if a[0][1].tobytes() != b[0][1].tobytes():
                        raise ValueError(f"{path}: broken material join {i}/{equivalent}")
            if model in ("solid", "window-base"):
                # First direction is the SE quarter. State 1 joins south, 2 east.
                for i, south, east in ((0, False, False), (1, True, False), (2, False, True), (5, True, True)):
                    pixel = states[i][0][0][1].getpixel
                    fill = pixel((16, 16))
                    if (pixel((16, 31)) == fill, pixel((31, 16)) == fill) != (south, east):
                        raise ValueError(f"{path}: wrong corner orientation {i}")
            count += 1
    # CornerSpriteSmoothing uses a different, three-bit mask. A diagonal
    # on its own must not connect the two cardinal edges.
    for material in ("wood", "brick", "gold", "plasma", "silver", "uranium", "meat", "web", "card"):
        path = structures / "Walls" / (material + ".rsi")
        prefix = "wall" if material == "web" else material
        states = [frames(path, prefix + str(i)) for i in range(8)]
        for direction, a, b in zip(DIRECTIONS, states[0], states[2]):
            if a[0][1].tobytes() != b[0][1].tobytes():
                raise ValueError(f"{path}: diagonal alone changes {direction} edge")
        if material == "wood":
            for i, south, east in ((1, True, False), (4, False, True)):
                pixel = states[i][0][0][1].getpixel
                fill = pixel((16, 16))
                if (pixel((16, 31)) == fill, pixel((31, 16)) == fill) != (south, east):
                    raise ValueError(f"{path}: wrong material corner orientation {i}")
        count += 1
    return count


def verify(resources):
    doors = resources / "Textures/Structures/Doors"
    airlocks = doors / "Airlocks"
    count = 0
    for variant in ("Standard", "Glass"):
        for body in sorted((airlocks / variant).glob("*.rsi")):
            model = body.stem
            if model.endswith("blastdoor"):
                continue
            suffix = AIRLOCKS.get(model, "-shuttle" if model == "shuttle-syndicate" else "")
            lights = airlocks / "Effects" / f"airlock-effects{suffix}.rsi"
            if not suffix:
                lights = airlocks / "Standard/airlock-base.rsi"
            if model in {"cargo-mining", "centcomm-base", "syndicate-base"} or model.startswith("airlock-hatch"):
                lights = body
            check_power(body, lights, model == "firelock-base")
            check_panel(body, lights)
            for action in ("opening", "closing"):
                check_motion(body, lights, action)
            count += 1
    for material in ("windoor", "plasma", "uranium"):
        check_windoor(doors / "Windoors" / (material + ".rsi"))
    if count < 50:
        raise ValueError(f"Missing door variants: only {count} airlocks")
    corners = check_corners(doors.parent)
    print(f"Door masks OK: {count} airlocks, 3 windoors, {corners} wall/window corner sets")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--resources", required=True, type=Path)
    try:
        verify(parser.parse_args().resources)
    except (ValueError, KeyError, OSError, TypeError) as error:
        raise SystemExit(f"Door mask check failed: {error}") from error
