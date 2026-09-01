from PIL import Image
from collections import deque
import os

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(BASE, "Assets", "_Project", "Resources", "Art")
STREAMING = os.path.join(BASE, "Assets", "StreamingAssets")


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


def flood_punch_from_border(px, w, h, punch_fn):
    """Remove backdrop connected to the image border only — keeps interior white gloss."""
    seen = set()
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if punch_fn(*px[x, y]):
                seen.add((x, y))
                q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if (x, y) in seen:
                continue
            if punch_fn(*px[x, y]):
                seen.add((x, y))
                q.append((x, y))
    while q:
        x, y = q.popleft()
        if punch_fn(*px[x, y]):
            px[x, y] = (0, 0, 0, 0)
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if nx < 0 or ny < 0 or nx >= w or ny >= h or (nx, ny) in seen:
                continue
            if not punch_fn(*px[nx, ny]):
                continue
            seen.add((nx, ny))
            q.append((nx, ny))
    return seen


def punch_jpeg_halo(px, w, h, passes=6):
    """Remove near-white / gray JPEG fringe that touches transparent pixels."""
    def is_halo(r, g, b, a):
        if a < 35:
            return True
        chroma = max(r, g, b) - min(r, g, b)
        luma = (r + g + b) / 3.0
        if chroma <= 40 and luma >= 155:
            return True
        if r >= 215 and g >= 205 and b >= 185 and chroma < 55:
            return True
        if a < 210 and luma > 150 and chroma < 50:
            return True
        return False

    for _ in range(passes):
        to_clear = []
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if a < 8:
                    continue
                if not is_halo(r, g, b, a):
                    continue
                touches_clear = False
                for dy in (-2, -1, 0, 1, 2):
                    for dx in (-2, -1, 0, 1, 2):
                        if dx == 0 and dy == 0:
                            continue
                        nx, ny = x + dx, y + dy
                        if nx < 0 or ny < 0 or nx >= w or ny >= h or px[nx, ny][3] < 30:
                            touches_clear = True
                            break
                    if touches_clear:
                        break
                if touches_clear:
                    to_clear.append((x, y))
        for x, y in to_clear:
            px[x, y] = (0, 0, 0, 0)


def remove_tiny_specs(px, w, h, max_pixels=20):
    """Drop isolated cutout crumbs left after JPEG punch."""
    visited = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if visited[y][x] or px[x, y][3] < 40:
                continue
            q = deque([(x, y)])
            visited[y][x] = True
            cells = [(x, y)]
            while q:
                cx, cy = q.popleft()
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or visited[ny][nx]:
                        continue
                    if px[nx, ny][3] < 40:
                        continue
                    visited[ny][nx] = True
                    q.append((nx, ny))
                    cells.append((nx, ny))
            if len(cells) <= max_pixels:
                for cx, cy in cells:
                    px[cx, cy] = (0, 0, 0, 0)


def is_exterior_white(r, g, b):
    return r > 210 and g > 210 and b > 200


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
    # Checkerboard / gray matte around the art.
    if abs(r - g) < 18 and abs(g - b) < 18 and 55 < r < 245:
        return True
    # Near-white page background (not the glossy highlight — that is punched
    # only when connected to the image border).
    if r > 240 and g > 240 and b > 240:
        return True
    return False


def fill_star_highlight_holes(px, w, h):
    """Fill transparent pockets inside the star (punched white gloss) with white shading."""
    # Collect closed transparent components that do not touch the image border.
    visited = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if visited[y][x] or px[x, y][3] >= 20:
                continue
            q = deque([(x, y)])
            visited[y][x] = True
            cells = []
            touches_border = False
            while q:
                cx, cy = q.popleft()
                cells.append((cx, cy))
                if cx == 0 or cy == 0 or cx == w - 1 or cy == h - 1:
                    touches_border = True
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or visited[ny][nx]:
                        continue
                    if px[nx, ny][3] >= 20:
                        continue
                    visited[ny][nx] = True
                    q.append((nx, ny))
            if touches_border or len(cells) < 2:
                continue

            # Sample nearby opaque highlight / body color for fill.
            samples = []
            for cx, cy in cells:
                for nx, ny in (
                    (cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1),
                    (cx + 2, cy), (cx - 2, cy), (cx, cy + 2), (cx, cy - 2),
                ):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h:
                        continue
                    r, g, b, a = px[nx, ny]
                    if a < 200:
                        continue
                    samples.append((r, g, b))
            if not samples:
                fill = (255, 252, 240, 255)
            else:
                # Prefer brightest samples (gloss) when available.
                samples.sort(key=lambda c: c[0] + c[1] + c[2], reverse=True)
                top = samples[: max(1, len(samples) // 4)]
                fr = sum(c[0] for c in top) // len(top)
                fg = sum(c[1] for c in top) // len(top)
                fb = sum(c[2] for c in top) // len(top)
                fill = (fr, fg, fb, 255)

            for cx, cy in cells:
                px[cx, cy] = fill


def process_star(src_name, dst_name):
    im = Image.open(os.path.join(BASE, "docs", src_name)).convert("RGBA")
    w, h = im.size
    px = im.load()

    # Border-only punch keeps the white glossy highlight on the star face.
    flood_punch_from_border(px, w, h, lambda r, g, b, a: is_star_backdrop(r, g, b, 255))
    fill_star_highlight_holes(px, w, h)
    remove_white_edge_fringe(px, w, h, passes=3)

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
    os.makedirs(STREAMING, exist_ok=True)
    cropped.save(os.path.join(STREAMING, dst_name), "PNG")
    print(f"star {src_name} -> {dst_name} {cropped.size}")


def is_button_backdrop(r, g, b, a):
    if a < 20:
        return True
    # Light and dark checkerboard squares (~65–144 in source art).
    if abs(r - g) < 18 and abs(g - b) < 18 and 55 < r < 245:
        return True
    if r > 240 and g > 240 and b > 240:
        return True
    return False


def remove_white_edge_fringe(px, w, h, passes=6):
    """Punch cream/peach halo from white-bg AA (keeps interior gloss + brown outline)."""
    def is_pale_fringe(r, g, b):
        luma = (r + g + b) / 3.0
        # Dark brown stroke stays; pale AA against white goes.
        if luma < 122:
            return False
        if r < 150:
            return False
        if g < 110 and b < 85:
            return False
        return True

    for _ in range(passes):
        to_clear = []
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if a < 20 or not is_pale_fringe(r, g, b):
                    continue
                touches_clear = False
                for dy in (-2, -1, 0, 1, 2):
                    for dx in (-2, -1, 0, 1, 2):
                        if dx == 0 and dy == 0:
                            continue
                        nx, ny = x + dx, y + dy
                        if nx < 0 or ny < 0 or nx >= w or ny >= h or px[nx, ny][3] < 40:
                            touches_clear = True
                            break
                    if touches_clear:
                        break
                if touches_clear:
                    to_clear.append((x, y))
        for x, y in to_clear:
            px[x, y] = (0, 0, 0, 0)


def _opaque_components(px, w, h, min_pixels=500):
    visited = [[False] * w for _ in range(h)]
    comps = []
    for y in range(h):
        for x in range(w):
            if visited[y][x] or px[x, y][3] < 20:
                continue
            q = deque([(x, y)])
            visited[y][x] = True
            minx = maxx = x
            miny = maxy = y
            count = 0
            while q:
                cx, cy = q.popleft()
                count += 1
                minx = min(minx, cx)
                maxx = max(maxx, cx)
                miny = min(miny, cy)
                maxy = max(maxy, cy)
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or visited[ny][nx]:
                        continue
                    if px[nx, ny][3] < 20:
                        continue
                    visited[ny][nx] = True
                    q.append((nx, ny))
            if count >= min_pixels:
                comps.append((minx, miny, maxx, maxy, count))
    comps.sort(key=lambda c: c[0])
    return comps


def _crop_to_shared_canvas(im, boxes):
    """Crop each box and pad onto identical transparent canvases sized to the max extents."""
    widths = [maxx - minx + 1 for minx, miny, maxx, maxy, _ in boxes]
    heights = [maxy - miny + 1 for minx, miny, maxx, maxy, _ in boxes]
    cw, ch = max(widths), max(heights)
    outs = []
    for minx, miny, maxx, maxy, _ in boxes:
        crop = im.crop((minx, miny, maxx + 1, maxy + 1))
        canvas = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
        ox = (cw - crop.size[0]) // 2
        oy = (ch - crop.size[1]) // 2
        canvas.paste(crop, (ox, oy), crop)
        outs.append(canvas)
    return outs


def process_jump_button(src_name, dst_name):
    im = Image.open(os.path.join(BASE, "docs", src_name)).convert("RGBA")
    w, h = im.size
    px = im.load()

    flood_punch_from_border(px, w, h, lambda r, g, b, a: is_button_backdrop(r, g, b, 255))
    remove_white_edge_fringe(px, w, h)

    minx, miny, maxx, maxy = w, h, 0, 0
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 20 and not is_button_backdrop(r, g, b, a):
                minx = min(minx, x)
                miny = min(miny, y)
                maxx = max(maxx, x)
                maxy = max(maxy, y)

    cropped = im.crop((minx, miny, maxx + 1, maxy + 1))
    out = os.path.join(ART, dst_name)
    cropped.save(out, "PNG")
    os.makedirs(STREAMING, exist_ok=True)
    cropped.save(os.path.join(STREAMING, dst_name), "PNG")
    print(f"button {src_name} -> {dst_name} {cropped.size}")


def process_jump_buttons_pair():
    """Split docs/jump-buttons.jfif into matched one/double PNGs (same canvas size)."""
    im = Image.open(os.path.join(BASE, "docs", "jump-buttons.jfif")).convert("RGBA")
    w, h = im.size
    px = im.load()

    # Border-only punch keeps the white glossy highlight inside each button.
    flood_punch_from_border(px, w, h, lambda r, g, b, a: is_button_backdrop(r, g, b, 255))
    remove_white_edge_fringe(px, w, h)

    comps = _opaque_components(px, w, h)
    if len(comps) < 2:
        raise RuntimeError(f"expected 2 jump buttons in jump-buttons.jfif, found {len(comps)}")

    one, double = _crop_to_shared_canvas(im, comps[:2])
    os.makedirs(STREAMING, exist_ok=True)
    for name, img in (("button_jump_one.png", one), ("button_jump_double.png", double)):
        ipx = img.load()
        remove_white_edge_fringe(ipx, img.size[0], img.size[1])
        img.save(os.path.join(ART, name), "PNG")
        img.save(os.path.join(STREAMING, name), "PNG")
        print(f"button jump-buttons.jfif -> {name} {img.size}")


def process_lily_pad():
    im = Image.open(os.path.join(BASE, "docs", "lili_pad.jfif")).convert("RGBA")
    w, h = im.size
    px = im.load()

    flood_punch_from_border(px, w, h, lambda r, g, b, a: is_button_backdrop(r, g, b, 255))
    remove_white_edge_fringe(px, w, h, passes=4)

    minx, miny, maxx, maxy = w, h, 0, 0
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 20:
                minx = min(minx, x)
                miny = min(miny, y)
                maxx = max(maxx, x)
                maxy = max(maxy, y)

    cropped = im.crop((minx, miny, maxx + 1, maxy + 1))
    name = "lily_pad.png"
    cropped.save(os.path.join(ART, name), "PNG")
    os.makedirs(STREAMING, exist_ok=True)
    cropped.save(os.path.join(STREAMING, name), "PNG")
    print(f"lily lili_pad.jfif -> {name} {cropped.size}")


def _fill_rect_from_neighbors(im, box, sample_box):
    """Paint box using average color sampled from sample_box (simple UI wipe)."""
    px = im.load()
    sx0, sy0, sx1, sy1 = sample_box
    samples = []
    for y in range(sy0, sy1):
        for x in range(sx0, sx1):
            r, g, b, a = px[x, y]
            samples.append((r, g, b))
    if not samples:
        fill = (120, 180, 220, 255)
    else:
        fr = sum(c[0] for c in samples) // len(samples)
        fg = sum(c[1] for c in samples) // len(samples)
        fb = sum(c[2] for c in samples) // len(samples)
        fill = (fr, fg, fb, 255)
    x0, y0, x1, y1 = box
    for y in range(y0, y1):
        for x in range(x0, x1):
            px[x, y] = fill


def process_jump_game_bg():
    """Bake landscape plate + floating cloud sprites from docs/."""
    docs = os.path.join(BASE, "docs")
    src = _first_existing(
        docs,
        (
            "jump-the-frog-background-basic.jfif",
            "jump-the-frog-background.jfif",
            "jump-the-frog-background.jpg",
            "jump-the-frog-background.png",
            "24646.jpg",
        ),
    )
    if src is None:
        print("jump game bg: no full background source in docs/")
    else:
        im = Image.open(src).convert("RGBA")
        im = _crop_near_white_border(im)
        im = _cap_max_side(im, 2048)
        _save_art_png(im, "jump_game_bg.png")

    process_jump_cloud_sprites()
    process_jump_rules_popup()
    process_jump_timer()


def process_jump_timer():
    """Bake stopwatch HUD from docs/timer.jfif (preferred) / taimer.jfif.

    Keep the yellow disc behind the icon. Punch only the white page corners to alpha.
    """
    docs = os.path.join(BASE, "docs")
    src = _first_existing(
        docs,
        ("timer.jfif", "timer.jpg", "timer.png", "taimer.jfif", "taimer.jpg", "taimer.png"),
    )
    if src is None:
        print("jump timer: source missing (docs/timer.jfif)")
        return

    im = Image.open(src).convert("RGBA")
    w, h = im.size
    px = im.load()

    def is_yellow_disc(r, g, b):
        # Mustard/gold circle behind the timer — must be preserved.
        return r >= 190 and g >= 130 and b <= 120 and r > g > b and (r - b) >= 70

    def is_white_page(r, g, b, a=255):
        if a < 8:
            return True
        if is_yellow_disc(r, g, b):
            return False
        chroma = max(r, g, b) - min(r, g, b)
        luma = (r + g + b) / 3.0
        dist = ((255 - r) ** 2 + (255 - g) ** 2 + (255 - b) ** 2) ** 0.5
        if dist < 42:
            return True
        if chroma <= 18 and luma >= 230:
            return True
        if chroma <= 22 and min(r, g, b) >= 235:
            return True
        return False

    flood_punch_from_border(px, w, h, is_white_page)

    # Peel white AA fringe next to transparency only — never touch yellow.
    for _ in range(4):
        to_clear = []
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if a < 8 or is_yellow_disc(r, g, b):
                    continue
                chroma = max(r, g, b) - min(r, g, b)
                luma = (r + g + b) / 3.0
                if not (chroma <= 22 and luma >= 220):
                    continue
                touches_clear = False
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        if dx == 0 and dy == 0:
                            continue
                        nx, ny = x + dx, y + dy
                        if nx < 0 or ny < 0 or nx >= w or ny >= h or px[nx, ny][3] < 20:
                            touches_clear = True
                            break
                    if touches_clear:
                        break
                if touches_clear:
                    to_clear.append((x, y))
        for x, y in to_clear:
            px[x, y] = (0, 0, 0, 0)

    minx, miny, maxx, maxy = w, h, 0, 0
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 20:
                minx = min(minx, x)
                miny = min(miny, y)
                maxx = max(maxx, x)
                maxy = max(maxy, y)

    if maxx <= minx or maxy <= miny:
        print("jump timer: empty after punch")
        return

    cropped = im.crop((minx, miny, maxx + 1, maxy + 1))
    cropped = _cap_max_side(cropped, 768)
    _save_art_png(cropped, "jump_timer.png")
    print(f"timer: {os.path.basename(src)} -> jump_timer.png {cropped.size}")


def process_jump_rules_popup():
    """Bake parchment rules popup from docs/jump-the-frog-popup.jfif.

    Keep parchment opaque. Transparent only outside the frame.
    Strip JPEG black/white speck grid from the exterior.
    """
    docs = os.path.join(BASE, "docs")
    src = _first_existing(
        docs,
        (
            "jump-the-frog-popup.jfif",
            "jump-the-frog-popup.png",
            "jump-the-frog-popup.jpg",
            "jump-the-frg-klalim.jfif",
            "jump-the-frg-klalim.jpg",
            "jump-the-frg-klalim.png",
        ),
    )
    if src is None:
        print("rules popup: source missing")
        return

    im = Image.open(src).convert("RGBA")
    w, h = im.size
    px = im.load()

    def is_parchment(r, g, b):
        return r >= 210 and g >= 190 and b >= 150 and r >= g >= b and (r - b) >= 18

    def is_art_color(r, g, b):
        chroma = max(r, g, b) - min(r, g, b)
        if g > r + 15 and g > b + 10:
            return True  # green pads / leaves / button
        if b > r + 20 and b > g - 10:
            return True  # blue splash
        if r > g + 10 and g >= b and chroma >= 12:
            return True  # brown wood
        if is_parchment(r, g, b):
            return True
        return False

    def is_page_backdrop(r, g, b, a=255):
        if a < 8:
            return True
        if is_parchment(r, g, b):
            return False
        chroma = max(r, g, b) - min(r, g, b)
        luma = (r + g + b) / 3.0
        if is_art_color(r, g, b):
            return False
        # White / pale page + black-and-white speck grid connected to border.
        if chroma <= 22 and luma >= 160:
            return True
        if chroma <= 28 and min(r, g, b) >= 220:
            return True
        if chroma <= 24 and luma <= 70:
            return True
        if chroma <= 18 and luma <= 110:
            return True
        return False

    flood_punch_from_border(px, w, h, is_page_backdrop)

    # Keep art-colored components; drop gray/black/white speck islands.
    visited = [[False] * w for _ in range(h)]
    keep = set()
    for y in range(h):
        for x in range(w):
            if visited[y][x] or px[x, y][3] < 40:
                continue
            q = deque([(x, y)])
            visited[y][x] = True
            cells = [(x, y)]
            while q:
                cx, cy = q.popleft()
                for nx, ny in (
                    (cx + 1, cy),
                    (cx - 1, cy),
                    (cx, cy + 1),
                    (cx, cy - 1),
                    (cx + 1, cy + 1),
                    (cx + 1, cy - 1),
                    (cx - 1, cy + 1),
                    (cx - 1, cy - 1),
                ):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or visited[ny][nx]:
                        continue
                    if px[nx, ny][3] < 40:
                        continue
                    visited[ny][nx] = True
                    q.append((nx, ny))
                    cells.append((nx, ny))
            if len(cells) < 80:
                continue
            art = sum(1 for cx, cy in cells if is_art_color(*px[cx, cy][:3]))
            art_ratio = art / len(cells)
            if len(cells) >= 8000 or art_ratio >= 0.42:
                keep.update(cells)

    for y in range(h):
        for x in range(w):
            if px[x, y][3] >= 40 and (x, y) not in keep:
                px[x, y] = (0, 0, 0, 0)

    def is_solid_art(r, g, b):
        """True only for real painted body / ink — not pale JPEG fringe."""
        if is_parchment(r, g, b):
            return True
        chroma = max(r, g, b) - min(r, g, b)
        luma = (r + g + b) / 3.0
        if g > r + 20 and g > b + 14 and chroma >= 26 and luma <= 205:
            return True  # lily / leaf / button green
        if r > g + 12 and g >= b - 10 and chroma >= 18 and luma <= 165:
            return True  # wood + parchment ink outline
        if b > r + 28 and b > g + 10 and chroma >= 30 and luma <= 205:
            return True  # water splash body
        return False

    # Shave pale/dark JPEG fringe glued to the cutout (tinted white/gray/black dots & lines).
    for _ in range(10):
        to_clear = []
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if a < 8 or is_solid_art(r, g, b):
                    continue
                near = False
                for dy in (-2, -1, 0, 1, 2):
                    for dx in (-2, -1, 0, 1, 2):
                        if dx == 0 and dy == 0:
                            continue
                        nx, ny = x + dx, y + dy
                        if nx < 0 or ny < 0 or nx >= w or ny >= h or px[nx, ny][3] < 20:
                            near = True
                            break
                    if near:
                        break
                if near:
                    to_clear.append((x, y))
        if not to_clear:
            break
        for x, y in to_clear:
            px[x, y] = (0, 0, 0, 0)

    # One more tight pass: any non-solid pixel directly adjacent to clear.
    for _ in range(4):
        to_clear = []
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if a < 8 or is_solid_art(r, g, b):
                    continue
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or px[nx, ny][3] < 20:
                        to_clear.append((x, y))
                        break
        if not to_clear:
            break
        for x, y in to_clear:
            px[x, y] = (0, 0, 0, 0)

    # Drop leftover speck islands (keep real splash blobs that are solid art).
    visited2 = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if visited2[y][x] or px[x, y][3] < 40:
                continue
            q = deque([(x, y)])
            visited2[y][x] = True
            cells = [(x, y)]
            solid_n = 0
            while q:
                cx, cy = q.popleft()
                if is_solid_art(*px[cx, cy][:3]):
                    solid_n += 1
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or visited2[ny][nx]:
                        continue
                    if px[nx, ny][3] < 40:
                        continue
                    visited2[ny][nx] = True
                    q.append((nx, ny))
                    cells.append((nx, ny))
            n = len(cells)
            if n >= 20000:
                continue
            if n <= 1200 and solid_n / n < 0.35:
                for cx, cy in cells:
                    px[cx, cy] = (0, 0, 0, 0)

    # Last crumbs: tiny islands + remaining B/W pixels on the cutout edge.
    visited3 = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if visited3[y][x] or px[x, y][3] < 40:
                continue
            q = deque([(x, y)])
            visited3[y][x] = True
            cells = [(x, y)]
            while q:
                cx, cy = q.popleft()
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or visited3[ny][nx]:
                        continue
                    if px[nx, ny][3] < 40:
                        continue
                    visited3[ny][nx] = True
                    q.append((nx, ny))
                    cells.append((nx, ny))
            if len(cells) < 60:
                for cx, cy in cells:
                    px[cx, cy] = (0, 0, 0, 0)

    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 40 or is_parchment(r, g, b):
                continue
            chroma = max(r, g, b) - min(r, g, b)
            luma = (r + g + b) / 3.0
            if chroma > 28 or not (luma >= 200 or luma <= 55):
                continue
            if any(
                nx < 0 or ny < 0 or nx >= w or ny >= h or px[nx, ny][3] < 20
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
            ):
                px[x, y] = (0, 0, 0, 0)

    exterior = set()
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if px[x, y][3] < 40:
                exterior.add((x, y))
                q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if (x, y) in exterior:
                continue
            if px[x, y][3] < 40:
                exterior.add((x, y))
                q.append((x, y))
    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if nx < 0 or ny < 0 or nx >= w or ny >= h or (nx, ny) in exterior:
                continue
            if px[nx, ny][3] >= 40:
                continue
            exterior.add((nx, ny))
            q.append((nx, ny))

    fill = (248, 232, 196, 255)
    for y in range(h):
        for x in range(w):
            if px[x, y][3] < 40 and (x, y) not in exterior:
                px[x, y] = fill
            elif px[x, y][3] > 0 and is_parchment(*px[x, y][:3]):
                r, g, b, _ = px[x, y]
                px[x, y] = (r, g, b, 255)

    im = _crop_alpha_bounds(im)
    _save_art_png(im, "jump_rules_popup.png")
    print(f"rules popup: {os.path.basename(src)} → jump_rules_popup.png ({im.size[0]}x{im.size[1]})")


def process_jump_cloud_sprites(max_clouds=8):
    """Extract transparent cloud PNGs from the ananim sprite sheet."""
    docs = os.path.join(BASE, "docs")
    src = _first_existing(
        docs,
        (
            "jump-the-frog-background-ananim.jfif",
            "jump-the-frog-background-clouds.jfif",
        ),
    )
    if src is None:
        print("cloud sprites: source missing")
        return

    sheet = Image.open(src).convert("RGBA")
    sheet = _punch_near_white(sheet)
    boxes = _find_cloud_boxes(sheet)
    boxes.sort(key=lambda b: -b[4])

    for i in range(max_clouds):
        name = f"jump_cloud_{i:02d}.png"
        art_path = os.path.join(ART, name)
        stream_path = os.path.join(STREAMING, name)
        for path in (art_path, stream_path):
            if os.path.isfile(path):
                os.remove(path)

    picked = 0
    for x0, y0, x1, y1, _ in boxes:
        if picked >= max_clouds:
            break
        cloud = sheet.crop((x0, y0, x1, y1))
        cloud = _crop_alpha_bounds(cloud)
        if cloud.size[0] < 24 or cloud.size[1] < 16:
            continue
        _save_art_png(cloud, f"jump_cloud_{picked:02d}.png")
        picked += 1

    print(f"cloud sprites: {picked} from {os.path.basename(src)}")


def _find_cloud_boxes(sheet):
    px = sheet.load()
    w, h = sheet.size
    seen = [[False] * w for _ in range(h)]
    boxes = []

    def opaque(x, y):
        return px[x, y][3] > 40

    for y in range(h):
        for x in range(w):
            if seen[y][x] or not opaque(x, y):
                continue
            q = deque([(x, y)])
            seen[y][x] = True
            minx = maxx = x
            miny = maxy = y
            count = 0
            while q:
                cx, cy = q.popleft()
                count += 1
                minx = min(minx, cx)
                maxx = max(maxx, cx)
                miny = min(miny, cy)
                maxy = max(maxy, cy)
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or seen[ny][nx]:
                        continue
                    if not opaque(nx, ny):
                        continue
                    seen[ny][nx] = True
                    q.append((nx, ny))
            bw, bh = maxx - minx + 1, maxy - miny + 1
            if count >= 80 and bw >= 24 and bh >= 16:
                boxes.append((minx, miny, maxx + 1, maxy + 1, count))
    return boxes


def _crop_alpha_bounds(im):
    px = im.load()
    w, h = im.size
    minx, miny, maxx, maxy = w, h, 0, 0
    found = False
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 16:
                found = True
                minx = min(minx, x)
                maxx = max(maxx, x)
                miny = min(miny, y)
                maxy = max(maxy, y)
    if not found:
        return im
    return im.crop((minx, miny, maxx + 1, maxy + 1))


def process_jump_parallax_layers():
    """Bake artist parallax layers: clouds sheet, hills strip, water strip."""
    docs = os.path.join(BASE, "docs")
    os.makedirs(STREAMING, exist_ok=True)

    clouds_src = _first_existing(
        docs,
        (
            "jump-the-frog-background-ananim.jfif",
            "jump-the-frog-background-clouds.jfif",
            "jump_bg_clouds.png",
        ),
    )
    hills_src = _first_existing(
        docs,
        (
            "jump-the-frog-background-hills.jfif",
            "jump_bg_hills.png",
        ),
    )
    water_src = _first_existing(
        docs,
        (
            "jump-the-frog-background-water.jfif",
            "jump_bg_water.png",
        ),
    )

    if clouds_src:
        sheet = Image.open(clouds_src).convert("RGBA")
        sheet = _punch_near_white(sheet)
        strip = _compose_cloud_strip(sheet, out_w=2048, out_h=320)
        _save_art_png(strip, "jump_bg_clouds.png")
    else:
        print("parallax: clouds source missing")

    if hills_src:
        hills = Image.open(hills_src).convert("RGBA")
        hills = _crop_near_white_border(hills)
        hills = _cap_max_side(hills, 2048)
        _save_art_png(hills, "jump_bg_hills.png")
    else:
        print("parallax: hills source missing")

    if water_src:
        water = Image.open(water_src).convert("RGBA")
        water = _crop_near_white_border(water)
        water = _cap_max_side(water, 2048)
        _save_art_png(water, "jump_bg_water.png")
    else:
        print("parallax: water source missing")


def _first_existing(folder, names):
    for name in names:
        path = os.path.join(folder, name)
        if os.path.isfile(path):
            return path
    return None


def _save_art_png(image, name):
    image.save(os.path.join(ART, name), "PNG")
    os.makedirs(STREAMING, exist_ok=True)
    image.save(os.path.join(STREAMING, name), "PNG")
    print(f"bg -> {name} {image.size}")


def _cap_max_side(im, max_side):
    w, h = im.size
    scale = min(1.0, max_side / float(max(w, h)))
    if scale >= 1.0:
        return im
    return im.resize((int(w * scale), int(h * scale)), Image.Resampling.LANCZOS)


def _crop_near_white_border(im):
    px = im.load()
    w, h = im.size

    def is_content(r, g, b, a):
        if a < 16:
            return False
        return not (r > 245 and g > 245 and b > 245)

    minx, miny, maxx, maxy = w, h, 0, 0
    found = False
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if is_content(r, g, b, a):
                found = True
                minx = min(minx, x)
                maxx = max(maxx, x)
                miny = min(miny, y)
                maxy = max(maxy, y)
    if not found:
        return im
    return im.crop((minx, miny, maxx + 1, maxy + 1))


def _punch_near_white(im, thresh=242):
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if r >= thresh and g >= thresh and b >= thresh:
                px[x, y] = (r, g, b, 0)
    return im


def _compose_cloud_strip(sheet, out_w=2048, out_h=320):
    """Turn a cloud sprite sheet into one wide transparent scrolling strip."""
    px = sheet.load()
    w, h = sheet.size
    seen = [[False] * w for _ in range(h)]
    boxes = []

    def opaque(x, y):
        return px[x, y][3] > 40

    for y in range(h):
        for x in range(w):
            if seen[y][x] or not opaque(x, y):
                continue
            q = deque([(x, y)])
            seen[y][x] = True
            minx = maxx = x
            miny = maxy = y
            count = 0
            while q:
                cx, cy = q.popleft()
                count += 1
                minx = min(minx, cx)
                maxx = max(maxx, cx)
                miny = min(miny, cy)
                maxy = max(maxy, cy)
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or seen[ny][nx]:
                        continue
                    if not opaque(nx, ny):
                        continue
                    seen[ny][nx] = True
                    q.append((nx, ny))
            bw, bh = maxx - minx + 1, maxy - miny + 1
            if count >= 80 and bw >= 24 and bh >= 16:
                boxes.append((minx, miny, maxx + 1, maxy + 1, count))

    boxes.sort(key=lambda b: -b[4])
    canvas = Image.new("RGBA", (out_w, out_h), (0, 0, 0, 0))
    if not boxes:
        return sheet.resize((out_w, out_h), Image.Resampling.LANCZOS)

    x_cursor = 40
    for i, (x0, y0, x1, y1, _) in enumerate(boxes[:12]):
        cloud = sheet.crop((x0, y0, x1, y1))
        cw, ch = cloud.size
        scale = min(1.0, 220 / float(max(cw, ch)))
        if scale < 1.0:
            cloud = cloud.resize(
                (max(1, int(cw * scale)), max(1, int(ch * scale))),
                Image.Resampling.LANCZOS,
            )
            cw, ch = cloud.size
        if x_cursor + cw > out_w - 20:
            x_cursor = 40 + (i % 5) * 30
        yy = 20 + (i * 37) % max(1, out_h - ch - 40)
        canvas.alpha_composite(cloud, (x_cursor, yy))
        x_cursor += cw + 50 + (i % 3) * 20

    return canvas


def process_frog_with_clock():
    """Bake docs/frog_with_clock.jfif → transparent frog_with_clock.png (exact aspect)."""
    docs = os.path.join(BASE, "docs")
    src = _first_existing(docs, ("frog_with_clock.jfif", "frog_with_clock.png", "frog_with_clock.jpg"))
    if src is None:
        print("frog_with_clock: source missing")
        return

    im = Image.open(src).convert("RGBA")
    w, h = im.size
    px = im.load()

    def is_bg(r, g, b, a=255):
        if a < 8:
            return True
        chroma = max(r, g, b) - min(r, g, b)
        luma = (r + g + b) / 3.0
        if min(r, g, b) >= 245 and chroma <= 12:
            return True
        if min(r, g, b) >= 235 and chroma <= 18 and luma >= 240:
            return True
        return False

    flood_punch_from_border(px, w, h, is_bg)
    for _ in range(3):
        to_clear = []
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if a < 8:
                    continue
                chroma = max(r, g, b) - min(r, g, b)
                luma = (r + g + b) / 3.0
                if chroma > 20 or luma < 230:
                    continue
                if any(
                    nx < 0 or ny < 0 or nx >= w or ny >= h or px[nx, ny][3] < 20
                    for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
                ):
                    to_clear.append((x, y))
        for x, y in to_clear:
            px[x, y] = (0, 0, 0, 0)

    im = _crop_alpha_bounds(im)
    _save_art_png(im, "frog_with_clock.png")
    print(f"frog_with_clock: {os.path.basename(src)} → frog_with_clock.png ({im.size[0]}x{im.size[1]})")


if __name__ == "__main__":
    process_game_card()
    process_star("star.jfif", "star_active.png")
    process_star("star-deactivated.jfif", "star_inactive.png")
    process_jump_buttons_pair()
    process_lily_pad()
    process_jump_timer()
    process_jump_game_bg()
    process_frog_with_clock()
