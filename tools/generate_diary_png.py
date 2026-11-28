"""Typeset the supplied official blank diary; no source game asset is redistributed.

python tools/generate_diary_png.py --base /path/to/ja_BlankDiary.png
Requires Pillow and the specified Windows Chinese fonts. Output is deterministic.
"""
import argparse
import hashlib
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]


def wrap(text, font, width):
    """CJK wrapping with punctuation kept off the beginning of the next line."""
    lines, line = [], ""
    for char in text:
        line += char
        if font.getlength(line) > width:
            split = len(line) - 1
            while split > 0 and line[split] in "，。！？；：、）”……":
                split -= 1
            lines.append(line[:split])
            line = line[split:]
    if line:
        lines.append(line)
    return lines


def body(draw, text, x, font, max_lines):
    lines = wrap(text, font, 450)
    if len(lines) > max_lines:
        raise ValueError(f"Diary paragraph overflows: {len(lines)} > {max_lines} lines")
    for row, line in enumerate(lines):
        # Text baselines sit just above the pale blue rules (223 + 26 * row).
        draw.text((x, 220 + row * 26), line, font=font, fill=(32, 31, 36, 255), anchor="ls")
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


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", type=Path, required=True)
    parser.add_argument("--output", type=Path, default=ROOT / "zh/Texture/DiaryPages.png")
    parser.add_argument("--font", type=Path, default=Path("C:/Windows/Fonts/STKAITI.TTF"))
    parser.add_argument("--graffiti-font", type=Path, default=Path("C:/Windows/Fonts/FZSTK.TTF"))
    args = parser.parse_args()
    image = Image.open(args.base).convert("RGBA")
    if image.size != (2048, 1152):
        raise ValueError("Expected the official 2048x1152 blank diary texture")
    translations = dict(
        line.split("=", 1) for line in (ROOT / "zh/Text/03_UI_and_Regex.txt").read_text(encoding="utf-8").splitlines()
        if "=" in line and not line.startswith("#")
    )
    left = next(value for key, value in translations.items() if key.startswith("わたしって悪い子"))
    right = next(value for key, value in translations.items() if key.startswith("今日もまた"))
    font = ImageFont.truetype(str(args.font), 24)
    small = ImageFont.truetype(str(args.font), 21)
    draw = ImageDraw.Draw(image)
    left_rows = body(draw, left, 493, font, 12)
    right_rows = body(draw, right, 1001, font, 17)
    # Restore the small annotations that are absent on the official blank template.
    draw.rounded_rectangle((563, 520, 780, 561), radius=17, outline=(40, 38, 42, 255), width=2)
    draw.line([(735, 560), (719, 582), (724, 561)], fill=(40, 38, 42, 255), width=2)
    draw.text((576, 528), "好酷的布洛克斯鞋！", font=small, fill=(32, 31, 36, 255))
    draw.ellipse((811, 520, 875, 561), outline=(40, 38, 42, 255), width=2)
    draw.line([(840, 560), (846, 580)], fill=(40, 38, 42, 255), width=2)
    draw.text((821, 528), "谢啦", font=small, fill=(32, 31, 36, 255))
    draw.text((490, 748), "（顺便，珀尔我真的对不起你……）", font=small, fill=(32, 31, 36, 255))
    draw.text((1353, 676), "我的泪珠", font=small, fill=(32, 31, 36, 255))
    scrawl(image, "别相信", (520, 395), 112, args.graffiti_font, -7)
    scrawl(image, "那个女人", (1005, 500), 108, args.graffiti_font, 6)
    scrawl(image, "杀了她", (897, 652), 142, args.graffiti_font, -5)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    image.save(args.output, optimize=True)
    print(f"Diary generated: {args.output}; {image.width}x{image.height}; body lines {left_rows}/{right_rows}")
    print("SHA256:", hashlib.sha256(args.output.read_bytes()).hexdigest())


if __name__ == "__main__":
    main()
