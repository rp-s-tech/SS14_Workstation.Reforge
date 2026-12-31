#!/usr/bin/env python3
"""Check ammunition fill levels after compositing the actual cover, with Pillow.

Run against the complete staged Resources directory, including unmodified states.
The cases mirror the layers, steps and zeroVisible=false of Reforge's ammo YAML.
The independent state list catches mismatched art even when the RSI has every key.
"""
import argparse
from pathlib import Path

from PIL import Image


def cases():
    # Path below Ammunition, bottom layer, magState, steps including empty, cover.
    standard = (None, "incendiary", "practice", "uranium")
    for box, steps, covers in (
        ("anti_materiel", 4, (None,)),
        ("caseless_rifle", 4, (None, "practice")),
        ("light_rifle", 4, standard),
        ("magnum", 4, (*standard, "piercing")),
        ("pistol", 3, standard),
        ("rifle", 4, standard),
    ):
        for cover in covers:
            yield f"Boxes/{box}", "base", "mag", steps, cover
    yield "Boxes/rifle", "base-big", "mag-big", 4, None
    yield "Boxes/magnum", "base", "mag-cap", 4, "capbase"  # BoxCartridgeCap (toy.yml)
    for cover in ("lethal", "beanbag", "flare", "incendiary", "practice", "slug", "tranquilizer", "uranium"):
        suffix = {"lethal": "", "incendiary": "-incend", "tranquilizer": "-tranq"}.get(cover, "-" + cover)
        yield "Boxes/shotgun", "base", "mag" + suffix, 5, cover

    for magazine, steps in (
        ("CaselessRifle/caseless_pistol_mag", 6),
        ("LightRifle/light_rifle_mag", 2),
        ("Pistol/pistol_high_capacity_mag", 6),
        ("Pistol/pistol_mag", 6),
        ("Pistol/smg_mag", 6),
        ("Rifle/rifle_mag", 2),
    ):
        for cover in (None, "stripe"):
            yield f"Magazine/{magazine}", "base", "mag", steps, cover
    yield "Magazine/LightRifle/light_rifle_box", "base", "mag", 8, None
    for base in ("base", "pellets", "beanbag", "slug", "tranquilizer", "uranium"):
        yield "Magazine/Shotgun/m12", base, "mag", 2, None


def load(folder, state):
    path = folder / (state + ".png")
    with Image.open(path) as image:
        if image.size != (32, 32):
            raise ValueError(f"{path}: expected one static 32x32 frame")
        return image.convert("RGBA")


def check(resources):
    ammo = resources / "Textures/Objects/Weapons/Guns/Ammunition"
    count = levels = 0
    for path, bottom, prefix, steps, cover in cases():
        folder = ammo / (path + ".rsi")
        base = load(folder, bottom)
        label = load(folder, cover) if cover else None
        seen = {}
        for step in range(steps):
            # Empty magazines hide the fill layer. Labels render above the fill.
            frame = base
            if step:
                frame = Image.alpha_composite(base, load(folder, f"{prefix}-{step}"))
            if label is not None:
                frame = Image.alpha_composite(frame, label)
            # Ignore invisible RGB in transparent pixels.
            key = frame.convert("RGBa").tobytes()
            if key in seen:
                raise ValueError(
                    f"{path} ({bottom}, {prefix}, {cover}): "
                    f"levels {seen[key]} and {step} are visually identical"
                )
            seen[key] = step
        count += 1
        levels += steps
    print(f"Ammo OK: {count} layer combinations, {levels} distinct fill levels within combinations")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--resources", type=Path, required=True)
    check(parser.parse_args().resources)
