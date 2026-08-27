"""Extract transparent frog avatars from docs/frog.png (no paper, no drop shadow)."""
from PIL import Image
from collections import deque
import os

src = r"b:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\docs\frog.png"
out_dir = r"b:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\Assets\_Project\Resources\Art"
stream_dir = r"b:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\Assets\StreamingAssets"
os.makedirs(out_dir, exist_ok=True)
os.makedirs(stream_dir, exist_ok=True)

sheet = Image.open(src).convert("RGBA")


def is_paper(r, g, b, a):
    if a < 8:
        return True
    if min(r, g, b) > 235 and max(r, g, b) - min(r, g, b) < 12:
        return True
    if min(r, g, b) > 220 and max(r, g, b) - min(r, g, b) < 14:
        return True
    return False


def is_drop_shadow(r, g, b, a):
    mx, mn = max(r, g, b), min(r, g, b)
    sat = mx - mn
    if a < 40 and sat < 40:
        return True
    # soft grey / olive
    if sat < 24 and 40 <= mx <= 230:
        return True
    # sandy oval under feet (dull beige, not cream belly)
    if 155 <= r <= 245 and 140 <= g <= 230 and 95 <= b <= 200:
        if abs(r - g) < 28 and (r - b) > 18 and (g - b) > 12 and sat < 85:
            if g < 228 or sat < 55:
                return True
    return False


def is_frog_pixel(r, g, b, a):
    """Body, outline, belly, tongue. White sclera is NOT listed — it stays
    only because edge flood-fill cannot cross the black eye outline."""
    if a < 12:
        return False
    mx, mn = max(r, g, b), min(r, g, b)
    sat = mx - mn
    # greens
    if g >= 40 and g >= r - 5 and g > b + 4 and (sat > 20 or g > r + 5):
        return True
    if g > r + 8 and g > b + 8:
        return True
    # black outline / pupils
    if mx < 70 and sat < 40:
        return True
    # cream belly (yellowish)
    if r > 175 and g > 175 and b < 215 and (g - b) > 18 and sat > 24:
        return True
    # pink tongue
    if r > 145 and r > g + 22 and r > b + 18 and g < 155:
        return True
    return False


def clear_from_edges(img: Image.Image) -> Image.Image:
    """Erase paper + drop shadow by flood-fill from borders. Keep enclosed eye whites."""
    img = img.copy()
    px = img.load()
    w, h = img.size
    visited = [[False] * w for _ in range(h)]
    q = deque()
    for x in range(w):
        q.append((x, 0))
        q.append((x, h - 1))
    for y in range(h):
        q.append((0, y))
        q.append((w - 1, y))

    while q:
        x, y = q.popleft()
        if not (0 <= x < w and 0 <= y < h) or visited[y][x]:
            continue
        visited[y][x] = True
        r, g, b, a = px[x, y]

        # Fully enclosed whites (eyes) are never visited through a solid outline.
        if is_frog_pixel(r, g, b, a) and not is_drop_shadow(r, g, b, a):
            continue

        if a < 8 or is_paper(r, g, b, a) or is_drop_shadow(r, g, b, a) or not is_frog_pixel(
            r, g, b, a
        ):
            px[x, y] = (0, 0, 0, 0)
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                if 0 <= nx < w and 0 <= ny < h and not visited[ny][nx]:
                    q.append((nx, ny))
    return img


def keep_largest_blob(img: Image.Image) -> Image.Image:
    px = img.load()
    w, h = img.size
    visited = [[False] * w for _ in range(h)]
    best = []
    for y0 in range(h):
        for x0 in range(w):
            if visited[y0][x0] or px[x0, y0][3] < 16:
                continue
            blob = []
            q = deque([(x0, y0)])
            visited[y0][x0] = True
            while q:
                x, y = q.popleft()
                blob.append((x, y))
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if 0 <= nx < w and 0 <= ny < h and not visited[ny][nx] and px[nx, ny][3] >= 16:
                        visited[ny][nx] = True
                        q.append((nx, ny))
            if len(blob) > len(best):
                best = blob
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    opx = out.load()
    for x, y in best:
        opx[x, y] = px[x, y]
    return out


def tight_bbox(img: Image.Image, thresh=16):
    px = img.load()
    w, h = img.size
    minx, miny, maxx, maxy = w, h, -1, -1
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > thresh:
                minx = min(minx, x)
                miny = min(miny, y)
                maxx = max(maxx, x)
                maxy = max(maxy, y)
    if maxx < 0:
        return None
    return (minx, miny, maxx + 1, maxy + 1)


def to_avatar(region: Image.Image, size: int, pad: int = 6) -> Image.Image:
    cleaned = keep_largest_blob(clear_from_edges(region))
    box = tight_bbox(cleaned)
    if not box:
        return Image.new("RGBA", (size, size), (0, 0, 0, 0))
    x0, y0, x1, y1 = box
    x0 = max(0, x0 - pad)
    y0 = max(0, y0 - pad)
    x1 = min(cleaned.width, x1 + pad)
    y1 = min(cleaned.height, y1 + pad)
    crop = cleaned.crop((x0, y0, x1, y1))
    cw, ch = crop.size
    side = max(cw, ch)
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    canvas.paste(crop, ((side - cw) // 2, (side - ch) // 2), crop)
    return canvas.resize((size, size), Image.Resampling.LANCZOS)


def save_both(img: Image.Image, name: str):
    img.save(os.path.join(out_dir, name))
    img.save(os.path.join(stream_dir, name))
    hist = img.split()[-1].histogram()
    print(name, img.size, "transparent", hist[0], "opaque", sum(hist[200:]))


# Hard regions — keep side above the back pose
regions = {
    "frog.png": ((10, 10, 720, 800), 512),
    "frog_side.png": ((740, 10, 1240, 470), 512),
    "frog_back.png": ((740, 490, 1240, 830), 512),
}

for name, (box, size) in regions.items():
    avatar = to_avatar(sheet.crop(box), size=size, pad=8)
    save_both(avatar, name)

# Eyes for expression row start ~y=806; palette swatches begin below ~y=1070
expr = sheet.crop((30, 790, 1220, 1070))
ew, eh = expr.size
slice_w = ew // 4
for i, name in enumerate(["happy", "surprised", "sleep", "angry"]):
    part = expr.crop((i * slice_w, 0, (i + 1) * slice_w, eh))
    # Match hub frog size so hover swap doesn't shrink / clip
    avatar = to_avatar(part, size=512, pad=6)
    save_both(avatar, f"frog_{name}.png")

sheet.save(os.path.join(out_dir, "frog_sheet.png"))
print("done")
