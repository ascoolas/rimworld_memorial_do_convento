"""E06 SH87 / SH89（Arend 2026-12-31）：
  · Sombra_Grande：大鸟掠过时压在地上和人身上的大影子（按船身、两翼、头的真实贴图剪影拼，边缘化开），头朝北；
  · Meda：割下来立着的麦垛；Palha_Monte：松散的麦草堆（盖在躺着的人腿上）。
运行：python3 gen_e06_restolho.py <Textures/MemorialDirector 目录>"""
import sys, os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
D = sys.argv[1]; INK = (15, 15, 18, 255)
GOLD = [(192, 152, 76), (176, 134, 60), (206, 170, 96), (158, 116, 50), (184, 142, 66)]
def out(im, *p):
    f = os.path.join(D, 'Props', *p); os.makedirs(os.path.dirname(f), exist_ok=True); im.save(f)

def shadow():
    N = 1024; k = N / 10; P = os.path.join(D, 'Props', 'Passarola'); m = Image.new('L', (N, N), 0)
    def put(name, size, off):
        i = Image.open(os.path.join(P, name + '.png')).convert('RGBA').getchannel('A').point(lambda v: 255 if v > 60 else 0)
        i = i.resize((int(size[0] * k), int(size[1] * k)), Image.LANCZOS)
        m.paste(255, (int(N / 2 + off[0] * k - i.width / 2), int(N / 2 - off[1] * k - i.height / 2)), i)
    put('Passarola_Casco_Completa', (10, 10), (0, 0)); put('Passarola_Asa_L', (2, 4), (-2.25, 0)); put('Passarola_Asa_R', (2, 4), (2.25, 0)); put('Passarola_Cabeca', (2, 2), (0, 3.75))
    m = m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(9))
    im = Image.new('RGBA', (N, N), (12, 10, 20, 0)); im.putalpha(m); out(im, 'Passarola', 'Sombra_Grande.png')

def outline(im, r):
    a = im.getchannel('A').point(lambda v: 255 if v > 100 else 0)
    e = a.filter(ImageFilter.MaxFilter(r * 2 + 1)).filter(ImageFilter.GaussianBlur(1)); b = Image.new('RGBA', im.size, INK); b.putalpha(e); b.alpha_composite(im); return b

def straw(d, x, y, ang, L, w, c): d.line([(x, y), (x + math.cos(ang) * L, y + math.sin(ang) * L)], fill=c + (255,), width=w)

def meda():
    S = 512; im = Image.new('RGBA', (S, S)); d = ImageDraw.Draw(im); r = random.Random(4); cx = S / 2
    d.polygon([(cx - 150, 455), (cx - 48, 240), (cx - 92, 120), (cx - 50, 85), (cx + 50, 85), (cx + 92, 120), (cx + 48, 240), (cx + 150, 455), (cx + 70, 474), (cx - 70, 474)], fill=(170, 124, 52, 255))
    for i in range(150):                                    # 秆：从腰往下散开
        t = r.uniform(-1, 1); c = GOLD[r.randrange(5)]; f = 1.06 - .22 * max(0, -t)          # 光从右边来，左边暗
        c = tuple(int(min(255, v * f)) for v in c)
        d.line([(cx + t * 46, 250), (cx + t * 146 + r.uniform(-6, 6), 440 + (1 - t * t) * 30 + r.uniform(-8, 8))], fill=c + (255,), width=r.choice((5, 6, 7)))
    for i in range(110):                                    # 穗：从腰往上张开，头上一粒粒
        t = r.uniform(-1, 1); c = GOLD[r.randrange(5)]; f = 1.06 - .22 * max(0, -t); c = tuple(int(min(255, v * f)) for v in c)
        x, y = cx + t * 118 + r.uniform(-6, 6), 60 + 55 * t * t + r.uniform(0, 60)
        d.line([(cx + t * 44, 250), (x, y)], fill=c + (255,), width=4); d.ellipse((x - 7, y - 17, x + 7, y + 15), fill=tuple(int(v * .93) for v in c) + (255,)); d.line([(x, y - 12), (x, y + 10)], fill=(150, 108, 44, 255), width=2)
    d.rounded_rectangle((cx - 58, 232, cx + 58, 266), 14, fill=(128, 88, 40, 255)); d.line([(cx - 54, 249), (cx + 54, 249)], fill=(166, 120, 58, 255), width=5)
    out(outline(im, 8).resize((256, 256), Image.LANCZOS), 'Meda', 'Meda.png')

def monte():
    W, H = 640, 640; r = random.Random(9); im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im)
    lumps = [(330, 185, 225, 125), (245, 320, 140, 230), (345, 330, 205, 135), (335, 462, 225, 120)]   # 几坨摊开的草，不是一个球；左边是齐的，正好盖到脖子
    for cx, cy, a, b in lumps: d.ellipse((cx - a, cy - b, cx + a, cy + b), fill=(158, 114, 48, 255))
    for i in range(2300):
        cx, cy, a, b = lumps[i * 4 // 2300]; w, q = r.uniform(0, 2 * math.pi), math.sqrt(r.random()); x, y = cx + math.cos(w) * a * q, cy + math.sin(w) * b * q
        f = 1.0 - .20 * (y - cy) / b + .06 * (x - cx) / a - .06 * q * q; c = tuple(int(max(0, min(255, v * f))) for v in GOLD[r.randrange(5)])
        g = r.gauss(0.1, .5); L = r.uniform(44, 96); straw(d, x - math.cos(g) * L / 2, y - math.sin(g) * L / 2, g, L, r.choice((4, 5, 6)), c)
    for i in range(70):                                     # 边上支棱出来的几根
        a = r.uniform(0, 2 * math.pi); cx, cy, A, B = lumps[i % 4]; x, y = cx + math.cos(a) * A * .95, cy + math.sin(a) * B * .95; straw(d, x, y, r.gauss(0, .5) + (math.pi if math.cos(a) < 0 else 0), r.uniform(28, 60), 6, GOLD[r.randrange(5)])
    out(outline(im, 8).resize((320, 320), Image.LANCZOS), 'Meda', 'Palha_Monte.png')
shadow(); meda(); monte()
