# Draws the few topic/need pictograms that no downloaded CC0 pack provides
# (sun, tree, tram, football, paw, cup, armchair). White glyphs on transparent,
# 128x128, same look as Kenney game-icons "White". Made for this project, CC0.
# Usage: python3 -E -P tools/make_supplement_icons.py <outdir>
import sys, os, math
from PIL import Image, ImageDraw

out = sys.argv[1]
os.makedirs(out, exist_ok=True)
S = 4  # supersampling
N = 128 * S
W = (255, 255, 255, 255)
CLEAR = (0, 0, 0, 0)


def canvas():
    im = Image.new("RGBA", (N, N), CLEAR)
    return im, ImageDraw.Draw(im)


def save(im, name):
    im.resize((128, 128), Image.LANCZOS).save(os.path.join(out, name + ".png"))


def s(v):
    return int(v * S)


# sun: disc + 8 rays
im, d = canvas()
c = N / 2
d.ellipse([c - s(26), c - s(26), c + s(26), c + s(26)], fill=W)
for k in range(8):
    a = k * math.pi / 4
    r0, r1 = s(36), s(56)
    d.line([c + r0 * math.cos(a), c + r0 * math.sin(a), c + r1 * math.cos(a), c + r1 * math.sin(a)], fill=W, width=s(10))
save(im, "icon_sun")

# tree: round crown from three discs + trunk
im, d = canvas()
d.rectangle([s(56), s(70), s(72), s(116)], fill=W)
for (x, y, r) in ((64, 44, 30), (40, 62, 22), (88, 62, 22), (64, 70, 22)):
    d.ellipse([s(x - r), s(y - r), s(x + r), s(y + r)], fill=W)
save(im, "icon_tree")

# tram: body with windows, pantograph, wheels
im, d = canvas()
d.line([s(48), s(12), s(80), s(12)], fill=W, width=s(6))
d.line([s(64), s(12), s(56), s(28)], fill=W, width=s(5))
d.line([s(56), s(28), s(64), s(30)], fill=W, width=s(5))
d.rounded_rectangle([s(22), s(30), s(106), s(100)], radius=s(14), fill=W)
for x0 in (32, 70):
    d.rounded_rectangle([s(x0), s(42), s(x0 + 26), s(66)], radius=s(4), fill=CLEAR)
d.rectangle([s(32), s(80), s(96), s(84)], fill=CLEAR)
for x in (42, 86):
    d.ellipse([s(x - 9), s(100), s(x + 9), s(118)], fill=W)
save(im, "icon_tram")

# football: disc with a pentagon and five seams
im, d = canvas()
d.ellipse([s(14), s(14), s(114), s(114)], fill=W)
pent = [(c + s(16) * math.cos(-math.pi / 2 + k * 2 * math.pi / 5), c + s(16) * math.sin(-math.pi / 2 + k * 2 * math.pi / 5)) for k in range(5)]
d.polygon(pent, fill=CLEAR)
for (x, y) in pent:
    dx, dy = x - c, y - c
    d.line([x, y, c + dx * 2.9, c + dy * 2.9], fill=CLEAR, width=s(5))
save(im, "icon_football")

# paw: pad + four toes
im, d = canvas()
d.ellipse([s(36), s(60), s(92), s(110)], fill=W)
for (x, y) in ((28, 52), (50, 30), (78, 30), (100, 52)):
    d.ellipse([s(x - 12), s(y - 15), s(x + 12), s(y + 15)], fill=W)
save(im, "icon_paw")

# cup: mug with handle and steam
im, d = canvas()
d.rounded_rectangle([s(24), s(52), s(88), s(112)], radius=s(10), fill=W)
d.ellipse([s(76), s(62), s(108), s(98)], outline=W, width=s(9))
for x in (40, 56, 72):
    d.arc([s(x - 6), s(14), s(x + 6), s(30)], 90, 270, fill=W, width=s(4))
    d.arc([s(x - 6), s(30), s(x + 6), s(46)], 270, 90, fill=W, width=s(4))
save(im, "icon_cup")

# armchair: back, arms, seat, legs
im, d = canvas()
d.rounded_rectangle([s(30), s(22), s(98), s(76)], radius=s(12), fill=W)
d.rounded_rectangle([s(14), s(54), s(36), s(100)], radius=s(8), fill=W)
d.rounded_rectangle([s(92), s(54), s(114), s(100)], radius=s(8), fill=W)
d.rectangle([s(34), s(72), s(94), s(96)], fill=W)
d.rectangle([s(36), s(76), s(92), s(78)], fill=CLEAR)
for x in (22, 98):
    d.rectangle([s(x), s(100), s(x + 8), s(114)], fill=W)
save(im, "icon_armchair")
print("HLICONS wrote 7 icons to", out)
