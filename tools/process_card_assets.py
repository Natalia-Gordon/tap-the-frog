from PIL import Image
from collections import deque
import os

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(BASE, "Assets", "_Project", "Resources", "Art")


def flood_punch(px, w, h, seed_fn, punch_fn):
    seen = set()
    q = deque()
    for y in range(h):
        for x in range(w):
            if seed_fn(*px[x, y]):
                seen.add((x, y))
                q.append((x, y))
    while q:
        x, y = q.popleft()
        r, g, b, a = px[x, y]
        if punch_fn(r, g, b, a):
            px[x, y] = (0, 0, 0, 0)
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if nx < 0 or ny < 0 or nx >= w or ny >= h or (nx, ny) in seen:
                continue
            nr, ng, nb, na = px[nx, ny]
            if not punch_fn(nr, ng, nb, na):
                continue
            seen.add((nx, ny))
            q.append((nx, ny))
    return seen


def is_exterior_white(r, g, b):
    return r > 230 and g > 230 and b > 225


def is_card_ink(r, g, b):
    # Saturated lime-green frame — exclude pale inner-bevel highlights (g > r but low chroma).
    if g > 110 and g > r + 25 and (g - b) > 25:
        return True
    if r < 90 and g < 110 and b < 70:
        return True
    return False


def is_inner_bevel(r, g, b, a):
    if a < 20:
        return False
    if is_card_ink(r, g, b):
        return False
    if r > 175 and g > 185 and b > 130 and r < 250 and abs(r - g) < 25:
        return True
    if r > 130 and g > 145 and b > 95 and r < 245 and g < 250:
        return True
    # Dark olive inner-lip shadow between green frame and black bezel.
    if 70 < r < 145 and 90 < g < 165 and 40 < b < 105 and g >= r - 5:
        return True
    return False


def is_pit_black(r, g, b, a):
    return a > 200 and r < 70 and g < 80 and b < 35


def is_pit_interior(r, g, b, a):
    """Colors that belong to the recessed preview bowl (not the green frame body)."""
    if a < 20:
        return True
    if is_card_ink(r, g, b) or is_pit_black(r, g, b, a):
        return False
    if r > 230 and g > 230 and b > 225:
        return True
    if r > 175 and g > 185 and b > 130 and r < 250 and abs(r - g) < 25:
        return True
    if r > 130 and g > 145 and b > 95 and r < 245 and g < 250:
        return True
    if 70 < r < 145 and 90 < g < 165 and 40 < b < 105 and g >= r - 5:
        return True
    return False


def flood_pit_interior(px, w, h):
    seen = set()
    q = deque([(w // 2, h // 3)])
    while q:
        x, y = q.popleft()
        if (x, y) in seen or x < 0 or y < 0 or x >= w or y >= h:
            continue
        if not is_pit_interior(*px[x, y]):
            continue
        seen.add((x, y))
        q.extend([(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)])
    return seen


def is_cavity_fill(r, g, b, a):
    return is_pit_interior(r, g, b, a)


def flood_remove_exterior(px, w, h):
    """Remove every non-card pixel reachable from the image border (drop shadow, gray halo)."""
    seen = set()
    q = deque()

    def passable(r, g, b, a):
        if a < 20:
            return True
        return not is_card_ink(r, g, b)

    for x in range(w):
        for y in (0, h - 1):
            if passable(*px[x, y]):
                seen.add((x, y))
                q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if passable(*px[x, y]) and (x, y) not in seen:
                seen.add((x, y))
                q.append((x, y))

    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if nx < 0 or ny < 0 or nx >= w or ny >= h or (nx, ny) in seen:
                continue
            if not passable(*px[nx, ny]):
                continue
            seen.add((nx, ny))
            q.append((nx, ny))

    for x, y in seen:
        px[x, y] = (0, 0, 0, 0)


def process_game_card():
    card = Image.open(os.path.join(BASE, "docs", "game-card.jfif")).convert("RGBA")
    w, h = card.size
    px = card.load()

    flood_punch(
        px, w, h,
        lambda r, g, b, a: is_exterior_white(r, g, b),
        lambda r, g, b, a: is_exterior_white(r, g, b),
    )

    pit_pixels = flood_pit_interior(px, w, h)

    flood_punch(
        px, w, h,
        lambda r, g, b, a: r > 230 and g > 230 and b > 225 and a > 200,
        is_cavity_fill,
    )

    max_green_y = 0
    card_body_bottom = 0
    for y in range(h):
        green_count = 0
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 200 and g > r + 10 and g > 70:
                max_green_y = max(max_green_y, y)
                green_count += 1
            if a > 10 and is_card_ink(r, g, b):
                px[x, y] = (r, g, b, 255)
        if green_count > 400:
            card_body_bottom = y

    # Remove exterior drop shadow / gray halo (everything outside the card ink silhouette).
    flood_remove_exterior(px, w, h)

    xs = [p[0] for p in pit_pixels]
    ys = [p[1] for p in pit_pixels]
    hole = (min(xs), min(ys), max(xs), max(ys))

    # Clear only the pit bowl — keep green-frame shading outside the opening.
    for x, y in pit_pixels:
        px[x, y] = (0, 0, 0, 0)

    # White-base frame body so Unity Image.color tint shows vivid cartoon colors.
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 20:
                continue
            if r < 90 and g < 110 and b < 70:
                px[x, y] = (max(r, 18), max(g, 28), max(b, 8), 255)
            else:
                px[x, y] = (255, 255, 255, a)

    out = os.path.join(ART, "game_card_frame_baked.png")
    card.save(out, "PNG")

    print(f"game_card {w}x{h} hole={hole} max_green_y={max_green_y} card_body_bottom={card_body_bottom}")
    print(f"  PreviewLeft={hole[0]}/{w} PreviewTop={hole[1]}/{h}")
    print(f"  PreviewWidth={(hole[2]-hole[0]+1)}/{w} PreviewHeight={(hole[3]-hole[1]+1)}/{h}")
    print(f"  TitleBandTop={(97 + hole[1]) / 2 / h:.4f}")
    print(f"  StarsBandTop={(max_green_y + hole[3]) / 2 / h:.4f}")
    return w, h, hole, max_green_y


def is_star_backdrop(r, g, b, a):
    if a < 20:
        return True
    if abs(r - g) < 18 and abs(g - b) < 18 and 90 < r < 245:
        return True
    if r > 240 and g > 240 and b > 240:
        return True
    return False


def process_star(src_name, dst_name):
    im = Image.open(os.path.join(BASE, "docs", src_name)).convert("RGBA")
    w, h = im.size
    px = im.load()

    flood_punch(
        px, w, h,
        lambda r, g, b, a: is_star_backdrop(r, g, b, 255),
        lambda r, g, b, a: is_star_backdrop(r, g, b, 255),
    )

    minx, miny, maxx, maxy = w, h, 0, 0
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 20:
                minx = min(minx, x)
                miny = min(miny, y)
                maxx = max(maxx, x)
                maxy = max(maxy, y)

    cropped = im.crop((minx, miny, maxx + 1, maxy + 1))
    out = os.path.join(ART, dst_name)
    cropped.save(out, "PNG")
    print(f"star {src_name} -> {dst_name} {cropped.size}")


if __name__ == "__main__":
    process_game_card()
    process_star("star.jfif", "star_active.png")
    process_star("star-deactivated.jfif", "star_inactive.png")
