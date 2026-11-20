# Make a colour variant of a Kenney "Animated Characters" 256x256 skin by tinting the
# shirt area (UV block x 0-155, y 120-256 from the top). Only low-saturation (white/grey
# cloth) pixels are tinted, so skin showing through the neckline stays untouched.
# Usage: Blender -b --factory-startup --python tools/recolor_skin.py -- <in.png> <out.png> <r> <g> <b>
import bpy, sys, colorsys

a = sys.argv[sys.argv.index("--") + 1:]
src, dst, tint = a[0], a[1], tuple(float(v) for v in a[2:5])
img = bpy.data.images.load(src)
w, h = img.size
px = list(img.pixels)
x0, x1 = 0, int(155 * w / 256)
ytop0, ytop1 = int(120 * h / 256), h
n = 0
for yt in range(ytop0, ytop1):
    y = h - 1 - yt  # Blender pixel rows start at the bottom
    for x in range(x0, x1):
        i = (y * w + x) * 4
        r, g, b = px[i], px[i + 1], px[i + 2]
        _, s, v = colorsys.rgb_to_hsv(r, g, b)
        if s < 0.18 and v > 0.35:
            px[i], px[i + 1], px[i + 2] = r * tint[0], g * tint[1], b * tint[2]
            n += 1
img.pixels[:] = px
img.filepath_raw = dst
img.file_format = "PNG"
img.save()
print("HLRECOLOR", dst, "tinted", n, "pixels")
