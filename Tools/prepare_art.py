#!/usr/bin/env python3
"""
Turns the raw Drive packs (unzipped into google_drive/x/) into the game-ready PNGs
that Unity imports from Assets/Resources/Art/.

Run once after downloading the packs:
    python3 Tools/prepare_art.py

Needs Pillow (pip install pillow). The output is committed, so CI never needs Drive.

Output layout:
    Art/Characters/<knightN|skeleton>/<anim>.png   horizontal strip, every frame 128x128
    Art/Backgrounds/<forest|mountain|ashen>.png     576x324 (16:9), layers composited
    Art/Props/<kind>_<n>.png                        single trees, bushes, rocks
    Art/Effects/smoke_explosion.png                 horizontal strip, 128x128 frames
    Art/Tiles/tiny_dirt_1.png                       16x16 road tile (Kenney Tiny Town, CC0)
"""
import glob
import os
import re

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "google_drive", "x")
OUT = os.path.join(ROOT, "Assets", "Resources", "Art")
FRAME = 128  # every character frame is FRAME x FRAME pixels


def src(pattern):
    hits = sorted(glob.glob(os.path.join(SRC, pattern)))
    if not hits:
        raise SystemExit("missing in google_drive/x: " + pattern)
    return hits[0]


def natural_key(path):
    return [int(t) if t.isdigit() else t for t in re.split(r"(\d+)", os.path.basename(path))]


def out_path(*parts):
    path = os.path.join(OUT, *parts)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    return path


def save_strip(frames, path):
    strip = Image.new("RGBA", (FRAME * len(frames), FRAME), (0, 0, 0, 0))
    for i, frame in enumerate(frames):
        strip.paste(frame, (i * FRAME, 0))
    strip.save(path, optimize=True)
    print("  strip", os.path.relpath(path, ROOT), len(frames), "frames")


# ---------- Knights (craftpix knight pack, already 128px frames) ----------
KNIGHT_ANIMS = {
    "Idle": "idle",
    "Walk": "walk",
    "Run": "run",
    "Run+Attack": "runattack",
    "Attack 1": "attack1",
    "Attack 2": "attack2",
    "Attack 3": "attack3",
    "Defend": "defend",
    "Hurt": "hurt",
    "Dead": "dead",
    "Jump": "jump",
}


def build_knights():
    for k in (1, 2, 3):
        folder = src("craftpix-net-803217*/Knight_%d" % k)
        for name, anim in KNIGHT_ANIMS.items():
            img = Image.open(os.path.join(folder, name + ".png")).convert("RGBA")
            if img.height != FRAME or img.width % FRAME != 0:
                raise SystemExit("unexpected knight frame size %s %s" % (name, img.size))
            img.save(out_path("Characters", "knight%d" % k, anim + ".png"), optimize=True)
        print("knight", k, "done")


# ---------- Skeleton (craftpix chibi skeleton, 900px frames) ----------
SKELETON_ANIMS = {
    "Idle": "idle",
    "Walking": "walk",
    "Slashing": "attack",
    "Hurt": "hurt",
    "Dying": "dead",
}


def build_skeleton():
    base = src("craftpix-net-140672*/Skeleton_Warrior_1/PNG/PNG Sequences")
    seqs = {}
    for name, anim in SKELETON_ANIMS.items():
        files = sorted(glob.glob(os.path.join(base, name, "*.png")), key=natural_key)
        seqs[anim] = [Image.open(f).convert("RGBA") for f in files]

    # One crop box for every animation, so the feet stay put when the animation changes.
    x0 = y0 = 10 ** 9
    x1 = y1 = -1
    for frames in seqs.values():
        for img in frames:
            box = img.getbbox()
            if box:
                x0, y0 = min(x0, box[0]), min(y0, box[1])
                x1, y1 = max(x1, box[2]), max(y1, box[3])
    pad = 4
    box = (max(0, x0 - pad), max(0, y0 - pad), x1 + pad, y1 + pad)
    w, h = box[2] - box[0], box[3] - box[1]
    side = max(w, h)

    for anim, frames in seqs.items():
        square = []
        for img in frames:
            cell = Image.new("RGBA", (side, side), (0, 0, 0, 0))
            cropped = img.crop(box)
            # centred horizontally, bottom aligned (feet on the same line)
            cell.paste(cropped, ((side - w) // 2, side - h), cropped)
            square.append(cell.resize((FRAME, FRAME), Image.LANCZOS))
        save_strip(square, out_path("Characters", "skeleton", anim + ".png"))


# ---------- Backgrounds ----------
def composite(files, size=(576, 324)):
    base = Image.new("RGBA", size, (0, 0, 0, 0))
    for f in sorted(files, key=natural_key):
        layer = Image.open(f).convert("RGBA")
        if layer.size != size:
            layer = layer.resize(size, Image.NEAREST)
        base = Image.alpha_composite(base, layer)
    return base


def build_backgrounds():
    sets = {
        "forest": src("craftpix-net-823949*/nature_1") + "/*.png",
        "mountain": src("craftpix-net-773023*/m1") + "/*.png",
        "ashen": src("craftpix-901125*/PNG/Postapocalypce1/Bright") + "/*.png",
    }
    for name, pattern in sets.items():
        files = glob.glob(pattern)
        if not files:
            raise SystemExit("no background layers for " + name)
        img = composite(files)
        img.save(out_path("Backgrounds", name + ".png"), optimize=True)
        print("background", name, len(files), "layers")


# ---------- Props ----------
def build_props():
    trees = [f for f in glob.glob(src("craftpix-net-168228*/PNG") + "/*.png")
             if Image.open(f).height >= 150]
    trees = sorted(trees, key=natural_key)[:6]
    for i, f in enumerate(trees, 1):
        Image.open(f).convert("RGBA").save(out_path("Props", "tree_%d.png" % i), optimize=True)

    bushes = sorted(glob.glob(os.path.join(SRC, "craftpix-net-699134*", "PNG", "Bushes*", "*_1.png")),
                    key=natural_key)[:6]
    for i, f in enumerate(bushes, 1):
        Image.open(f).convert("RGBA").save(out_path("Props", "bush_%d.png" % i), optimize=True)

    rocks = sorted(glob.glob(src("craftpix-net-675652*/PNG/canyon_rocks") + "/*.png"), key=natural_key)[:3]
    rocks += sorted(glob.glob(src("craftpix-net-675652*/PNG/cave_rocks") + "/*.png"), key=natural_key)[:3]
    for i, f in enumerate(rocks, 1):
        Image.open(f).convert("RGBA").save(out_path("Props", "rock_%d.png" % i), optimize=True)
    print("props: trees %d, bushes %d, rocks %d" % (len(trees), len(bushes), len(rocks)))


# ---------- Effects (craftpix cartoon smoke pack, 800px frames) ----------
def build_effects():
    # The smoke pack unzips straight into google_drive/x/ (no id prefix).
    folder = os.path.join(SRC, "Smoke Explosion", "PNG")
    files = sorted(glob.glob(os.path.join(folder, "*.png")), key=natural_key)
    if not files:
        raise SystemExit("missing smoke explosion frames in google_drive/x/Smoke Explosion/PNG")
    frames = [Image.open(f).convert("RGBA").resize((FRAME, FRAME), Image.LANCZOS) for f in files]
    save_strip(frames, out_path("Effects", "smoke_explosion.png"))


# ---------- Tiles (Kenney Tiny Town, CC0, 16px tiles on a 17px grid) ----------
# Source: github.com/omirek/math-game (assets/tiny-town/tilemap.png), unzipped to
# google_drive/tiles/math-game-main/assets/tiny-town/tilemap.png (not committed).
TILE_SRC = os.path.join(ROOT, "google_drive", "tiles", "math-game-main", "assets", "tiny-town", "tilemap.png")
TILE_STEP = 17   # 16px tile + 1px gap
TILE_SIZE = 16
# Cells picked for plain, un-bordered fill (col, row). The road uses tiny_dirt_1.
TILE_SHEETS = {
    "tiny_dirt_1": (4, 3),
}


def build_tiles():
    if not os.path.exists(TILE_SRC):
        raise SystemExit("missing tile source: " + os.path.relpath(TILE_SRC, ROOT))
    sheet = Image.open(TILE_SRC).convert("RGBA")
    for name, (col, row) in TILE_SHEETS.items():
        x, y = col * TILE_STEP, row * TILE_STEP
        tile = sheet.crop((x, y, x + TILE_SIZE, y + TILE_SIZE))
        tile.save(out_path("Tiles", name + ".png"), optimize=True)
    print("tiles", len(TILE_SHEETS))


# ---------- Crypt (Kenney Tiny Dungeon, CC0) ----------
# Dark stone walls and maroon floor, plus a lit torch. The torch is a sprite;
# its light is a Light 2D in the game, so it is not baked into the backdrop.
DUNGEON_SRC = os.path.join(ROOT, "google_drive", "tiles", "math-game-main", "assets", "tiny-dungeon", "tilemap.png")
DUNGEON_TILES = {
    "tiny_wall_1": (1, 3),
    "tiny_wall_2": (2, 3),
    "tiny_floor_1": (0, 0),
    "tiny_floor_2": (1, 0),
    "tiny_torch": (5, 2),
}
CRYPT_W, CRYPT_H = 576, 324
CRYPT_WALL_ROWS = 11   # 11 x 16px = 176px of wall, the rest is floor


def build_dungeon_tiles():
    if not os.path.exists(DUNGEON_SRC):
        raise SystemExit("missing dungeon tile source: " + os.path.relpath(DUNGEON_SRC, ROOT))
    sheet = Image.open(DUNGEON_SRC).convert("RGBA")
    tiles = {}
    for name, (col, row) in DUNGEON_TILES.items():
        x, y = col * TILE_STEP, row * TILE_STEP
        tile = sheet.crop((x, y, x + TILE_SIZE, y + TILE_SIZE))
        tile.save(out_path("Tiles", name + ".png"), optimize=True)
        tiles[name] = tile
    print("dungeon tiles", len(tiles))
    return tiles


def build_crypt_backdrop(tiles):
    import random
    rng = random.Random(7)                     # same layout every build
    walls = [tiles["tiny_wall_1"], tiles["tiny_wall_2"]]
    floors = [tiles["tiny_floor_1"], tiles["tiny_floor_2"]]
    canvas = Image.new("RGBA", (CRYPT_W, CRYPT_H), (0, 0, 0, 255))
    for row in range((CRYPT_H + TILE_SIZE - 1) // TILE_SIZE):
        for col in range((CRYPT_W + TILE_SIZE - 1) // TILE_SIZE):
            pool = walls if row < CRYPT_WALL_ROWS else floors
            canvas.paste(rng.choice(pool), (col * TILE_SIZE, row * TILE_SIZE))
    canvas.save(out_path("Backgrounds", "crypt.png"), optimize=True)
    print("background crypt", CRYPT_W, "x", CRYPT_H)


if __name__ == "__main__":
    build_knights()
    build_skeleton()
    build_backgrounds()
    build_props()
    build_effects()
    build_tiles()
    build_crypt_backdrop(build_dungeon_tiles())
    print("done ->", os.path.relpath(OUT, ROOT))
