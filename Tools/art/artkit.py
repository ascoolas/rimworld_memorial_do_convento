"""
贴图小工具：按《贴图规格》第 0 节的全片通用规范画图。
- 先在透明画布上平涂各色块，最后统一加 3px 外描边 #0F0F12（膨胀 alpha 得到）。
- 2 倍超采样后缩小，边缘更顺。
以后每批贴图都用这个模块，保证风格一致。
"""
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import math

OUTLINE = (15, 15, 18, 255)
SS = 2  # 超采样倍数

def hexc(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

class Canvas:
    """在 w×h（最终像素）的画布上画；坐标用最终像素，内部按 SS 放大。"""
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.img = Image.new('RGBA', (w * SS, h * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)

    def S(self, v):
        if isinstance(v, (list, tuple)):
            return [x * SS for x in v]
        return v * SS

    def poly(self, pts, fill, line=None, width=2):
        self.d.polygon([(x * SS, y * SS) for x, y in pts], fill=hexc(fill) if isinstance(fill, str) else fill)
        if line:
            self.d.line([(x * SS, y * SS) for x, y in pts + [pts[0]]], fill=hexc(line), width=width * SS, joint='curve')

    def rect(self, box, fill, r=0):
        b = self.S(list(box))
        if r: self.d.rounded_rectangle(b, radius=r * SS, fill=hexc(fill) if isinstance(fill, str) else fill)
        else: self.d.rectangle(b, fill=hexc(fill) if isinstance(fill, str) else fill)

    def ell(self, box, fill):
        self.d.ellipse(self.S(list(box)), fill=hexc(fill) if isinstance(fill, str) else fill)

    def line(self, pts, color, width=2):
        self.d.line([(x * SS, y * SS) for x, y in pts], fill=hexc(color) if isinstance(color, str) else color, width=max(1, int(width * SS)), joint='curve')

    def arc(self, box, start, end, color, width=2):
        self.d.arc(self.S(list(box)), start, end, fill=hexc(color), width=int(width * SS))

    def erase(self, pts):
        """把多边形区域挖空（透明）。"""
        mask = Image.new('L', self.img.size, 0)
        ImageDraw.Draw(mask).polygon([(x * SS, y * SS) for x, y in pts], fill=255)
        a = self.img.getchannel('A')
        a = ImageChops.subtract(a, mask)
        self.img.putalpha(a)

    def erase_rect(self, box):
        x0, y0, x1, y1 = box
        self.erase([(x0, y0), (x1, y0), (x1, y1), (x0, y1)])

    def finish(self, outline=3, rotate=0, path=None, shade=0):
        img = self.img
        if rotate:
            img = img.rotate(rotate, resample=Image.BICUBIC, expand=False)
        if shade:
            img = add_shade(img, shade)
        if outline:
            a = img.getchannel('A').point(lambda v: 255 if v > 100 else 0)
            k = outline * SS * 2 + 1
            grown = a.filter(ImageFilter.MaxFilter(k if k % 2 else k + 1))
            ol = Image.new('RGBA', img.size, OUTLINE)
            ol.putalpha(grown)
            img = Image.alpha_composite(ol, img)
        img = img.resize((self.w, self.h), Image.LANCZOS)
        if path:
            img.save(path)
        return img

def stripes_h(c, box, colors, width, gap, start=0):
    """在 box 内画横条纹（只画在已有像素上）。"""
    x0, y0, x1, y1 = box
    layer = Image.new('RGBA', c.img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    y = y0 + start; i = 0
    while y < y1:
        d.rectangle([x0 * SS, y * SS, x1 * SS, (y + width) * SS], fill=hexc(colors[i % len(colors)]))
        y += width + gap; i += 1
    base_a = c.img.getchannel('A')
    la = ImageChops.multiply(layer.getchannel('A'), base_a)
    layer.putalpha(la)
    c.img = Image.alpha_composite(c.img, layer)
    c.d = ImageDraw.Draw(c.img)

def rot(pts, ang_deg, cx, cy):
    a = math.radians(ang_deg)
    return [(cx + (x - cx) * math.cos(a) - (y - cy) * math.sin(a), cy + (x - cx) * math.sin(a) + (y - cy) * math.cos(a)) for x, y in pts]


def add_shade(img, px=8, dark=0.30, light=0.14):
    """立体感：光从左上来——形状靠右下的一圈压暗，靠左上的一圈提亮（旋转之后再做，光向不变）。px 是最终像素宽度。"""
    a = img.getchannel('A').point(lambda v: 255 if v > 100 else 0)
    k = px * SS
    shifted_br = ImageChops.offset(a, -k, -k)        # 形状往左上挪：没被盖住的是右下边缘
    shifted_tl = ImageChops.offset(a, k // 2, k // 2)
    edge_br = ImageChops.subtract(a, shifted_br).filter(ImageFilter.GaussianBlur(k / 3))
    edge_tl = ImageChops.subtract(a, shifted_tl).filter(ImageFilter.GaussianBlur(k / 4))
    edge_br = ImageChops.multiply(edge_br, a); edge_tl = ImageChops.multiply(edge_tl, a)
    rgb = img.convert('RGB')
    darker = Image.eval(rgb, lambda v: int(v * (1 - dark)))
    lighter = Image.eval(rgb, lambda v: int(v + (255 - v) * light))
    rgb = Image.composite(darker, rgb, edge_br)
    rgb = Image.composite(lighter, rgb, edge_tl.point(lambda v: v // 2))
    out = rgb.convert('RGBA'); out.putalpha(img.getchannel('A'))
    return out
