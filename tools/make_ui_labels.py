#!/usr/bin/env python3
"""The two HUD buttons whose Arabic came out unreadable.

The first pair was drawn by writing the letters in logical order with no shaping and no
right-to-left reordering, so «نهار / ليل» reached his screen as «فليشك» and «كشاف» as
«راوح ليفا». He could not tell what the buttons did.

These are drawn with libraqm, which shapes the letters and orders them right to left the way
they are read. Same size and same frame as the other buttons in Resources/TrainUI.
"""
from PIL import Image, ImageDraw, ImageFont

SIZE = 384
FILL = (12, 16, 22, 140)
EDGE = (255, 255, 255, 215)
TEXT = (255, 255, 255, 255)
FONT = "/usr/share/fonts/truetype/noto/NotoKufiArabic-Bold.ttf"


def frame():
    im = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((5, 5, SIZE - 5, SIZE - 5), radius=56, fill=FILL, outline=EDGE, width=7)
    return im, d


def draw(im, d, lines, size):
    f = ImageFont.truetype(FONT, size)
    step = int(size * 1.25)
    top = SIZE // 2 - step * (len(lines) - 1) // 2
    for i, line in enumerate(lines):
        d.text((SIZE // 2, top + i * step), line, font=f, fill=TEXT, anchor="mm",
               direction="rtl", language="ar")
    return im


out = "Assets/Resources/TrainUI"
im, d = frame()
draw(im, d, ["نهار", "ليل"], 104).save(out + "/ui_night.png")
im, d = frame()
draw(im, d, ["كشاف"], 116).save(out + "/ui_headlight.png")
print("wrote ui_night.png (نهار / ليل) and ui_headlight.png (كشاف)")
