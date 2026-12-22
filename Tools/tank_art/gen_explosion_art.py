#!/usr/bin/env python3
"""Generate the particle textures used by the tank explosion (Explore.prefab).

All textures are white with alpha only: the particle system tints them with
vertex colour, so the same puff texture carries the amber fire, the dark smoke
and the glow. Colours live in the Unity prefab and follow TankTheme.uss
(amber #f2b545) and the tank/wall palette (navy #0e141f/#1b2230).

Outputs (Assets/game_obj/tank/explosion/):
  * explosion_puff.png   256x256 lumpy soft cloud, used for fireball and smoke
  * explosion_glow.png   128x128 soft radial dot, used for flash and sparks
  * explosion_ring.png   256x256 thin soft ring, used for the shockwave
  * explosion_shard.png   64x64  angular metal shard, used for debris

Usage:
    python gen_explosion_art.py
    python gen_explosion_art.py --out out/explosion
"""
import argparse
import math
import os

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
ASSET_DIR = os.path.join(ROOT, "Assets", "game_obj", "tank", "explosion")


def white_with_alpha(alpha):
    """Build a white RGBA image from an L-mode alpha mask."""
    out = Image.new("RGBA", alpha.size, (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


def make_puff(size=256):
    """Lumpy smoke/fire puff: overlapping discs, blurred into soft edges."""
    ss = 4
    s = size * ss
    mask = Image.new("L", (s, s), 0)
    draw = ImageDraw.Draw(mask)

    # Discs in normalized [-1, 1] units: one core plus a ring of lobes.
    # Deliberately asymmetric so random rotation hides repetition.
    discs = [(0.0, 0.0, 0.46)]
    lobes = [
        (0.36, 0.10, 0.30),
        (-0.32, 0.24, 0.32),
        (0.12, -0.38, 0.30),
        (-0.38, -0.18, 0.27),
        (0.30, 0.36, 0.25),
        (-0.14, 0.42, 0.22),
        (0.46, -0.22, 0.20),
    ]
    discs.extend(lobes)

    c = s / 2.0
    for x, y, r in discs:
        rr = r * c
        cx, cy = c + x * c, c + y * c
        draw.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), fill=255)

    # Soft edge; the core stays opaque because the discs overlap heavily.
    mask = mask.filter(ImageFilter.GaussianBlur(7.5 * ss))
    mask = mask.resize((size, size), Image.LANCZOS)
    return white_with_alpha(mask)


def make_glow(size=128):
    """Soft radial dot with a bright core and smooth falloff to zero."""
    mask = Image.new("L", (size, size), 0)
    px = mask.load()
    half = (size - 1) / 2.0
    for y in range(size):
        for x in range(size):
            dx = (x - half) / half
            dy = (y - half) / half
            d2 = dx * dx + dy * dy
            if d2 >= 1.0:
                continue
            v = (1.0 - d2)
            # Slightly tighter than a plain quadratic so the edge fades cleanly.
            px[x, y] = round(255 * v * v)
    return white_with_alpha(mask)


def make_ring(size=256):
    """Thin soft ring for the shockwave."""
    ss = 4
    s = size * ss
    mask = Image.new("L", (s, s), 0)
    draw = ImageDraw.Draw(mask)
    radius = 0.78 * (s / 2.0)
    width = 0.045 * s
    c = s / 2.0
    draw.ellipse(
        (c - radius, c - radius, c + radius, c + radius),
        outline=255,
        width=round(width),
    )
    mask = mask.filter(ImageFilter.GaussianBlur(0.018 * s))
    mask = mask.resize((size, size), Image.LANCZOS)
    return white_with_alpha(mask)


def make_shard(size=64):
    """Small angular shard silhouette for flying debris."""
    ss = 4
    s = size * ss
    mask = Image.new("L", (s, s), 0)
    draw = ImageDraw.Draw(mask)
    points = [
        (0.36, 0.12),
        (0.68, 0.22),
        (0.80, 0.52),
        (0.58, 0.86),
        (0.30, 0.78),
        (0.18, 0.46),
    ]
    draw.polygon([(x * s, y * s) for x, y in points], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(0.4 * ss))
    mask = mask.resize((size, size), Image.LANCZOS)
    return white_with_alpha(mask)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", default=ASSET_DIR, help="output directory")
    args = parser.parse_args()
    out_dir = args.out
    os.makedirs(out_dir, exist_ok=True)

    images = {
        "explosion_puff.png": make_puff(),
        "explosion_glow.png": make_glow(),
        "explosion_ring.png": make_ring(),
        "explosion_shard.png": make_shard(),
    }
    for name, image in images.items():
        path = os.path.join(out_dir, name)
        image.save(path)
        print("wrote", path)


if __name__ == "__main__":
    main()
