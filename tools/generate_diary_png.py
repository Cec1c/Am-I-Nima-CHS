"""Compose the approved day/night diary from the official blank and optional art layer.

python tools/generate_diary_png.py --base ja_BlankDiary.png --scrawl scrawl_overlay_zh.png --mode day
Requires Pillow, NumPy and Windows Chinese fonts. Inputs are not redistributed.
"""
import argparse
import hashlib
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
# Measured alpha bounds of the original DiaryPages asset, matching the approved composite.
NOTEBOOK_BOX = (460, 157, 1494, 900)
RULES = [221, 247, 273, 299, 325, 351, 377, 403, 430, 455, 482, 508,
         534, 560, 586, 612, 638, 665, 690, 717, 742, 768, 794, 820]


def paper_canvas(blank, mode):
    bounds = blank.getchannel("A").point(lambda value: 255 if value > 20 else 0).getbbox()
    if bounds is None:
        raise ValueError("Blank diary has no visible notebook")
    notebook = blank.crop(bounds)
    x0, y0, x1, y1 = NOTEBOOK_BOX
    scaled = notebook.resize((x1 - x0, y1 - y0), Image.Resampling.LANCZOS)
    arr = np.array(scaled).astype(np.float32)
    rgb, alpha = arr[:, :, :3], arr[:, :, 3:4]
    norm = np.clip(rgb / 212.0, 0.0, 1.2)
    warm = np.clip((rgb[:, :, 0] - rgb[:, :, 2] - 25.0) / 60.0, 0.0, 1.0)[:, :, None]
    if mode == "day":
        tinted = np.clip(norm * np.array([245.0, 253.0, 92.0], dtype=np.float32), 0, 255)
        warm_boost = np.clip(rgb * np.array([1.05, 0.92, 0.55], dtype=np.float32), 0, 255)
        out_rgb = tinted * (1.0 - 0.65 * warm) + warm_boost * (0.65 * warm)
        height, width = out_rgb.shape[:2]
        edge = np.minimum(
            np.minimum(np.arange(height)[:, None], (height - 1 - np.arange(height))[:, None]),
            np.minimum(np.arange(width)[None, :], (width - 1 - np.arange(width))[None, :]),
        )
        border = np.clip((18.0 - edge) / 18.0, 0.0, 1.0)[:, :, None] * 0.55
        out_rgb = out_rgb * (1.0 - border) + np.array([45.0, 225.0, 130.0], dtype=np.float32) * border
    else:
        tinted = np.clip(norm * np.array([76.0, 114.0, 110.0], dtype=np.float32), 0, 255)
        warm_boost = np.clip(rgb * np.array([0.45, 0.45, 0.40], dtype=np.float32), 0, 255)
        out_rgb = tinted * (1.0 - 0.5 * warm) + warm_boost * (0.5 * warm)
    pixels = np.concatenate([np.clip(out_rgb, 0, 255), alpha], axis=2).astype(np.uint8)
    canvas = Image.new("RGBA", (2048, 1152))
    canvas.paste(Image.fromarray(pixels), (x0, y0))
    rules = [int(round(y0 + (y - bounds[1]) * (y1 - y0) / notebook.height)) for y in RULES]
    return canvas, rules


def wrap(text, font, width):
    """CJK wrapping with punctuation kept off the beginning of the next line."""
    lines, line = [], ""
    for char in text:
        candidate = line + char
        if font.getlength(candidate) <= width or not line:
            line = candidate
        elif char in "，。！？、……：；”）》】.,!?)" and len(line) > 1:
            if font.getlength(candidate) <= width + 18:
                line = candidate
            else:
                lines.append(line[:-1])
                line = line[-1] + char
        else:
            lines.append(line)
            line = char
    if line:
        lines.append(line)
    return lines


def body(draw, text, x, font, width, rules, ink):
    lines = wrap(text, font, width)
    if len(lines) > len(rules):
        raise ValueError(f"Diary paragraph overflows: {len(lines)} lines")
    for row, line in enumerate(lines):
        draw.text((x, rules[row] - 24), line, font=font, fill=ink)
    return len(lines)


def scrawl(image, text, xy, size, font_path, angle):
    font = ImageFont.truetype(str(font_path), size)
    box = font.getbbox(text, stroke_width=1)
    mask = Image.new("L", (box[2] - box[0] + 20, box[3] - box[1] + 20))
    draw = ImageDraw.Draw(mask)
    draw.text((10 - box[0], 10 - box[1]), text, font=font, fill=180, stroke_width=1, stroke_fill=180)
    # Thin pen gaps through broad brush strokes, with a fixed pattern (no randomness).
    grain = Image.new("L", mask.size, 255)
    gaps = ImageDraw.Draw(grain)
    for row in range(6, mask.height, 11):
        gaps.line((0, row, mask.width, row - 8), fill=65, width=1)
    mask = ImageChops.multiply(mask, grain)
    mask = mask.rotate(angle, resample=Image.Resampling.BICUBIC, expand=True)
    ink = Image.new("RGBA", mask.size, (13, 10, 14, 0))
    ink.putalpha(mask)
    x, y = xy
    if x < 475 or y < 175 or x + ink.width > 1478 or y + ink.height > 865:
        raise ValueError("Graffiti exceeds diary page bounds")
    image.alpha_composite(ink, xy)


def overlay_scrawl(image, path, mode):
    art = Image.open(path).convert("RGBA")
    if art.getchannel("A").getextrema()[0] == 255:
        raise ValueError("Scrawl overlay must have a transparent background")
    width = 890
    height = int(round(art.height * width / art.width))
    if height > 665:
        height = 665
        width = int(round(art.width * height / art.height))
    pixels = np.array(art.resize((width, height), Image.Resampling.LANCZOS))
    pixels[:, :, 3] = (pixels[:, :, 3].astype(np.float32) * (0.93 if mode == "day" else 0.90)).astype(np.uint8)
    x0, y0, x1, _ = NOTEBOOK_BOX
    layer = Image.new("RGBA", image.size)
    layer.paste(Image.fromarray(pixels), ((x0 + x1) // 2 - width // 2 - 10, y0 + 24))
    image.alpha_composite(layer)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", type=Path, required=True)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--mode", choices=("day", "night"), default="day")
    parser.add_argument("--scrawl", type=Path, help="Transparent, proofread art overlay; omit for a font-based draft")
    parser.add_argument("--font", type=Path, default=Path("C:/Windows/Fonts/STKAITI.TTF"))
    parser.add_argument("--graffiti-font", type=Path, default=Path("C:/Windows/Fonts/FZSTK.TTF"))
    args = parser.parse_args()
    blank = Image.open(args.base).convert("RGBA")
    if blank.size != (2048, 1152):
        raise ValueError("Expected the official 2048x1152 blank diary texture")
    image, rules = paper_canvas(blank, args.mode)
    translations = dict(
        line.split("=", 1) for line in (ROOT / "zh/Text/03_UI_and_Regex.txt").read_text(encoding="utf-8").splitlines()
        if "=" in line and not line.startswith("#")
    )
    left = next(value for key, value in translations.items() if key.startswith("わたしって悪い子"))
    # The approved art's manuscript explicitly identifies whose wallet was taken.
    left = left.replace("我从钱包里拿了钱", "我从她钱包里拿了钱")
    right = next(value for key, value in translations.items() if key.startswith("今日もまた"))
    font = ImageFont.truetype(str(args.font), 23)
    small = ImageFont.truetype(str(args.font), 19)
    tiny = ImageFont.truetype(str(args.font), 17)
    text_layer = Image.new("RGBA", image.size)
    draw = ImageDraw.Draw(text_layer)
    ink = (22, 24, 20, 232) if args.mode == "day" else (14, 20, 18, 225)
    bubble = (242, 250, 96, 210) if args.mode == "day" else (74, 110, 106, 210)
    left_rows = body(draw, left, 478, font, 468, rules, ink)
    right_rows = body(draw, right, 1004, font, 466, rules, ink)
    # Restore the small annotations that are absent on the official blank template.
    draw.ellipse((558, 522, 688, 566), fill=bubble, outline=ink, width=2)
    draw.line([(632, 565), (642, 586), (651, 564)], fill=ink, width=2)
    draw.text((575, 534), "新鞋真酷！", font=small, fill=ink)
    draw.ellipse((784, 522, 856, 564), fill=bubble, outline=ink, width=2)
    draw.line([(814, 563), (824, 583), (828, 562)], fill=ink, width=2)
    draw.text((801, 534), "谢啦", font=small, fill=ink)
    draw.text((474, rules[21] - 20), "（顺便，珀尔我真的对不起你……）", font=small, fill=ink)
    draw.text((1354, 672), "我的泪珠", font=tiny, fill=ink)
    image.alpha_composite(text_layer)
    if args.scrawl:
        overlay_scrawl(image, args.scrawl, args.mode)
    else:
        scrawl(image, "别相信", (520, 395), 112, args.graffiti_font, -7)
        scrawl(image, "那个女人", (1005, 500), 108, args.graffiti_font, 6)
        scrawl(image, "杀了她", (897, 652), 142, args.graffiti_font, -5)
    output = args.output or ROOT / "zh/Texture" / ("DiaryPages_Night.png" if args.mode == "night" else "DiaryPages.png")
    output.parent.mkdir(parents=True, exist_ok=True)
    image.save(output)
    print(f"Diary generated: {output}; {args.mode}; {image.width}x{image.height}; body lines {left_rows}/{right_rows}")
    print("SHA256:", hashlib.sha256(output.read_bytes()).hexdigest())


if __name__ == "__main__":
    main()
