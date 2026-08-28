"""Upscale user's cropped desert+lake art for Jump the Frog card (no frog baked in)."""
from pathlib import Path

from PIL import Image, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "docs" / "jump_frog_landscape_crop.png"
OUT = ROOT / "Assets" / "_Project" / "Resources" / "Art" / "jump_frog_landscape.png"

CURSOR_SRC = Path(
    r"C:\Users\Natalia-2024\.cursor\projects\b-Source-Repos-Natalia-Gordon-Games-tap-the-frog\assets"
    r"\c__Users_Natalia-2024_AppData_Roaming_Cursor_User_workspaceStorage_f4a49e9a3749b915426aa7abae630637_images_image-9486041a-6063-4088-b9ae-71621ec41ad9.png"
)


def find_src() -> Path:
    if SRC.exists():
        return SRC
    if CURSOR_SRC.exists():
        return CURSOR_SRC
    raise FileNotFoundError("Landscape crop not found")


def main():
    src = find_src()
    img = Image.open(src).convert("RGB")
    w, h = img.size

    # High-res for crisp card preview (4x min, at least 900px tall).
    scale = max(4.0, 900 / h)
    tw = max(1, int(w * scale))
    th = max(1, int(h * scale))
    up = img.resize((tw, th), Image.Resampling.LANCZOS)
    up = up.filter(ImageFilter.UnsharpMask(radius=1.4, percent=145, threshold=2))
    up = ImageEnhance.Contrast(up).enhance(1.04)
    up = ImageEnhance.Color(up).enhance(1.06)

    OUT.parent.mkdir(parents=True, exist_ok=True)
    up.save(OUT, optimize=True)
    print(f"Saved {OUT} ({tw}x{th}) from {w}x{h}")


if __name__ == "__main__":
    main()
