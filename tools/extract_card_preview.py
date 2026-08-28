"""Extract Jump the Frog card preview art from reference card screenshot."""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "docs" / "card_jump_frog_ref.png"
OUT_PREVIEW = ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_frog_card_preview.png"
OUT_CARD = ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_frog_card_frame.png"

# Fallback: user-attached card image in cursor assets
CURSOR_CARD = (
    Path(__file__).resolve().parents[0].parent
    / "C:/Users/Natalia-2024/.cursor/projects/b-Source-Repos-Natalia-Gordon-Games-tap-the-frog/assets"
    / "c__Users_Natalia-2024_AppData_Roaming_Cursor_User_workspaceStorage_f4a49e9a3749b915426aa7abae630637_images_image-dbf04290-8a66-409e-8ae2-d67c4f36595b.png"
)


def find_src() -> Path:
    if SRC.exists():
        return SRC
    alt = Path(
        r"C:\Users\Natalia-2024\.cursor\projects\b-Source-Repos-Natalia-Gordon-Games-tap-the-frog\assets"
        r"\c__Users_Natalia-2024_AppData_Roaming_Cursor_User_workspaceStorage_f4a49e9a3749b915426aa7abae630637_images_image-dbf04290-8a66-409e-8ae2-d67c4f36595b.png"
    )
    if alt.exists():
        return alt
    raise FileNotFoundError("Card reference image not found")


def is_lime(r, g, b):
    return g > 130 and g > r * 1.2 and g > b * 1.1 and r > 80


def main():
    src = find_src()
    img = Image.open(src).convert("RGBA")
    w, h = img.size
    px = img.load()

    # Find inner illustration bounds (non-lime pixels cluster).
    min_x, min_y, max_x, max_y = w, h, 0, 0
    for y in range(int(h * 0.08), int(h * 0.78)):
        for x in range(int(w * 0.08), int(w * 0.92)):
            r, g, b, a = px[x, y]
            if is_lime(r, g, b):
                continue
            min_x = min(min_x, x)
            min_y = min(min_y, y)
            max_x = max(max_x, x)
            max_y = max(max_y, y)

    preview = img.crop((min_x, min_y, max_x + 1, max_y + 1))
    # Drop the star tray — keep pond/sky illustration only.
    ph = preview.size[1]
    preview = preview.crop((0, 0, preview.size[0], int(ph * 0.82)))
    OUT_PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    preview.save(OUT_PREVIEW, optimize=True)

    # Keep full card for optional frame reference.
    img.save(OUT_CARD, optimize=True)
    print(f"Preview {preview.size} -> {OUT_PREVIEW}")
    print(f"Full card -> {OUT_CARD}")


if __name__ == "__main__":
    main()
