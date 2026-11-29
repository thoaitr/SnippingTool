# -*- coding: utf-8 -*-
"""
Draws the app icon and the installer pictures. Needs Python with Pillow.

    python make_icon.py [preview.png]

It rewrites SnippingTool.ico, ..\\installer\\wizard-small.png and
..\\installer\\wizard.png. Give a file name to also save a preview sheet.

The design: a dimmed blue screen with a brighter selection, four corner
brackets and an open crosshair. The yellow bracket is the corner being dragged.
Every size is drawn separately on whole pixels, so small sizes stay sharp.
"""
import io
import math
import os
import struct
import sys

from PIL import Image, ImageChops, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
SIZES = (16, 20, 24, 28, 32, 40, 48, 64, 96, 128, 256)

# ---------------------------------------------------------------- palette
WHITE = (255, 255, 255)
ACTIVE = (255, 214, 10)                      # the corner being dragged
DIM = ((4, 92, 220), (2, 72, 188))           # dimmed screen, top -> bottom
LIT = ((40, 146, 255), (10, 124, 255))       # lit selection, ends on the accent
FLAT = ((4, 100, 230), (4, 100, 230))        # 16 and 20 px: one blue, for the best contrast
RIM = (96, 174, 255)                         # thin light edge, so the tile shows on dark taskbars

# ---------------------------------------------------------------- geometry
# Each size is its own drawing. Positions, strokes and lengths are whole output
# pixels, so straight edges never blur; only corner radii may be fractional.
#   m  tile margin            c  tile corner extent (continuous corner)
#   f  selection frame inset  w  bracket stroke       L  bracket arm length
#   R  bracket outer radius   e  bracket end radius
#   Y  arm length of the yellow bracket
#   t  crosshair thickness    k  crosshair end radius
#   a  crosshair arm start, b crosshair arm end, measured from the centre
#      (a=0: just a t x t dot, because a tiny plus looks like an "Add" button)
#   rim  width of the light edge, rs its strength (0 to 1)
SPEC = {
    16:  dict(m=0, c=4.5, f=2,  w=2,  L=4,  Y=5,  R=0,   e=0, t=2,  a=0,  b=1,  k=0, rim=0, rs=0),
    20:  dict(m=0, c=5.5, f=3,  w=2,  L=5,  Y=6,  R=0,   e=0, t=2,  a=0,  b=1,  k=0, rim=0, rs=0),
    24:  dict(m=0, c=6.5, f=3,  w=3,  L=6,  Y=7,  R=1,   e=0, t=2,  a=2,  b=5,  k=0, rim=1, rs=.35),
    28:  dict(m=0, c=7.5, f=4,  w=3,  L=7,  Y=8,  R=2,   e=0, t=2,  a=2,  b=6,  k=0, rim=1, rs=.35),
    32:  dict(m=0, c=8.5, f=4,  w=3,  L=8,  Y=10, R=3,   e=0, t=2,  a=2,  b=7,  k=0, rim=1, rs=.35),
    40:  dict(m=1, c=10,  f=6,  w=4,  L=10, Y=12, R=4,   e=1, t=2,  a=2,  b=8,  k=0, rim=1, rs=.35),
    48:  dict(m=1, c=12,  f=7,  w=4,  L=12, Y=14, R=5,   e=1, t=2,  a=3,  b=11, k=0, rim=1, rs=.35),
    64:  dict(m=1, c=17,  f=10, w=6,  L=15, Y=19, R=7,   e=2, t=4,  a=4,  b=15, k=1, rim=1, rs=.4),
    96:  dict(m=2, c=25,  f=15, w=8,  L=23, Y=28, R=11,  e=3, t=4,  a=6,  b=22, k=1, rim=1, rs=.45),
    128: dict(m=3, c=33,  f=20, w=11, L=30, Y=37, R=14,  e=4, t=6,  a=8,  b=29, k=2, rim=2, rs=.4),
    256: dict(m=6, c=66,  f=40, w=22, L=60, Y=74, R=28,  e=7, t=12, a=16, b=57, k=4, rim=3, rs=.4),
}


# ---------------------------------------------------------------- helpers
def _spec_for(size):
    """Hand-tuned numbers, or the next larger size scaled for any other size."""
    if size in SPEC:
        return SPEC[size]
    ref = min(SPEC, key=lambda s: (s < size, abs(s - size)))
    k = size / ref
    return {key: v * k for key, v in SPEC[ref].items()}


ACCENT_GAMMA = 1.5


def _decode(v):
    return (v / 255.0) ** ACCENT_GAMMA


def _encode(v):
    return min(255, max(0, int(255.0 * v ** (1 / ACCENT_GAMMA) + 0.5)))


def _mix(size, layers, accent_mask, accent):
    """Blend layers whose masks do not overlap.

    layers: [(coverage mask at output size, (top colour, bottom colour)), ...].
    Blues and white are averaged in sRGB, which keeps the in-between pixels a
    clean tint of blue (linear light turns them lavender). Yellow and blue are
    complementary, so their mix is always greyish: plain sRGB makes it olive and
    linear light makes it pink. A 1.5 gamma sits between the two.
    """
    cover = [m.tobytes() for m, _ in layers]
    acc = accent_mask.tobytes()
    acc_dec = [_decode(c) for c in accent]
    out = bytearray()
    for y in range(size):
        k = (y + 0.5) / size
        row = [[a + (b - a) * k for a, b in zip(top, bottom)] for _, (top, bottom) in layers]
        for x in range(size):
            i = y * size + x
            w = [c[i] for c in cover]
            total = sum(w)
            t = acc[i] / (acc[i] + total)
            if t >= 1:
                out += bytes(accent)
                continue
            base = [sum(wi * col[ch] for wi, col in zip(w, row)) / total for ch in range(3)]
            if t > 0:
                out += bytes(_encode(_decode(c) * (1 - t) + d * t)
                             for c, d in zip(base, acc_dec))
            else:
                out += bytes(int(c + 0.5) for c in base)
    return Image.frombytes("RGB", (size, size), bytes(out))


class _Canvas:
    """Factory for supersampled coverage masks; coordinates are output pixels."""

    def __init__(self, size, ss):
        self.size, self.ss, self.W = size, ss, size * ss

    def s(self, v):
        return int(round(v * self.ss))

    def blank(self):
        return Image.new("L", (self.W, self.W), 0)

    def rr(self, mask, x0, y0, x1, y1, r, n=2.0):
        """Rounded rectangle covering exactly [x0,x1) x [y0,y1).

        r is the corner extent and n its exponent: n=2 is a circular arc, n>2 a
        superellipse that meets the straight side with no jump in curvature.
        Filled row by row, testing sample centres, so it is symmetric and never
        spills past its edges. (ImageDraw.polygon paints one extra sample on
        the left and top, which shows up as a faint halo after downsampling.)
        """
        x0, y0, x1, y1 = self.s(x0), self.s(y0), self.s(x1), self.s(y1)
        if x1 <= x0 or y1 <= y0:
            return
        r = min(r * self.ss, (x1 - x0) / 2, (y1 - y0) / 2)
        d = ImageDraw.Draw(mask)
        rows = int(math.ceil(r - 0.5)) if r > 0 else 0
        if y1 - rows > y0 + rows:
            d.rectangle([x0, y0 + rows, x1 - 1, y1 - rows - 1], fill=255)
        for i in range(rows):
            v = (r - (i + 0.5)) / r
            inset = r - r * (1 - v ** n) ** (1 / n)
            skip = int(math.ceil(inset - 0.5))
            if x1 - skip > x0 + skip:
                for y in (y0 + i, y1 - 1 - i):
                    d.rectangle([x0 + skip, y, x1 - skip - 1, y], fill=255)


def _brackets(cv, f, w, L, R, e):
    lo, hi = f, cv.size - f
    ring = cv.blank()
    cv.rr(ring, lo, lo, hi, hi, R)
    hole = cv.blank()
    cv.rr(hole, lo + w, lo + w, hi - w, hi - w, max(R - w, 0))
    ring = ImageChops.subtract(ring, hole)
    keep = cv.blank()
    spans = ((lo, lo + L - e), (hi - L + e, hi))
    for x0, x1 in spans:
        for y0, y1 in spans:
            cv.rr(keep, x0, y0, x1, y1, 0)
    out = ImageChops.multiply(ring, keep)
    if e > 0:
        for p, q in ((lo + L - 2 * e, lo + L), (hi - L, hi - L + 2 * e)):
            for s0, s1 in ((lo, lo + w), (hi - w, hi)):
                cv.rr(out, p, s0, q, s1, e)
                cv.rr(out, s0, p, s1, q, e)
    return out


def _cross(cv, t, a, b, k):
    """Crosshair with arms a..b from the centre; a=0 gives a 2b x 2b dot."""
    mid, h = cv.size / 2, t / 2
    out = cv.blank()
    for sgn in (-1, 1):
        p, q = sorted((mid + sgn * a, mid + sgn * b))
        if a == 0:
            p, q = mid - b, mid + b
            cv.rr(out, p, p, q, q, 0)
            break
        cv.rr(out, p, mid - h, q, mid + h, k)
        cv.rr(out, mid - h, p, mid + h, q, k)
    return out


def render(size, spec=None):
    g = dict(spec or _spec_for(size))
    ss = 16 if size <= 256 else 8            # supersampling factor
    cv = _Canvas(size, ss)
    f = g["f"]

    half = cv.W // 2
    corner = cv.blank()
    corner.paste(255, (half, half, cv.W, cv.W))
    active = ImageChops.multiply(_brackets(cv, f, g["w"], g["Y"], g["R"], g["e"]), corner)
    white = ImageChops.subtract(_brackets(cv, f, g["w"], g["L"], g["R"], g["e"]), corner)
    white = ImageChops.subtract(white, active)
    white = ImageChops.lighter(
        white, _cross(cv, g["t"], g["a"], g["b"], g["k"]))
    ink = ImageChops.lighter(white, active)

    window = cv.blank()
    cv.rr(window, f, f, size - f, size - f, g["R"])
    lit = ImageChops.subtract(window, ink)
    dim = ImageChops.invert(ImageChops.lighter(window, ink))

    dim_colour, lit_colour = (FLAT, FLAT) if size <= 20 else (DIM, LIT)

    # The colour layer is opaque and runs past the tile edge, and the tile's
    # own coverage becomes the alpha. That gives the same result as premultiply
    # / resize / unpremultiply, without its rounding error: edge pixels keep
    # the pure tile colour, so there is no dark fringe.
    out = _mix(size, [(dim.reduce(ss), dim_colour), (lit.reduce(ss), lit_colour),
                      (white.reduce(ss), (WHITE, WHITE))],
               active.reduce(ss), ACTIVE)
    tile = cv.blank()
    cv.rr(tile, g["m"], g["m"], size - g["m"], size - g["m"], g["c"], n=2.6)
    alpha = tile.reduce(ss)

    if g["rim"] > 0:
        # The light edge is strongest at the top and fades towards the bottom.
        inner = cv.blank()
        edge = g["m"] + g["rim"]
        cv.rr(inner, edge, edge, size - edge, size - edge, max(g["c"] - g["rim"], 0), n=2.6)
        cover = ImageChops.subtract(cv.blank().point(lambda _: 255), inner).reduce(ss)
        fade = Image.new("L", (1, size))
        fade.putdata([int(255 * g["rs"] * (1 - 0.35 * y / (size - 1)) + 0.5) for y in range(size)])
        cover = ImageChops.multiply(cover, fade.resize((size, size)))
        out = Image.composite(Image.new("RGB", out.size, RIM), out, cover)

    out.putalpha(alpha)
    clear = Image.new("RGBA", out.size, (0, 0, 0, 0))
    return Image.composite(out, clear, alpha.point(lambda a: 255 if a else 0))


# ---------------------------------------------------------------- ICO
def _dib(im):
    """32-bit BITMAPINFOHEADER image + 1-bit AND mask, bottom-up."""
    w, h = im.size
    r, gr, b, a = im.split()
    bgra = Image.merge("RGBA", (b, gr, r, a)).transpose(Image.FLIP_TOP_BOTTOM).tobytes()
    stride = ((w + 31) // 32) * 4
    inv = a.point(lambda v: 0 if v else 255).convert("1", dither=Image.NONE)
    raw = inv.transpose(Image.FLIP_TOP_BOTTOM).tobytes()
    src = (w + 7) // 8
    andmask = b"".join(raw[y * src:(y + 1) * src].ljust(stride, b"\0") for y in range(h))
    head = struct.pack("<IiiHHIIiiII", 40, w, h * 2, 1, 32, 0,
                       len(bgra) + len(andmask), 0, 0, 0, 0)
    return head + bgra + andmask


def write_ico(path, images):
    """DIB entries below 256 px (widest compatibility), PNG for 256 px."""
    blobs = []
    for im in images:
        if im.width >= 256:
            buf = io.BytesIO()
            im.save(buf, "PNG", optimize=True)
            blobs.append(buf.getvalue())
        else:
            blobs.append(_dib(im))
    offset = 6 + 16 * len(images)
    directory = b""
    for im, blob in zip(images, blobs):
        directory += struct.pack("<BBBBHHII", im.width % 256, im.height % 256,
                                 0, 0, 1, 32, len(blob), offset)
        offset += len(blob)
    with open(path, "wb") as fh:
        fh.write(struct.pack("<HHH", 0, 1, len(images)) + directory + b"".join(blobs))


def read_ico(path):
    """Independent reader: returns {size: RGBA image} straight from the bytes."""
    data = open(path, "rb").read()
    _, kind, count = struct.unpack_from("<HHH", data, 0)
    assert kind == 1
    found = {}
    for i in range(count):
        w, h, _, _, _, bpp, n, off = struct.unpack_from("<BBBBHHII", data, 6 + 16 * i)
        w, h = w or 256, h or 256
        blob = data[off:off + n]
        assert len(blob) == n and bpp == 32 and w not in found
        if blob[:8] == b"\x89PNG\r\n\x1a\n":
            im = Image.open(io.BytesIO(blob)).convert("RGBA")
        else:
            _, bw, bh = struct.unpack_from("<Iii", blob, 0)
            assert (bw, bh) == (w, h * 2)
            im = Image.frombytes("RGBA", (w, h), blob[40:40 + w * h * 4], "raw", "BGRA", 0, -1)
        assert im.size == (w, h)
        found[w] = im
    return found


def verify_ico(path, images):
    own = read_ico(path)
    assert sorted(own) == sorted(SIZES), sorted(own)
    with Image.open(path) as pil:
        assert sorted(s[0] for s in pil.ico.sizes()) == sorted(SIZES)
        for s in SIZES:
            ref = images[s].tobytes()
            assert own[s].tobytes() == ref, "own reader differs at %d" % s
            assert pil.ico.getimage((s, s)).convert("RGBA").tobytes() == ref, \
                "Pillow reader differs at %d" % s
    return len(own)


# ---------------------------------------------------------------- preview
def make_preview(images):
    gap = 24
    real = (256, 128, 48, 32, 24, 20, 16)
    zoom = ((16, 16), (20, 12), (24, 10), (32, 8))
    width = gap + sum(s * z + gap for s, z in zoom)
    row_h = 256 + 2 * gap
    sheet = Image.new("RGB", (width, row_h * 4))
    for row, bg in enumerate(((32, 32, 32), (243, 243, 243)) * 2):
        strip = Image.new("RGB", (width, row_h), bg)
        x = gap
        if row < 2:
            for s in real:
                strip.paste(images[s], (x, (row_h - s) // 2), images[s])
                x += s + gap + 8
        else:
            for s, z in zoom:
                big = images[s].resize((s * z, s * z), Image.NEAREST)
                strip.paste(big, (x, (row_h - s * z) // 2), big)
                x += s * z + gap
        sheet.paste(strip, (0, row * row_h))
    return sheet


# ---------------------------------------------------------------- installer
def make_wizard_picture():
    """Left-hand picture on the first and last installer pages (3 x 164x314)."""
    width, height = 492, 942
    top, bottom = (27, 29, 34), (12, 36, 70)
    sheet = Image.new("RGBA", (width, height))
    for y in range(height):
        k = y / (height - 1)
        row = tuple(int(a + (b - a) * k + 0.5) for a, b in zip(top, bottom)) + (255,)
        sheet.paste(row, (0, y, width, y + 1))
    sheet.alpha_composite(render(256), ((width - 256) // 2, (height - 256) // 2 - 40))
    return sheet.convert("RGB")


def main():
    images = {s: render(s) for s in SIZES}
    ico = os.path.join(HERE, "SnippingTool.ico")
    write_ico(ico, [images[s] for s in SIZES])
    count = verify_ico(ico, images)

    installer = os.path.join(HERE, "..", "installer")
    images[256].save(os.path.join(installer, "wizard-small.png"), optimize=True)
    make_wizard_picture().save(os.path.join(installer, "wizard.png"), optimize=True)

    if len(sys.argv) > 1:
        make_preview(images).save(sys.argv[1], optimize=True)
    print("SnippingTool.ico: %d sizes checked, %d bytes" % (count, os.path.getsize(ico)))


if __name__ == "__main__":
    main()
