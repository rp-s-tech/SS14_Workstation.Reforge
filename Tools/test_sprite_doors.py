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


def frames(rsi, name):
    """Return one timeline per RSI direction, with exact end times and visible pixels."""
    meta = json.loads((rsi / "meta.json").read_bytes(), parse_float=Decimal)
    state = next((s for s in meta["states"] if s["name"] == name), None)
    if not state or state.get("directions", 1) != 4 or meta["size"] != {"x": 32, "y": 32}:
        raise ValueError(f"{rsi}/{name}: expected four 32x32 directions")
    timings = state.get("delays", [[1]] * 4)
    if len(timings) != 4 or any(not row or min(row) <= 0 for row in timings):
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
    return result


def mask(cell):
    return {i for i, alpha in enumerate(cell.getchannel("A").tobytes()) if alpha}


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


def verify(resources):
    doors = resources / "Textures/Structures/Doors"
    airlocks = doors / "Airlocks"
    count = 0
    for model, suffix in AIRLOCKS.items():
        lights = airlocks / "Effects" / f"airlock-effects{suffix}.rsi"
        variants = ("Standard", "Glass") if model in {
            "airlock-base", "airlock-external", "exo-base", "firelock-base", "shuttle-base"
        } else ("Standard",)
        for variant in variants:
            body = airlocks / variant / (model + ".rsi")
            for action in ("opening", "closing"):
                check_motion(body, lights, action)
            count += 1
    for material in ("windoor", "plasma", "uranium"):
        check_windoor(doors / "Windoors" / (material + ".rsi"))
    print(f"Door masks OK: {count} airlocks, 3 windoors, 4 directions")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--resources", required=True, type=Path)
    try:
        verify(parser.parse_args().resources)
    except (ValueError, KeyError, OSError, TypeError) as error:
        raise SystemExit(f"Door mask check failed: {error}") from error
