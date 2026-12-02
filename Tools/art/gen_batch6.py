"""第六批：街景道具（全剧复用）。规格：/mnt/project-files/art/贴图规格_第六批_街景道具.md
运行：python3 gen_batch6.py <Mod/Textures/MemorialDirector 目录> [预览输出目录]
多朝向的东西先画“朝南”（正面朝画面下方），北/东由整张旋转得到，西 = 东的镜像（游戏自动镜像）。
128px 一格，3px 描边，光从左上。"""
import sys, os, math, random
from PIL import Image
from artkit import Canvas, hexc, stripes_h

OUT = sys.argv[1]
REVIEW = sys.argv[2] if len(sys.argv) > 2 else None
G = 128
SHADE = 9          # 立体感：右下压暗、左上提亮的宽度（像素）
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

WOOD = ('#3E2A1C', '#5A3E28', '#7A5A3A'); WOOD_D = ('#2A1C12', '#3E2A1C', '#563C28')
STONE = ('#8A8A86', '#B0AEA8', '#CFCCC4'); GRANITE = ('#6A6A6E', '#8C8C90', '#ADADB0')
MARBLE = ('#B8B4AC', '#E6E2D8', '#F8F6F0'); WATER = ('#2E5A7A', '#4A80A0', '#9CC8DC')
CLAY = ('#7A3A22', '#B8643C', '#D88A5A'); LIME = ('#B8B4A8', '#E4E0D4', '#F8F6F0')
IRON = ('#26262A', '#3E3E44', '#62626A'); HAY = ('#9A7A2A', '#D2AE4A', '#EED27A')
CREAM = '#DDD4BE'
# 遮阳布用低饱和的土色（2026-12-02 Arend：画面要统一柔和，不要五颜六色）；def 名不变
FITA = {'Vermelha': '#9A5444', 'Azul': '#647C8A', 'Amarela': '#B89A62', 'Verde': '#707A5A', 'Rosa': '#A88078', 'Lilas': '#857888'}

def save_rots(c, base, rots=('south', 'north', 'east')):
    ang = {'south': 0, 'north': 180, 'east': 90}
    for r in rots: c.finish(rotate=ang[r], path=P(base + f'_{r}.png'), shade=SHADE)

def plank_box(c, box, col=WOOD, horizontal=True, step=22):
    x0, y0, x1, y1 = box
    c.rect(box, col[1])
    if horizontal:
        y = y0 + step
        while y < y1 - 4: c.line([(x0 + 3, y), (x1 - 3, y)], col[0], 2); y += step
    else:
        x = x0 + step
        while x < x1 - 4: c.line([(x, y0 + 3), (x, y1 - 3)], col[0], 2); x += step
    c.line([(x0 + 3, y0 + 3), (x1 - 3, y0 + 3)], col[2], 3)

def jug(c, x, y, r=14):
    c.ell((x - r, y - r, x + r, y + r), CLAY[1]); c.ell((x - r * .45, y - r * .45, x + r * .45, y + r * .45), CLAY[0])
    c.arc((x - r, y - r, x + r, y + r), 200, 290, CLAY[2], 3)

def bowl(c, x, y, r=11, fill='#6A1E2A'):
    c.ell((x - r, y - r, x + r, y + r), CLAY[1]); c.ell((x - r + 4, y - r + 4, x + r - 4, y + r - 4), fill)

# ---------------- A1 摊位 Banca 3×2（画布 3×3，朝南：柜台在下） ----------------
def banca_base():
    c = Canvas(3 * G, 3 * G)
    top = 1.5 * G                              # 占地 z 方向两格：画布中间两格（y 64..320）
    # 后面两根细柱 + 前面两根
    for x in (22, 3 * G - 22):
        c.rect((x - 6, top - 60, x + 6, top + 116), WOOD[0])
    # 柜台（前排，0.7 格深）
    plank_box(c, (8, 238, 3 * G - 8, 318), WOOD, horizontal=False, step=48)
    c.rect((8, 300, 3 * G - 8, 318), WOOD[0])
    # 货：几筐菜果、陶罐、布匹
    rnd = random.Random(6)
    for bx in (40, 130, 220, 310):
        c.ell((bx - 30, 244, bx + 30, 296), '#6E5428'); c.ell((bx - 24, 248, bx + 24, 290), '#A8884A')
        col = rnd.choice([('#B83A2A', '#E0644A'), ('#4E7A2A', '#7AA84A'), ('#D89A2A', '#F0C85A'), ('#5A2A4A', '#8A4A6A')])
        for k in range(6):
            ox, oy = rnd.randint(-14, 14), rnd.randint(-12, 10)
            c.ell((bx + ox - 9, 268 + oy - 9, bx + ox + 9, 268 + oy + 9), col[0]); c.ell((bx + ox - 5, 268 + oy - 7, bx + ox + 3, 268 + oy + 1), col[1])
    # 后面一张小凳和两只麻袋（布下面隐约看得到）
    c.ell((60, 120, 120, 180), '#C8B890'); c.ell((270, 110, 330, 172), '#C8B890')
    c.rect((170, 150, 214, 194), WOOD[2])
    return c

def banca_toldo(color):
    c = Canvas(3 * G, 3 * G)
    x0, x1, y0, y1 = 4, 3 * G - 4, 72, 72 + int(1.6 * G)
    c.rect((x0, y0, x1, y1), CREAM)
    stripes_h_v(c, (x0, y0, x1, y1), color, int(0.25 * G))
    # 前沿一排小三角垂边
    n = 12; w = (x1 - x0) / n
    for i in range(n):
        c.poly([(x0 + i * w, y1), (x0 + (i + 1) * w, y1), (x0 + (i + .5) * w, y1 + 20)], color if i % 2 == 0 else CREAM)
    # 左上亮、右下暗的一层（布面起伏）
    c.line([(x0 + 4, y0 + 4), (x1 - 4, y0 + 4)], '#FFFFFF', 3)
    c.line([(x0 + 4, y1 - 3), (x1 - 4, y1 - 3)], '#00000040' if False else '#6A6050', 3)
    return c

def stripes_h_v(c, box, color, w):
    """竖条纹：颜色 / 米白 交替。"""
    x0, y0, x1, y1 = box; x = x0; i = 0
    while x < x1:
        if i % 2 == 0: c.rect((x, y0, min(x + w, x1), y1), color)
        x += w; i += 1

# ---------------- A2 吧台 Balcao 3×1（画布 3×3，朝南） ----------------
def balcao():
    c = Canvas(3 * G, 3 * G)
    y0, y1 = 1 * G + 10, 2 * G - 6
    plank_box(c, (6, y0, 3 * G - 6, y1), WOOD_D, horizontal=True, step=40)
    for i in range(3):                                 # 正面三块嵌板（下沿）
        x = 14 + i * 120
        c.rect((x, y1 - 26, x + 110, y1 - 6), WOOD_D[2]); c.rect((x + 6, y1 - 22, x + 104, y1 - 10), WOOD_D[0])
    jug(c, 80, y0 + 44, 20); bowl(c, 190, y0 + 46); bowl(c, 240, y0 + 40)
    return c

# ---------------- B1 喷泉 Chafariz 3×3 ----------------
def chafariz():
    c = Canvas(3 * G, 3 * G); cx = cy = 1.5 * G
    def octo(r): return [(cx + r * math.cos(math.radians(22.5 + 45 * k)), cy + r * math.sin(math.radians(22.5 + 45 * k))) for k in range(8)]
    c.poly(octo(186), MARBLE[1]); c.poly(octo(186 - 32), WATER[1]); c.poly(octo(186 - 32), None, MARBLE[0], 3)
    for r in (70, 105, 135):                           # 波纹
        c.arc((cx - r, cy - r, cx + r, cy + r), 200, 250, WATER[2], 3); c.arc((cx - r, cy - r, cx + r, cy + r), 20, 70, WATER[0], 3)
    for k in range(4):                                 # 四道水线
        a = math.radians(45 + 90 * k)
        c.line([(cx + 30 * math.cos(a), cy + 30 * math.sin(a)), (cx + 95 * math.cos(a), cy + 95 * math.sin(a))], WATER[2], 5)
    c.ell((cx - 22, cy - 22, cx + 22, cy + 22), MARBLE[0]); c.ell((cx - 34, cy - 34, cx + 34, cy + 34), MARBLE[1])
    c.ell((cx - 18, cy - 18, cx + 18, cy + 18), MARBLE[2]); c.ell((cx - 8, cy - 8, cx + 8, cy + 8), WATER[2])
    c.line(octo(186)[4:7], MARBLE[2], 4)               # 左上沿高光
    return c

# ---------------- B2 刑柱 Pelourinho / B3 石十字架 Cruzeiro（1×1，画 1×2 高：128×256） ----------------
def pelourinho():
    c = Canvas(G, 2 * G)
    c.rect((14, 200, 114, 250), STONE[0]); c.rect((26, 176, 102, 210), STONE[1]); c.line([(28, 178), (100, 178)], STONE[2], 3)
    c.rect((50, 46, 78, 180), STONE[1])
    for y in range(52, 176, 16): c.line([(50, y), (78, y + 10)], STONE[0], 3)   # 螺旋
    c.line([(53, 50), (53, 176)], STONE[2], 3)
    c.rect((42, 38, 86, 50), STONE[0])
    for x in (46, 58, 70, 82): c.line([(x, 38), (64, 8)], IRON[1], 3)           # 铁笼尖顶
    c.ell((58, 2, 70, 14), IRON[2])
    return c

def cruzeiro():
    c = Canvas(G, 2 * G)
    c.rect((10, 214, 118, 252), GRANITE[0]); c.rect((22, 192, 106, 220), GRANITE[1]); c.rect((34, 172, 94, 198), GRANITE[2])
    c.rect((54, 40, 74, 176), GRANITE[1]); c.line([(57, 44), (57, 172)], GRANITE[2], 3)
    c.rect((30, 56, 98, 74), GRANITE[1]); c.line([(32, 59), (96, 59)], GRANITE[2], 3)
    return c

# ---------------- B4 水井 Poco 2×2 ----------------
def poco():
    c = Canvas(2 * G, 2 * G); cx = cy = G
    c.ell((cx - 104, cy - 96, cx + 104, cy + 104), GRANITE[1]); c.ell((cx - 72, cy - 66, cx + 72, cy + 74), '#14202A')
    c.arc((cx - 104, cy - 96, cx + 104, cy + 104), 190, 280, GRANITE[2], 5); c.arc((cx - 72, cy - 66, cx + 72, cy + 74), 200, 300, '#2E4A5E', 4)
    for x in (cx - 112, cx + 100): c.rect((x, cy - 20, x + 14, cy + 26), WOOD[1])
    c.rect((cx - 116, cy - 6, cx + 116, cy + 8), WOOD[2]); c.line([(cx - 112, cy - 4), (cx + 112, cy - 4)], '#9A7A52', 2)
    c.line([(cx + 20, cy + 8), (cx + 20, cy + 30)], '#C8B890', 3)
    c.rect((cx + 4, cy + 28, cx + 36, cy + 58), WOOD[1], 4); c.rect((cx + 8, cy + 32, cx + 32, cy + 40), WOOD[0])
    return c

# ---------------- C1 陶罐 Talhas 2×1（画布 2×2，朝南） ----------------
def talhas():
    c = Canvas(2 * G, 2 * G)
    for (x, y, r) in ((80, 128, 62), (180, 136, 46)):
        c.ell((x - r, y - r, x + r, y + r), CLAY[1]); c.arc((x - r, y - r, x + r, y + r), 190, 280, CLAY[2], 6)
        c.arc((x - r, y - r, x + r, y + r), 20, 110, CLAY[0], 6)
        c.ell((x - r * .38, y - r * .38, x + r * .38, y + r * .38), CLAY[0]); c.ell((x - r * .26, y - r * .26, x + r * .26, y + r * .26), '#1E1410')
    return c

# ---------------- C2 烤炉 Forno 2×2（朝南：炉口在下） ----------------
def forno():
    c = Canvas(2 * G, 2 * G); cx, cy = G, G - 6
    c.ell((cx - 110, cy - 104, cx + 110, cy + 110), LIME[1]); c.ell((cx - 70, cy - 74, cx + 50, cy + 40), LIME[2])
    c.arc((cx - 110, cy - 104, cx + 110, cy + 110), 20, 160, LIME[0], 6)
    c.rect((cx - 34, cy + 70, cx + 34, cy + 120), '#141012', 30)        # 拱形炉口
    c.ell((cx - 18, cy + 96, cx + 18, cy + 118), '#D8641E'); c.ell((cx - 8, cy + 102, cx + 8, cy + 114), '#F6C25A')
    c.line([(cx - 40, cy + 70), (cx + 40, cy + 70)], LIME[0], 4)
    return c

# ---------------- C3 铁砧 Bigorna 1×1 ----------------
def bigorna():
    c = Canvas(G, G)
    c.ell((14, 22, 114, 118), WOOD[1]); c.arc((14, 22, 114, 118), 190, 280, WOOD[2], 4)
    for r in (16, 30): c.arc((64 - r, 70 - r, 64 + r, 70 + r), 0, 360, WOOD[0], 2)
    c.poly([(24, 50), (92, 50), (118, 64), (92, 78), (24, 78)], IRON[1]); c.line([(26, 53), (92, 53)], IRON[2], 3)
    c.rect((38, 78, 80, 92), IRON[0])
    return c

# ---------------- C4 晾衣绳 Estendal 3×1（画布 3×3，朝南） ----------------
def estendal():
    c = Canvas(3 * G, 3 * G); y = 1.5 * G - 20
    for x in (14, 3 * G - 26): c.rect((x, y - 8, x + 12, y + 14), WOOD[1])
    c.line([(20, y), (3 * G - 20, y)], '#C8B890', 3)
    clothes = [(46, 70, '#F2F0E8'), (128, 58, CREAM), (200, 64, '#A8B4B8'), (280, 50, '#9A5444')]
    for x, w, col in clothes:
        h = 70 if col != '#9A5444' else 56
        c.poly([(x, y), (x + w, y), (x + w - 4, y + h), (x + 4, y + h)], col)
        c.line([(x + 6, y + 4), (x + 6, y + h - 4)], '#FFFFFF' if col != '#F2F0E8' else '#D8D4CC', 2)
        c.ell((x + 2, y - 5, x + 10, y + 5), WOOD[2]); c.ell((x + w - 10, y - 5, x + w - 2, y + 5), WOOD[2])
    return c

# ---------------- C5 软木堆 Cortica_Pilha 2×1（画布 2×2，朝南） ----------------
def cortica():
    c = Canvas(2 * G, 2 * G); rnd = random.Random(9)
    for k in range(7):
        x = 20 + k * 30 + rnd.randint(-4, 4); y = 86 + rnd.randint(-8, 8)
        c.poly([(x, y), (x + 54, y - 6), (x + 60, y + 80), (x + 4, y + 86)], '#6E5E4E')
        c.poly([(x + 6, y + 4), (x + 48, y), (x + 52, y + 12), (x + 8, y + 16)], '#A0502E')     # 切口红褐
        for j in range(3): c.line([(x + 10 + j * 14, y + 24), (x + 14 + j * 14, y + 76)], '#4E4236', 2)
        c.line([(x + 2, y + 2), (x + 50, y - 4)], '#8E7E6A', 2)
    return c

# ---------------- C6 干草车 Carroca_Feno（沿用 Carroca_east 车身，3×3 画布） ----------------
def carroca_feno():
    base = Image.open(os.path.join(OUT, 'Props', 'Carroca_east.png')).convert('RGBA')
    c = Canvas(3 * G, 3 * G); rnd = random.Random(17)
    c.rect((40, 100, 270, 284), HAY[1], 40)
    for k in range(120):
        x, y = rnd.randint(46, 262), rnd.randint(104, 278); L = rnd.randint(10, 26); a = rnd.uniform(-0.8, 0.8)
        c.line([(x, y), (x + L * math.cos(a), y + L * math.sin(a))], rnd.choice(HAY), 2)
    for k in range(10):                                         # 翘出来的草茎
        x = rnd.randint(40, 270); y = rnd.choice([100, 284]); c.line([(x, y), (x + rnd.randint(-8, 8), y + (-16 if y == 100 else 16))], HAY[2], 2)
    c.ell((70, 120, 190, 190), HAY[2])
    hay = c.finish(outline=2, shade=SHADE)
    out = Image.alpha_composite(base, hay)
    out.save(P('Props', 'Carroca_Feno.png'))
    return out

# ---------------- D1 小船 Barco 2×4（画布 4×4，朝南：船头朝下） ----------------
def barco():
    c = Canvas(4 * G, 4 * G); cx = 2 * G
    def hull(s):
        pts = []
        for i in range(21):
            t = i / 20; z = -1.9 + 3.8 * t
            w = 0.95 * math.sin(math.pi * t) ** 0.6 * s
            pts.append((cx + w * G, 2 * G + z * G))
        return pts + [(2 * cx - x, y) for x, y in reversed(pts)]
    c.poly(hull(1.08), '#B8D8E4')                                    # 水线
    c.poly(hull(1.0), WOOD_D[1]); c.poly(hull(0.82), WOOD[1])
    for z in (-0.9, -0.3, 0.3, 0.9): c.line([(cx - 0.7 * G, 2 * G + z * G), (cx + 0.7 * G, 2 * G + z * G)], WOOD[0], 2)
    for z in (-0.5, 0.55): c.rect((cx - 0.72 * G, 2 * G + z * G - 12, cx + 0.72 * G, 2 * G + z * G + 12), WOOD[2])
    c.line([(cx - 0.55 * G, 2 * G - 1.2 * G), (cx + 0.9 * G, 2 * G + 1.0 * G)], WOOD[2], 7)   # 桨
    c.poly([(cx + 0.82 * G, 2 * G + 0.9 * G), (cx + 1.02 * G, 2 * G + 1.05 * G), (cx + 0.92 * G, 2 * G + 1.35 * G), (cx + 0.72 * G, 2 * G + 1.2 * G)], WOOD[2])
    return c

# ---------------- D2 渔网 Rede 2×2（朝南：网在两根桩之间横挂） ----------------
def rede():
    c = Canvas(2 * G, 2 * G); y0, y1 = 70, 170
    for x in (16, 2 * G - 28): c.rect((x, y0 - 14, x + 12, y1 + 4), WOOD[1])
    net = Canvas(2 * G, 2 * G)
    net.poly([(26, y0), (2 * G - 26, y0), (2 * G - 40, y1), (40, y1)], '#00000001')
    for x in range(26, 2 * G - 20, 32): c.line([(x, y0), (x + 8, y1)], '#C8C8C4', 2)
    for y in range(y0, y1 + 1, 32): c.line([(26 + (y - y0) * .14, y), (2 * G - 26 - (y - y0) * .14, y)], '#C8C8C4', 2)
    c.line([(22, y0), (2 * G - 22, y0)], '#8A7A5A', 3)
    for x in range(48, 2 * G - 40, 40): c.ell((x - 6, y1 - 4, x + 6, y1 + 8), '#E08A3A')
    return c

def main():
    for name, col in FITA.items():
        banca_toldo(col).finish(outline=2, path=None)
        t = banca_toldo(col)
        save_rots(t, f'Props/Banca/Banca_Toldo_{name}')
    save_rots(banca_base(), 'Props/Banca/Banca')
    save_rots(balcao(), 'Props/Balcao/Balcao')
    chafariz().finish(shade=SHADE, path=P('Props/Chafariz.png'))
    pelourinho().finish(shade=SHADE, path=P('Props/Pelourinho.png'))
    cruzeiro().finish(shade=SHADE, path=P('Props/Cruzeiro.png'))
    poco().finish(shade=SHADE, path=P('Props/Poco.png'))
    save_rots(talhas(), 'Props/Talhas/Talhas')
    save_rots(forno(), 'Props/Forno/Forno')
    bigorna().finish(shade=SHADE, path=P('Props/Bigorna.png'))
    save_rots(estendal(), 'Props/Estendal/Estendal')
    save_rots(cortica(), 'Props/Cortica/Cortica_Pilha')
    carroca_feno()
    save_rots(barco(), 'Props/Barco/Barco')
    save_rots(rede(), 'Props/Rede/Rede')
    if REVIEW: review()

def review():
    """A、B 两组预览：草地底色上摆出来，2 倍。"""
    os.makedirs(REVIEW, exist_ok=True)
    W, H = 12 * G, 4 * G
    bg = Image.new('RGBA', (W, H), hexc('#8A8460'))
    def put(path, x, y):
        im = Image.open(os.path.join(OUT, path)).convert('RGBA'); bg.alpha_composite(im, (int(x), int(y)))
    x = 0
    for i, name in enumerate(['Vermelha', 'Azul', 'Amarela']):
        put('Props/Banca/Banca_south.png', x, 0)
        t = Image.open(os.path.join(OUT, f'Props/Banca/Banca_Toldo_{name}_south.png')).convert('RGBA')
        t.putalpha(t.getchannel('A').point(lambda v: int(v * .85))); bg.alpha_composite(t, (x, 0)); x += 3 * G
    put('Props/Balcao/Balcao_south.png', x, 0)
    put('Props/Chafariz.png', 0, G)
    put('Props/Pelourinho.png', 3 * G + 20, 2 * G); put('Props/Cruzeiro.png', 4 * G + 20, 2 * G)
    put('Props/Poco.png', 5 * G + 40, 2 * G)
    x = 7 * G + 40
    for name in ['Verde', 'Rosa', 'Lilas']:
        put('Props/Banca/Banca_south.png', x, G)
        t = Image.open(os.path.join(OUT, f'Props/Banca/Banca_Toldo_{name}_south.png')).convert('RGBA')
        t = t.resize((t.width * 2 // 3, t.height * 2 // 3)); t.putalpha(t.getchannel('A').point(lambda v: int(v * .85)))
        bg.alpha_composite(t, (x, G + 2 * G // 3)); x += 2 * G // 1
    bg.save(os.path.join(REVIEW, '第六批_AB组预览.png'))
    # C、D 组也出一张
    bg2 = Image.new('RGBA', (14 * G, 4 * G), hexc('#8A8460'))
    def put2(path, x, y):
        im = Image.open(os.path.join(OUT, path)).convert('RGBA'); bg2.alpha_composite(im, (int(x), int(y)))
    put2('Props/Talhas/Talhas_south.png', 0, 0); put2('Props/Forno/Forno_south.png', 2 * G, 0); put2('Props/Bigorna.png', 4 * G, G // 2)
    put2('Props/Estendal/Estendal_south.png', 5 * G, -G // 2); put2('Props/Cortica/Cortica_Pilha_south.png', 8 * G, 0)
    put2('Props/Carroca_Feno.png', 10 * G, 0); put2('Props/Rede/Rede_south.png', 0, 2 * G); put2('Props/Barco/Barco_east.png', 2 * G, 0)
    bg2.save(os.path.join(REVIEW, '第六批_CD组预览.png'))

if __name__ == '__main__':
    main()
