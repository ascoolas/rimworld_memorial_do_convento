"""第八批 A 组（M3 批要用的）：床头面包小袋、金币、五个气泡图、三种粒子。规格：/mnt/project-files/art/贴图规格_第八批_E03.md 第 A2–A4 节与开头 fleck。
运行：python3 gen_batch8.py <Mod/Textures/MemorialDirector 目录> [预览输出目录]
透视图层（A1）用美术定稿（Mod/Tools/art/gen_xray_final.py），这里不做。"""
import sys, os, math, random
from PIL import Image, ImageDraw, ImageFilter
from artkit import Canvas, hexc

OUT = sys.argv[1]
REVIEW = sys.argv[2] if len(sys.argv) > 2 else None
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path
made = {}
def keep(n, img): made[n] = img; return img

# ---------- A2 床头面包小袋：本色麻布，口用细绳收紧，挂在钉子上，袋底鼓出一个圆面包 ----------
def saco_pao():
    c = Canvas(128, 128)
    c.ell((60, 14, 68, 22), '#4A4A50')                                    # 钉子
    c.line([(64, 18), (52, 40)], '#7A6448', 3); c.line([(64, 18), (76, 40)], '#7A6448', 3)   # 挂绳
    c.poly([(50, 40), (78, 40), (82, 50), (46, 50)], '#B8A888')          # 收口的褶
    for x in (54, 60, 66, 72): c.line([(x, 41), (x - 1, 50)], '#9A8A6A', 1.5)
    c.rect((47, 46, 81, 51), '#7A6448')                                   # 收口绳
    c.poly([(46, 50), (82, 50), (96, 78), (94, 100), (78, 112), (50, 112), (34, 100), (32, 78)], '#C8B898')
    c.ell((40, 70, 92, 112), '#D4C4A4')                                   # 面包顶出来的圆
    c.poly([(82, 50), (96, 78), (94, 100), (78, 112), (84, 86)], '#A89878')   # 右下暗面
    c.arc((44, 74, 88, 108), 200, 320, '#E2D4B8', 3)                      # 鼓起的高光
    c.line([(50, 58), (44, 84)], '#B0A080', 1.5); c.line([(70, 56), (74, 80)], '#B0A080', 1.5)
    keep('Saco_Pao', c.finish(path=P('Props', 'Saco_Pao.png'), shade=8))

# ---------- A4 金币（同铜币形，1 枚 / 几枚 / 一小堆），一枚上一个小十字 ----------
G, GD, GL = '#D8B040', '#9A7A28', '#F0D878'
def coin(c, x, y, r, cross=False):
    c.ell((x - r, y - r * 0.8, x + r, y + r * 0.8), GD)
    c.ell((x - r, y - r * 0.8 - 2, x + r, y + r * 0.8 - 2), G)
    c.arc((x - r * 0.75, y - r * 0.6 - 2, x + r * 0.75, y + r * 0.6 - 2), 200, 300, GL, 2)
    if cross:
        c.line([(x, y - r * 0.45 - 2), (x, y + r * 0.45 - 2)], GD, 2); c.line([(x - r * 0.35, y - 2), (x + r * 0.35, y - 2)], GD, 2)
def moeda():
    c = Canvas(128, 128); coin(c, 64, 66, 18, True)
    keep('Moeda_Ouro_a', c.finish(path=P('Props', 'Moeda_Ouro', 'Moeda_Ouro_a.png')))
    c = Canvas(128, 128)
    for (x, y, cr) in [(48, 72, False), (78, 62, True), (66, 84, False), (86, 86, False)]: coin(c, x, y, 15, cr)
    keep('Moeda_Ouro_b', c.finish(path=P('Props', 'Moeda_Ouro', 'Moeda_Ouro_b.png')))
    c = Canvas(128, 128); r = random.Random(8)
    for i in range(14):
        a = r.uniform(0, 6.28); d = r.uniform(0, 22)
        coin(c, 64 + math.cos(a) * d * 1.3, 74 + math.sin(a) * d * 0.7 - (22 - d) * 0.5, 14, i == 13)
    keep('Moeda_Ouro_c', c.finish(path=P('Props', 'Moeda_Ouro', 'Moeda_Ouro_c.png')))

# ---------- A3 气泡新图（128×128，原版风格：彩色填充 + 深色描边，和 gen_bubbles.py 一致） ----------
INK = (34, 30, 30, 255); SKIN = (244, 206, 150, 255)
def big():
    S = 4; im = Image.new('RGBA', (128 * S, 128 * S), (0, 0, 0, 0)); return S, im, ImageDraw.Draw(im)
def save_bubble(im, name): im = im.resize((128, 128), Image.LANCZOS); im.save(P('Bubbles', name + '.png')); keep('Bubble_' + name, im)
def kid(name, girl):
    S, im, d = big()
    E = lambda b, **k: d.ellipse([v * S for v in b], **k)
    hair = (120, 78, 44, 255)
    if girl:                                                  # 两根辫子
        for x in (18, 110): E((x - 12, 58, x + 12, 96), fill=hair, outline=INK, width=5 * S)
    E((22, 18, 106, 106), fill=SKIN, outline=INK, width=6 * S)
    d.chord([22 * S, 14 * S, 106 * S, 84 * S], 180, 360, fill=hair, outline=INK, width=6 * S)   # 头发
    E((44, 56, 54, 66), fill=INK); E((74, 56, 84, 66), fill=INK)
    d.arc([48 * S, 66 * S, 80 * S, 90 * S], 20, 160, fill=INK, width=5 * S)
    dot = (226, 120, 170, 255) if girl else (96, 150, 222, 255)
    E((92, 92, 120, 120), fill=dot, outline=INK, width=5 * S)  # 粉点 / 蓝点
    if girl: E((56, 14, 72, 30), fill=dot, outline=INK, width=4 * S)   # 小发结
    save_bubble(im, name)
def bebe():
    S, im, d = big()
    E = lambda b, **k: d.ellipse([v * S for v in b], **k)
    d.rounded_rectangle([20 * S, 22 * S, 108 * S, 116 * S], radius=40 * S, fill=(240, 236, 226, 255), outline=INK, width=6 * S)   # 襁褓
    d.line([(30 * S, 84 * S), (98 * S, 100 * S)], fill=(200, 192, 176, 255), width=5 * S); d.line([(30 * S, 100 * S), (90 * S, 112 * S)], fill=(200, 192, 176, 255), width=5 * S)
    E((38, 30, 90, 80), fill=SKIN, outline=INK, width=5 * S)
    d.arc([46 * S, 48 * S, 60 * S, 58 * S], 20, 160, fill=INK, width=4 * S); d.arc([68 * S, 48 * S, 82 * S, 58 * S], 20, 160, fill=INK, width=4 * S)   # 睡着的眼
    E((60, 62, 68, 70), fill=(214, 120, 110, 255))
    save_bubble(im, 'Bebe')
def sol():
    S, im, d = big(); gold = (232, 184, 64, 255)
    for k in range(8):
        a = k * math.pi / 4; cx, cy = 64, 64
        p = [(cx + math.cos(a) * 58, cy + math.sin(a) * 58), (cx + math.cos(a + 0.22) * 36, cy + math.sin(a + 0.22) * 36), (cx + math.cos(a - 0.22) * 36, cy + math.sin(a - 0.22) * 36)]
        d.polygon([(x * S, y * S) for x, y in p], fill=gold, outline=INK, width=4 * S)
    d.ellipse([30 * S, 30 * S, 98 * S, 98 * S], fill=gold, outline=INK, width=6 * S)
    d.arc([40 * S, 40 * S, 88 * S, 88 * S], 200, 280, fill=(248, 220, 130, 255), width=5 * S)
    save_bubble(im, 'Sol')
def dor():
    S, im, d = big(); red = (200, 58, 42, 255)
    bolt = [(70, 8), (34, 66), (60, 66), (44, 120), (96, 52), (68, 52), (86, 8)]
    d.polygon([(x * S, y * S) for x, y in bolt], fill=red, outline=INK, width=6 * S)
    for (x0, y0, x1, y1) in [(14, 30, 28, 40), (10, 70, 26, 70), (104, 84, 118, 92), (106, 30, 120, 22)]:
        d.line([(x0 * S, y0 * S), (x1 * S, y1 * S)], fill=INK, width=9 * S); d.line([(x0 * S, y0 * S), (x1 * S, y1 * S)], fill=red, width=4 * S)
    save_bubble(im, 'Dor')

# ---------- 粒子：脓滴、眼睛绿光、黄影子 ----------
def flecks():
    c = Canvas(64, 64)                                                     # 脓滴：暗黄绿水滴，不描黑边
    c.poly([(32, 10), (42, 34), (40, 46), (32, 52), (24, 46), (22, 34)], '#8A8A3A')
    c.ell((22, 30, 42, 52), '#8A8A3A'); c.ell((26, 34, 32, 42), '#B0B060')
    keep('Gota_Pus', c.finish(outline=0, path=P('Flecks', 'Gota_Pus.png')))
    img = Image.new('RGBA', (128, 128), (0, 0, 0, 0)); d = ImageDraw.Draw(img)   # 绿光：柔边小光团
    d.ellipse((44, 44, 84, 84), fill=(122, 208, 160, 255)); d.ellipse((58, 58, 70, 70), fill=(220, 255, 236, 255))
    img = img.filter(ImageFilter.GaussianBlur(9)); keep('Olho_Verde', img); img.save(P('Flecks', 'Olho_Verde.png'))
    S = 4; im = Image.new('RGBA', (64 * S, 64 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)   # 黄影子：六条腿的小虫剪影，头朝右（= 速度方向 0°）
    col = (216, 184, 74, 153)
    d.ellipse([18 * S, 24 * S, 46 * S, 40 * S], fill=col); d.ellipse([42 * S, 27 * S, 52 * S, 37 * S], fill=col)
    for k, x in enumerate((24, 32, 40)):
        dx = (k - 1) * 3
        d.line([(x * S, 28 * S), ((x - 4 + dx) * S, 16 * S)], fill=col, width=3 * S); d.line([(x * S, 36 * S), ((x - 4 + dx) * S, 48 * S)], fill=col, width=3 * S)
    im = im.resize((64, 64), Image.LANCZOS); keep('Sombra_Amarela', im); im.save(P('Flecks', 'Sombra_Amarela.png'))

saco_pao(); moeda(); kid('Menino', False); kid('Menina', True); bebe(); sol(); dor(); flecks()
if REVIEW:
    os.makedirs(REVIEW, exist_ok=True)
    names = list(made); W = 150; sheet = Image.new('RGBA', (W * len(names), 170), (232, 226, 212, 255)); d = ImageDraw.Draw(sheet)
    for i, n in enumerate(names):
        im = made[n].copy(); im.thumbnail((128, 128)); sheet.alpha_composite(im, (i * W + 11 + (128 - im.width) // 2, 8 + (128 - im.height) // 2)); d.text((i * W + 8, 148), n, fill=(30, 30, 30, 255))
    sheet.save(os.path.join(REVIEW, '第八批A组_预览.png'))
print(sorted(made))
