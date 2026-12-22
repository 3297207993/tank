#!/usr/bin/env python3
"""Generate the in-game roadblock wall sprite (Assets/game_obj/map/wall.png).

The walls in the main-menu cover (gen_menu_bg.py) are near-black bars with
rounded joints, a soft blurred shadow and a faint cool lip along the edges.
This script bakes the same look into one wall segment so the roadblock prefab
can show it with a single SpriteRenderer.

Canvas conventions (keep them in sync with roadblock.prefab):
  * The sprite is 168x768 px, pixels-per-unit 200 -> 0.84 x 3.84 world units.
  * One wall segment is 3 world units long between grid nodes. The round caps
    are centred on the nodes and extend 0.1 units past them, so neighbouring
    segments overlap into continuous walls and round joints (like cover lines).
  * The wall body stays 0.2 units wide, matching the 0.2 x 3 BoxCollider2D.
  * The child sprite in roadblock.prefab is scaled (1, 1, 1) and tinted white;
    the colours below are baked into the PNG.

Usage:
    python gen_wall_art.py
    python gen_wall_art.py --out out/wall.png
"""
import argparse
import os

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
ASSET = os.path.join(ROOT, "Assets", "game_obj", "map", "wall.png")

PPU = 200
SS = 4  # supersampling factor before downsampling to PPU

# Wall geometry in world units (also mirrored in roadblock.prefab)
BAR_W = 0.2       # same as the BoxCollider2D width
BAR_L = 3.0       # distance between two grid nodes
MARGIN = 0.32     # transparent room for the soft halo
SPR_W = BAR_W + MARGIN * 2            # 0.84
SPR_H = BAR_L + BAR_W + MARGIN * 2    # 3.84

# Palette (same values as gen_menu_bg.py's cover walls)
WALL = (6, 11, 19)        # #060b13 near-black body
WALL_LIP = (46, 70, 100)  # #2e4664 cool lip highlight

# Softness / highlight tuning
HALO_SIGMA = 0.10         # gaussian blur of the outer halo, world units
HALO_ALPHA = 0.30         # peak opacity of the halo
LIP_ALPHA = 0.55
LIP_INSET = 0.05          # distance from the wall edge to the lip centre
LIP_W = 0.028             # lip line width


def build_sprite():
    k = PPU * SS
    w, h = round(SPR_W * k), round(SPR_H * k)
    cx, cy = w / 2, h / 2
    half_w = BAR_W * k / 2
    half_len = BAR_L * k / 2

    # Capsule: straight body from node to node, round caps centred on nodes.
    # The round caps let perpendicular segments merge into round joints and
    # collinear segments overlap, just like the cover's line caps.
    body = Image.new("L", (w, h), 0)
    ImageDraw.Draw(body).rounded_rectangle(
        (cx - half_w, cy - half_len - half_w, cx + half_w, cy + half_len + half_w),
        radius=half_w,
        fill=255,
    )

    # Soft halo around the bar. Like the cover's blurred shadow, but symmetric
    # because horizontal walls are this same sprite rotated 90 degrees.
    halo = body.filter(ImageFilter.GaussianBlur(HALO_SIGMA * k))
    halo = halo.point(lambda v: round(v * HALO_ALPHA))

    # Faint lit lip along both long sides. Lines end at the cap centres (grid
    # nodes) so collinear segments join seamlessly; round end dots keep dead
    # ends soft. The lip sits fully inside the body.
    lip = Image.new("L", (w, h), 0)
    ld = ImageDraw.Draw(lip)
    lw = max(1, round(LIP_W * k))
    ins = LIP_INSET * k
    x_left = cx - half_w + ins
    x_right = cx + half_w - ins
    y0, y1 = cy - half_len, cy + half_len
    ld.line((x_left, y0, x_left, y1), fill=255, width=lw)
    ld.line((x_right, y0, x_right, y1), fill=255, width=lw)
    dot = lw / 2
    for x in (x_left, x_right):
        for y in (y0, y1):
            ld.ellipse((x - dot, y - dot, x + dot, y + dot), fill=255)

    out_size = (round(SPR_W * PPU), round(SPR_H * PPU))
    body_a = body.resize(out_size, Image.LANCZOS)
    halo_a = halo.resize(out_size, Image.LANCZOS)
    lip_a = lip.resize(out_size, Image.LANCZOS)

    # Compose in straight alpha: halo and body share WALL colour, the lip is
    # an opaque overlay inside the body whose colour is lightened toward
    # WALL_LIP. Keeping the base one flat colour avoids soft-edge colour fringing.
    bl, hl, ll = body_a.load(), halo_a.load(), lip_a.load()
    out = Image.new("RGBA", out_size, (*WALL, 0))
    dst = out.load()
    ow, oh = out_size
    span = tuple(lip - wall for lip, wall in zip(WALL_LIP, WALL))
    for y in range(oh):
        for x in range(ow):
            b = bl[x, y] / 255.0
            hgt = hl[x, y] / 255.0
            alpha = hgt + b * (1.0 - hgt)
            lip_mix = ll[x, y] / 255.0 * LIP_ALPHA * b
            dst[x, y] = (
                round(WALL[0] + span[0] * lip_mix),
                round(WALL[1] + span[1] * lip_mix),
                round(WALL[2] + span[2] * lip_mix),
                round(alpha * 255),
            )
    return out


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=ASSET)
    args = parser.parse_args()
    img = build_sprite()
    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    img.save(args.out, optimize=True)
    print(f"wrote {args.out} ({img.width}x{img.height}, {img.width / PPU:g}x{img.height / PPU:g} units at {PPU} PPU)")


if __name__ == "__main__":
    main()
