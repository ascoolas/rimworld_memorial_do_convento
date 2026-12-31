"""仓库瓦屋顶覆盖层 MD_Telhado_ARM，第二版（总导演 2026-12-31，Arend 审 E06 SH46：“一大片橙色的无法识别的遮盖”）。
第一版瓦色太艳、每片瓦颜色随机、青苔是一个个椭圆，又没有坡面，远看只是一块花布。
这一版整座屋顶一起画（40×31 格），再切成六条：
  · 四面坡：屋脊 x49–71，两头斜脊下到四角；太阳在东北（和仓库墙影一致），四个坡四种明暗，远看就是屋顶；
  · 旧陶瓦的暗红褐，瓦片之间只差一点点；深浅按大片走，青苔只长在檐口和背阴坡；
  · 屋脊、斜脊压一道筒瓦，檐口有厚度，炉子上方有一座石烟囱。
三态 Inteiro / Meio / Viga 用同一副屋架，椽子位置和第一版相同（SH60–62 的站位按它定的）。
运行：python3 telhado_arm.py <Textures/MemorialDirector 目录>"""
import sys, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

G = 64; W, H = 40 * G, 31 * G                       # 左上角 = 世界 (40, 66)
STRIPS = [(1, 61, 65), (2, 56, 60), (3, 51, 55), (4, 46, 50), (5, 41, 45), (6, 35, 40)]
RIDGE_Z, HIP = 15.0, 9.0                             # 屋脊离北檐 15 格（条3/条4 之间）；两头斜坡深 9 格
rng = np.random.default_rng(46)

def noise(cell, seed):
    """大片柔和的深浅，-1..1；cell = 斑块大小（格）"""
    r = np.random.default_rng(seed); w, h = int(40 / cell) + 3, int(31 / cell) + 3
    im = Image.fromarray((r.random((h, w)) * 255).astype('uint8')).resize((int(w * cell * G), int(h * cell * G)), Image.BICUBIC)
    a = np.asarray(im, float)[:H, :W] / 255; return (a - a.mean()) / a.std() / 2

yy, xx = np.mgrid[0:H, 0:W].astype('float32'); x = (xx + .5) / G; y = (yy + .5) / G
hn, hs = y / RIDGE_Z, (31 - y) / (31 - RIDGE_Z)      # 每个坡面从檐口（0）到屋脊（1）
hw, he = x / HIP, (40 - x) / HIP
hh = np.minimum(np.minimum(hn, hs), np.minimum(hw, he))
side = np.argmin(np.stack([hn, hs, hw, he]), 0)      # 0 北 1 南 2 西 3 东
u = np.where(side < 2, x, y)                         # 沿檐口方向
v = np.choose(side, [y, 31 - y, x, 40 - x])          # 离檐口多远（格）

def tiles():
    base = np.array([(144, 90, 69), (105, 64, 52), (89, 55, 47), (134, 82, 64)], float)[side]   # 北 南 西 东
    pu, pv = .5, .625
    cu, cv = np.floor(u / pu).astype(int), np.floor(v / pv).astype(int)
    fu, fv = u / pu - cu, v / pv - cv
    tab = np.random.default_rng(7).normal(0, 1, (4, 90, 60)); t = np.clip(tab[side, cu, cv], -1.6, 1.6)
    k = 1 + .028 * t                                                     # 瓦与瓦只差一点点
    k *= 1 + .085 * noise(6, 1) + .045 * noise(1.7, 2)                   # 大片深浅
    k *= .90 + .16 * hh                                                  # 檐口脏一点，越往上越干净
    k *= 1 + .10 * np.cos((fu - .40) * 2 * np.pi)                        # 筒瓦圆背
    k *= np.where((fu < .07) | (fu > .93), .72, 1)                       # 两垄之间的沟
    k *= np.where(fv < .09, .74, np.where(fv > .84, 1.06, 1))            # 上一排瓦头压下来的影子
    c = base * k[..., None]
    old = np.random.default_rng(9).random((4, 90, 60))[side, cu, cv] < .018   # 零星换过、发黑的瓦
    c = np.where(old[..., None], c * .84, c)
    m = np.clip((noise(1.3, 3) + .6 * noise(.45, 4) - .75 - 1.1 * hh + .25 * (side == 1) + .25 * (side == 2)) * 1.6, 0, .42)[..., None]
    c = c * (1 - m) + np.array([92, 90, 58]) * m                         # 青苔：檐口、背阴坡，边缘化开
    return np.clip(c, 0, 255)

RIDGE = [((HIP, RIDGE_Z), (40 - HIP, RIDGE_Z))]
HIPS = [((0, 0), (HIP, RIDGE_Z)), ((40, 0), (40 - HIP, RIDGE_Z)), ((0, 31), (HIP, RIDGE_Z)), ((40, 31), (40 - HIP, RIDGE_Z))]

def caps(im):
    """屋脊、斜脊：先落一道影子，再压一排横着的筒瓦"""
    sh = Image.new('L', (W, H), 0); d = ImageDraw.Draw(sh)
    for a, b in RIDGE + HIPS: d.line([(a[0] * G - 12, a[1] * G + 20), (b[0] * G - 12, b[1] * G + 20)], fill=150, width=44)
    im.paste((38, 22, 20), (0, 0), sh.filter(ImageFilter.GaussianBlur(9)))
    d = ImageDraw.Draw(im)
    for a, b in HIPS + RIDGE:
        a, b = np.array(a) * G, np.array(b) * G; L = np.linalg.norm(b - a); t = (b - a) / L; n = np.array([-t[1], t[0]])
        if n[1] > 0: n = -n                                              # n 朝北 = 受光边
        q = lambda s, w: tuple(a + t * s + n * w)
        d.line([tuple(a), tuple(b)], fill=(52, 30, 26), width=46)
        for i, s in enumerate(np.arange(0, L, 40)):
            e = min(s + 37, L); f = 1 + .05 * np.sin(i * 2.4)
            for w0, w1, c in ((-19, 19, (136, 85, 66)), (2, 15, (166, 108, 84)), (-19, -10, (102, 62, 50))):
                d.polygon([q(s, w0), q(e, w0), q(e, w1), q(s, w1)], fill=tuple(int(z * f) for z in c))

def eaves(im):
    d = ImageDraw.Draw(im)
    for w, c in ((14, (30, 19, 18)), (5, (15, 15, 18))): d.rectangle((0, 0, W - 1, H - 1), outline=c, width=w)

def chimney(im):
    """炉子 72,61 正上方的石砌烟囱，影子落向西南"""
    cx, cy = 32.5 * G, 4.5 * G
    sh = Image.new('L', (W, H), 0)
    ImageDraw.Draw(sh).polygon([(cx - 50, cy - 50), (cx + 50, cy + 50), (cx - 30, cy + 130), (cx - 130, cy + 130), (cx - 130, cy + 30)], fill=140)
    im.paste((30, 18, 18), (0, 0), sh.filter(ImageFilter.GaussianBlur(6)))
    d = ImageDraw.Draw(im); r = lambda s, c, o=(15, 15, 18), w=5: d.rectangle((cx - s, cy - s, cx + s, cy + s), fill=c, outline=o, width=w)
    r(62, (150, 143, 130)); r(48, (172, 165, 150), (120, 113, 102), 3)
    for k in (-20, 20): d.line((cx + k, cy - 60, cx + k, cy - 34), fill=(110, 103, 93), width=3); d.line((cx + k, cy + 34, cx + k, cy + 60), fill=(110, 103, 93), width=3)
    r(30, (26, 22, 22))

def frame(im, mask=None, batten=False):
    """屋架：正坡椽子南北向、每格一根；两头斜坡的椽子东西向；斜脊梁、屋脊梁、檐檩"""
    d = ImageDraw.Draw(im); R, L, K = (92, 64, 40), (122, 90, 58), (15, 15, 18)
    if batten:
        a = np.zeros((H, W, 4), 'uint8'); on = (v * G) % 22 < 7; a[on] = (128, 98, 64, 255); im.alpha_composite(Image.fromarray(a))
    lay = Image.new('RGBA', (W, H), (0, 0, 0, 0)); l = ImageDraw.Draw(lay)
    for i in range(40):
        c = i * G + 32; l.rectangle((c - 8, -4, c + 8, H + 4), fill=R + (255,), outline=K + (255,), width=2); l.line((c - 4, 0, c - 4, H), fill=L + (255,), width=3)
    side2 = Image.new('RGBA', (W, H), (0, 0, 0, 0)); s = ImageDraw.Draw(side2)
    for i in range(31):
        c = i * G + 32; s.rectangle((-4, c - 8, W + 4, c + 8), fill=R + (255,), outline=K + (255,), width=2); s.line((0, c - 4, W, c - 4), fill=L + (255,), width=3)
    a = np.where((side < 2)[..., None], np.asarray(lay), np.asarray(side2)).astype('uint8'); im.alpha_composite(Image.fromarray(a))
    for (p, q) in HIPS + RIDGE:
        p, q = [tuple(np.array(t) * G) for t in (p, q)]
        d.line([p, q], fill=K + (255,), width=24); d.line([p, q], fill=R + (255,), width=19); d.line([(p[0], p[1] - 4), (q[0], q[1] - 4)], fill=L + (255,), width=4)
    d.rectangle((0, 0, W - 1, H - 1), outline=R + (255,), width=13); d.rectangle((0, 0, W - 1, H - 1), outline=K + (255,), width=3)

def holes():
    """半拆：按瓦的格子一片一片地缺，边是锯齿；每条 5–7 处，落在 SH60 掀开的那一段（x56–72）附近多一些"""
    r = random.Random(60); cu, cv = np.floor(u / .5), np.floor(v / .625); m = np.zeros((H, W), bool)
    qx = np.where(side < 2, (cu + .5) * .5, x); qy = np.where(side < 2, y, (cu + .5) * .5)
    jag = np.random.default_rng(5).random((4, 90, 60))[side, cu.astype(int), 0] * .9
    for no, z0, z1 in STRIPS:
        top, bot = 66 - z1 - 1, 66 - z0
        for j in range(r.randint(5, 7)):
            cx = r.uniform(17, 31) if j < 3 else r.uniform(3, 37); w = r.uniform(1.3, 3.2); cy = r.uniform(top + 1, bot - 1); h = r.uniform(.8, 1.9)
            b = (abs(qx - cx) < w) & (abs(np.floor(qy / .625) * .625 + .3 - cy) < h - jag * .8) & (y > top) & (y < bot)
            m |= b
    return m & (hh < .97)

def build(out):
    t = Image.fromarray(tiles().astype('uint8')); caps(t); eaves(t)
    full = t.copy(); chimney(full)
    m = holes(); under = Image.new('RGBA', (W, H), (0, 0, 0, 0)); frame(under, batten=True)
    edge = np.asarray(Image.fromarray((m * 255).astype('uint8')).filter(ImageFilter.MaxFilter(7))) > 0
    top = np.dstack([np.asarray(full), np.where(m, 0, 255).astype('uint8')]); top[edge & ~m] = (34, 21, 20, 255)
    half = under.copy(); half.alpha_composite(Image.fromarray(top)); a = np.array(half)
    a[..., 3] = np.where(m, a[..., 3], 255); half = Image.fromarray(a)
    viga = Image.new('RGBA', (W, H), (0, 0, 0, 0)); frame(viga)
    d = ImageDraw.Draw(viga); r = random.Random(3)                       # 还挂着几截板条
    for _ in range(26):
        yy0 = r.randrange(40, H - 40); x0 = r.randrange(9 * G, 26 * G); d.rectangle((x0, yy0, x0 + r.randint(120, 300), yy0 + 8), fill=(138, 106, 68, 255), outline=(15, 15, 18, 255))
    os.makedirs(os.path.join(out, 'Overlays', 'Telhado_ARM'), exist_ok=True)
    for st, im in (('Inteiro', full.convert('RGBA')), ('Meio', half), ('Viga', viga)):
        for no, z0, z1 in STRIPS: im.crop((0, (65 - z1) * G, W, (66 - z0) * G)).save(os.path.join(out, 'Overlays', 'Telhado_ARM', f'Telhado_{no}_{st}.png'))
    return full.convert('RGBA'), half, viga

if __name__ == '__main__':
    build(sys.argv[1])
