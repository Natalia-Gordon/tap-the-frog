from PIL import Image
from pathlib import Path

src = Path(r"B:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\docs\jump-the-frog\jump-buttons.jfif")
img = Image.open(src).convert("RGBA")
w, h = img.size
print(f"source={w}x{h}")

pixels = img.load()


def is_bg(p):
    r, g, b, a = p
    return a < 8 or (r > 245 and g > 245 and b > 245) or (
        min(r, g, b) > 230 and max(r, g, b) - min(r, g, b) < 18
    )


visited = [[False] * w for _ in range(h)]
boxes = []


def flood(sx, sy):
    stack = [(sx, sy)]
    minx = maxx = sx
    miny = maxy = sy
    count = 0
    while stack:
        x, y = stack.pop()
        if x < 0 or y < 0 or x >= w or y >= h or visited[y][x]:
            continue
        if is_bg(pixels[x, y]):
            visited[y][x] = True
            continue
        visited[y][x] = True
        count += 1
        minx = min(minx, x)
        maxx = max(maxx, x)
        miny = min(miny, y)
        maxy = max(maxy, y)
        stack.extend([(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)])
    return count, (minx, miny, maxx, maxy)


for y in range(h):
    for x in range(w):
        if visited[y][x] or is_bg(pixels[x, y]):
            continue
        count, box = flood(x, y)
        if count > 500:
            boxes.append((count, box))

boxes.sort(key=lambda b: b[1][0])
print("regions:", len(boxes))
for i, (c, b) in enumerate(boxes):
    print(i, "pixels", c, "box", b)

if len(boxes) < 2:
    print("FALLBACK half-split")
    minx, miny, maxx, maxy = w, h, 0, 0
    for y in range(h):
        for x in range(w):
            if not is_bg(pixels[x, y]):
                minx = min(minx, x)
                maxx = max(maxx, x)
                miny = min(miny, y)
                maxy = max(maxy, y)
    mid = (minx + maxx) // 2
    boxes = [(0, (minx, miny, mid, maxy)), (0, (mid + 1, miny, maxx, maxy))]

if len(boxes) > 2:
    boxes = sorted(boxes, key=lambda b: b[0], reverse=True)[:2]
    boxes.sort(key=lambda b: b[1][0])

pad = 2


def crop_button(box, out_path: Path):
    minx, miny, maxx, maxy = box
    minx = max(0, minx - pad)
    miny = max(0, miny - pad)
    maxx = min(w - 1, maxx + pad)
    maxy = min(h - 1, maxy + pad)
    cropped = img.crop((minx, miny, maxx + 1, maxy + 1))
    px = cropped.load()
    cw, ch = cropped.size
    for y in range(ch):
        for x in range(cw):
            r, g, b, a = px[x, y]
            if r > 245 and g > 245 and b > 245:
                px[x, y] = (255, 255, 255, 0)
    cropped.save(out_path, "PNG")
    print(f"wrote {out_path} {cropped.size}")


outs = [
    Path(r"B:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\Assets\_Project\Resources\Art\button_jump_one.png"),
    Path(r"B:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\Assets\_Project\Resources\Art\button_jump_double.png"),
]
stream = [
    Path(r"B:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\Assets\StreamingAssets\button_jump_one.png"),
    Path(r"B:\Source\Repos\Natalia-Gordon\Games\tap-the-frog\Assets\StreamingAssets\button_jump_double.png"),
]

for i, out in enumerate(outs):
    crop_button(boxes[i][1], out)
    stream[i].write_bytes(out.read_bytes())
    print(f"copied -> {stream[i]}")

print("DONE")
