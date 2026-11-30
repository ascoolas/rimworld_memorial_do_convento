"""美术验收意见第 1 轮的修改（/mnt/project-files/art/验收_第三四批.md）。在 gen_batch2/3*/4 之后运行，覆盖对应贴图。
运行：python3 gen_rev1.py <Textures/MemorialDirector 目录> [预览输出目录]"""
import sys, os, math, random
from artkit import Canvas, rot, hexc
from PIL import Image, ImageDraw, ImageChops

OUT = sys.argv[1]
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

TAR = ('#141416', '#26262C', '#44444E'); VIME = ('#6E5428', '#A8884A', '#D2B474')
CHAPA = ('#3A3A40', '#62626C', '#9696A0'); AMBER = ('#8A4E0E', '#D88A1E', '#F6C25A')
DRY = ('#4A3A28', '#7A6448', '#9E8868'); LEAF = ('#2E4A28', '#4E7A3A', '#7AA05A')
BERRY = ('#1E1028', '#3A1E44', '#F0E0E8'); WOOD = ('#3E2A1C', '#5A3E28', '#7A5A3A')
GOLD = ('#7A5A1E', '#C09A3A', '#F0D278'); LINEN = ('#B8B4A8', '#E0DCD0', '#F6F4EC')
W = '#FFFFFF'; WG = '#C8C8D0'; WD = '#9A9AA4'
C = 640
def cell(dx, dz): return (C + dx * 128, C - dz * 128)
def half_width(z):
    t = min(1, max(0, (3.0 - z) / 6.5))
    return 1.45 * math.sin(math.pi * (0.12 + 0.8 * t)) ** 0.7

# ---------- 1. 意志密云：不对称积云团，下沿略平，中心深一档，无圆点 ----------
def cloud(size, light=WG, dark=WD):
    c = Canvas(size, size); s = size / 128
    puffs = [(40, 74, 22), (60, 60, 26), (84, 66, 22), (100, 80, 16), (26, 86, 14), (72, 46, 16), (50, 44, 13), (66, 84, 22)]
    for x, y, r in puffs: c.ell(((x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s), light)
    c.erase_rect((0, 96 * s, size, size))                                    # 下沿削平
    for x, y, r in ((58, 70, 16), (76, 72, 12), (46, 78, 10)): c.ell(((x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s), dark)
    return c

cloud(128).finish(path=P('Flecks', 'Vontade.png'))
cloud(128, '#2A2430', '#1A1620').finish(outline=0, path=P('Props', 'Passarola', 'Esfera_Nuvem.png'))   # 琥珀里的一团暗影
cloud(128, '#2A2430', '#1A1620').finish(outline=0, path=P('Props', 'Frasco', 'Frasco_Nuvem.png'))

# ---------- 2. 大鸟顶棚：网格 0.5 格、2px 铁灰，外框 3px ----------
def teto(burnt=False):
    c = Canvas(1280, 1280)
    x0, y0 = cell(-1.25, 2.4); x1, y1 = cell(1.25, -1.9)
    layer = Image.new('L', c.img.size, 0); d = ImageDraw.Draw(layer)
    step = 64
    for k in range(-30, 31):
        d.line([((x0 + k * step) * 2, y0 * 2), ((x0 + k * step + (y1 - y0)) * 2, y1 * 2)], fill=255, width=4)
        d.line([((x1 - k * step) * 2, y0 * 2), ((x1 - k * step - (y1 - y0)) * 2, y1 * 2)], fill=255, width=4)
    mask = Image.new('L', layer.size, 0); ImageDraw.Draw(mask).rounded_rectangle([x0 * 2, y0 * 2, x1 * 2, y1 * 2], radius=120, fill=255)
    if burnt: ImageDraw.Draw(mask).polygon([(x1 * 2, y0 * 2), (x1 * 2, (y0 + 360) * 2), ((x1 - 260) * 2, y0 * 2)], fill=0)
    col = Image.new('RGBA', layer.size, hexc(CHAPA[1])); col.putalpha(ImageChops.multiply(layer, mask))
    c.img = Image.alpha_composite(c.img, col); c.d = ImageDraw.Draw(c.img)
    c.d.rounded_rectangle([x0 * 2, y0 * 2, x1 * 2, y1 * 2], radius=120, outline=hexc(CHAPA[0]), width=6)
    for k in range(10):
        x = x0 + 50 + (k % 5) * ((x1 - x0 - 100) / 4); y = y0 + 90 + (k // 5) * ((y1 - y0) - 180)
        if burnt and x > x1 - 200 and y < y0 + 300: continue
        c.line([(x, y - 22), (x, y)], CHAPA[1], 2); c.ell((x - 13, y - 4, x + 13, y + 22), AMBER[1]); c.ell((x - 8, y, x - 1, y + 7), AMBER[2])
    if burnt: c.line([(x1 - 40, y0 + 380), (x1 - 300, y0 + 20)], '#2A2220', 14)
    c.finish(outline=0, path=P('Props', 'Passarola', 'Passarola_Teto' + ('_Queimado' if burnt else '') + '.png'))

teto(); teto(True)

# ---------- 3. 张开的黑帆：梯形帆布，四角拉绳，横向缝线，边缘鼓起 ----------
def vela_aberta():
    c = Canvas(1280, 1280)
    mx, my = cell(0, 1.0)
    tl, tr = cell(-1.15, 2.5), cell(1.15, 2.5)
    bl, br = cell(-1.55, -2.0), cell(1.55, -2.0)
    def bulge(p, q, amp, n=16):
        pts = []
        for i in range(n + 1):
            t = i / n; x = p[0] + (q[0] - p[0]) * t; y = p[1] + (q[1] - p[1]) * t
            nx, ny = -(q[1] - p[1]), (q[0] - p[0]); L = math.hypot(nx, ny)
            off = amp * math.sin(math.pi * t) + 6 * math.sin(t * 18)
            pts.append((x + nx / L * off, y + ny / L * off))
        return pts
    shape = bulge(tl, tr, 26) + bulge(tr, br, 34)[1:] + bulge(br, bl, 26)[1:] + bulge(bl, tl, 34)[1:]
    c.poly(shape, TAR[1])
    for k in range(1, 5):                                            # 横向缝线（亮一档）
        t = k / 5
        a = (tl[0] + (bl[0] - tl[0]) * t, tl[1] + (bl[1] - tl[1]) * t); b = (tr[0] + (br[0] - tr[0]) * t, tr[1] + (br[1] - tr[1]) * t)
        mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 18)
        c.line([a, mid, b], TAR[2], 4)
    random.seed(5)
    for _ in range(7):                                               # 沥青反光块
        x, y = random.uniform(tl[0] + 60, tr[0] - 140), random.uniform(tl[1] + 60, bl[1] - 90)
        c.poly([(x, y), (x + random.randint(40, 80), y + random.randint(-8, 8)), (x + random.randint(30, 60), y + random.randint(16, 30))], TAR[2])
    img = c.finish()
    r = Canvas(1280, 1280)                                           # 四角拉绳（浅色细线，不描边）
    for p, q in ((tl, cell(-1.3, 2.9)), (tr, cell(1.3, 2.9)), (bl, cell(-1.7, -2.5)), (br, cell(1.7, -2.5))):
        r.line([p, q], '#C9B592', 2)
    r.line([tl, (mx, my)], '#C9B592', 2); r.line([tr, (mx, my)], '#C9B592', 2)
    r.ell((mx - 18, my - 18, mx + 18, my + 18), WOOD[0])
    Image.alpha_composite(img, r.finish(outline=0)).save(P('Props', 'Passarola', 'Passarola_Vela_Aberta.png'))

vela_aberta()

# ---------- 4. 伪装：成簇的枝叶团，盖到两翼根部，像一座灌木丘 ----------
def blob(c, x, y, r, cols, seed):
    rnd = random.Random(seed)
    for k in range(9):
        a = rnd.uniform(0, math.pi * 2); d = rnd.uniform(0, r * 0.55); rr = r * rnd.uniform(0.35, 0.6)
        px, py = x + d * math.cos(a), y + d * 0.8 * math.sin(a)
        c.ell((px - rr, py - rr * 0.85, px + rr, py + rr * 0.85), cols[1] if k % 3 else cols[0])
    for k in range(5):                                                # 亮一档的叶尖
        a = rnd.uniform(0, math.pi * 2); px, py = x + r * 0.5 * math.cos(a), y + r * 0.4 * math.sin(a)
        c.ell((px - r * 0.18, py - r * 0.12, px + r * 0.18, py + r * 0.12), cols[2])

def dry_blob(c, x, y, r, rnd):
    """干瘪稀疏的叶团：锯齿轮廓的碎片，彼此留缝。"""
    for k in range(rnd.randint(3, 5)):
        a = rnd.uniform(0, math.pi * 2); d = rnd.uniform(0.2, 0.7) * r
        px, py = x + d * math.cos(a), y + d * 0.8 * math.sin(a); rr = r * rnd.uniform(0.25, 0.42)
        n = rnd.randint(9, 13)
        pts = [(px + rr * (1 if i % 2 == 0 else rnd.uniform(0.45, 0.7)) * math.cos(2 * math.pi * i / n + rnd.uniform(-0.15, 0.15)),
                py + rr * 0.8 * (1 if i % 2 == 0 else rnd.uniform(0.45, 0.7)) * math.sin(2 * math.pi * i / n)) for i in range(n)]
        c.poly(pts, DRY[1] if k % 2 else DRY[2])
        c.line([(px - rr * 0.5, py), (px + rr * 0.5, py + rr * 0.1)], DRY[0], 3)      # 卷曲的叶脉

def camuflagem(kind):
    c = Canvas(1280, 1280)
    cols = DRY if kind == 'Seca' else LEAF
    rnd = random.Random(23)
    centers = [(-0.6, 2.2), (0.6, 2.0), (0, 1.0), (-1.1, 0.6), (1.1, 0.4), (-0.4, -0.4), (0.7, -0.8), (-1.0, -1.6), (0.9, -2.0), (0, -2.7), (-1.9, 0.0), (1.9, -0.2)]
    for i, (dx, dz) in enumerate(centers):                           # 先伸出弯曲的枝梢（被叶团压住）
        x, y = cell(dx, dz)
        for k in range(3):
            a = rnd.uniform(0, math.pi * 2); L = rnd.uniform(90, 150)
            pts = [(x + L * t * math.cos(a + 0.5 * t), y + L * t * math.sin(a + 0.5 * t)) for t in (0, 0.4, 0.8, 1.0)]
            c.line(pts, DRY[0] if kind == 'Seca' else '#4A3A28', 5)
            if kind == 'Seca':                                       # 枯枝多伸细杈
                ex, ey = pts[-1]; mx, my = pts[1]
                for b in (-0.7, 0.7):
                    c.line([(mx, my), (mx + 40 * math.cos(a + b), my + 40 * math.sin(a + b))], DRY[0], 3)
                c.line([(ex, ey), (ex + 30 * math.cos(a + 0.4), ey + 30 * math.sin(a + 0.4))], DRY[0], 2)
    for i, (dx, dz) in enumerate(centers):
        x, y = cell(dx, dz)
        if kind == 'Seca': dry_blob(c, x, y, rnd.uniform(60, 90), rnd)
        else: blob(c, x, y, rnd.uniform(64, 96), cols, i)
    if kind != 'Seca':                                                            # 黑莓三五成串挂在叶团边上，几朵小白花
        for dx, dz in ((-1.5, 0.9), (1.4, -0.6), (-0.7, -2.1), (0.6, 2.6), (1.2, -2.4)):
            x, y = cell(dx, dz)
            for k in range(rnd.randint(3, 5)):
                bx, by = x + rnd.randint(-22, 22), y + rnd.randint(-16, 16); c.ell((bx - 8, by - 8, bx + 8, by + 8), BERRY[1])
        for _ in range(8):
            x, y = cell(rnd.uniform(-1.8, 1.8), rnd.uniform(-2.8, 2.6)); c.ell((x - 6, y - 6, x + 6, y + 6), BERRY[2])
    img = c.finish(outline=2)
    img.save(P('Props', 'Passarola', f'Passarola_Camuflagem_{kind}.png'))
    if kind == 'Verde': img.save(P('Props', 'Passarola', 'Passarola_Camuflagem_Ninho.png'))

camuflagem('Seca'); camuflagem('Verde')

# ---------- 5. 祈祷：两只手掌侧面合拢 ----------
c = Canvas(128, 128)
c.poly([(62, 14), (52, 22), (44, 50), (44, 88), (62, 92)], W)
c.poly([(66, 14), (76, 22), (84, 50), (84, 88), (66, 92)], WG)
c.line([(64, 16), (64, 90)], WD, 3)
c.ell((38, 58, 50, 74), W); c.ell((78, 58, 90, 74), WG)                     # 拇指
c.rect((38, 90, 90, 106), W, r=4); c.line([(40, 98), (88, 98)], WD, 2)      # 袖口
c.finish(path=P('Flecks', 'Prece.png'))

# ---------- 6. 怒：漫画式十字青筋，四段粗弧朝内弯、中心几乎相碰 ----------
c = Canvas(128, 128)
for ang in (45, 135, 225, 315):
    a = math.radians(ang); cx, cy = 64 + 30 * math.cos(a), 64 + 30 * math.sin(a)
    c.arc((cx - 24, cy - 24, cx + 24, cy + 24), ang + 180 - 70, ang + 180 + 70, W, 12)
c.finish(path=P('Flecks', 'Ira.png'))

# ---------- 7. 大键琴开盖：盖子铰在直边上，画在直边外侧；风景降饱和 ----------
def cravo(opened, lacquer, name):
    c = Canvas(384, 384)
    curve = [(254 - 104 * (1 - math.cos(t * math.pi / 2)), 230 - 200 * math.sin(t * math.pi / 2)) for t in [k / 12 for k in range(13)]]
    body = [(130, 352), (254, 352)] + curve + [(136, 30), (130, 40)]
    if opened:   # 盖子：从直边（x=130）向左掀开，形状是琴身的镜像，压扁
        lid = [(130, 352), (130, 40), (124, 30)] + [(130 - (x - 130) * 0.8, y) for x, y in reversed(curve)] + [(30, 352)]
        c.poly(lid, lacquer)
        inner = [(124, 340), (124, 48)] + [(126 - (x - 130) * 0.8 + 10, y + 10) for x, y in reversed(curve[2:])] + [(40, 340)]
        c.poly(inner, '#A8BCC8')
        c.poly([(40, 250), (70, 200), (100, 230), (124, 210), (124, 340), (40, 340)], '#6E8A5E')
        c.poly([(40, 300), (80, 260), (124, 290), (124, 340), (40, 340)], '#556E4A')
        c.ell((60, 120, 96, 136), '#E8ECEE')
    c.poly(body, lacquer); c.line(body + [body[0]], GOLD[1], 4)
    for x, y in ((140, 350), (244, 350), (150, 60)): c.rect((x - 6, y - 6, x + 6, y + 6), '#2A1C12')
    c.rect((136, 316, 248, 346), '#D8C08A')
    for x in range(140, 248, 8): c.line([(x, 318), (x, 344)], '#8E7A50', 1)
    for x in range(144, 244, 16): c.rect((x, 318, x + 5, 332), '#1A1414')
    if opened:
        inner = [(140, 306), (244, 306)] + [(x - 10 * (x > 150), y + 8) for x, y in curve[:-1]] + [(140, 52)]
        c.poly(inner, '#C9A06A')
        for k in range(11): c.line([(146 + k * 8, 300), (146 + k * 3, 60 + k * 14)], '#E8ECF0', 1)
    img = c.finish()
    img.save(P('Props', 'Cravo', f'{name}_north.png'))
    img.rotate(-90).save(P('Props', 'Cravo', f'{name}_east.png'))
    img.rotate(180).save(P('Props', 'Cravo', f'{name}_south.png'))
    img.rotate(90).save(P('Props', 'Cravo', f'{name}_west.png'))

for lac, suf in (('#2E4A38', ''), ('#7A1E28', '_Vermelho')):
    cravo(True, lac, 'Cravo' + suf + '_Aberto')

# ---------- 8. 耶西之树：主干粗、卷曲枝多、10 个花冠里有人像，树顶圣母抱圣子 ----------
def jesse():
    c = Canvas(640, 896)
    rnd = random.Random(12)
    trunk = [(320, 896), (296, 780), (348, 660), (292, 540), (344, 420), (300, 300), (322, 180)]
    c.line(trunk, GOLD[0], 40); c.line(trunk, GOLD[1], 30); c.line([(x - 8, y) for x, y in trunk], GOLD[2], 8)
    crowns = [(150, 740), (490, 720), (110, 590), (530, 570), (160, 440), (480, 420), (120, 290), (520, 270), (220, 150), (420, 140)]
    for i, (x, y) in enumerate(crowns):
        tx, ty = min(trunk, key=lambda p: abs(p[1] - y - 40))
        mx = (x + tx) / 2
        branch = [(tx, ty), (mx, (y + ty) / 2 - 50), (x + (20 if x < 320 else -20), y + 30), (x, y)]
        c.line(branch, GOLD[1], 14)
        for k in range(3):                                            # 卷曲小枝 + 叶
            t = 0.3 + 0.2 * k; bx = tx + (x - tx) * t; by = ty + (y - ty) * t - 30
            d = -1 if x < 320 else 1
            curl = [(bx + d * 20 * math.cos(a) + d * a * 6, by - 30 + 20 * math.sin(a)) for a in [j * 0.6 for j in range(9)]]
            c.line([(bx, by)] + curl, GOLD[1], 6)
            c.ell((bx - 16, by - 10, bx + 16, by + 10), '#7A7A2E'); c.ell((bx + d * 18 - 12, by - 26, bx + d * 18 + 12, by - 12), '#8E8E3A')
    for i, (x, y) in enumerate(crowns):                                # 花冠 + 小人像
        c.ell((x - 50, y - 50, x + 50, y + 50), GOLD[1]); c.ell((x - 42, y - 42, x + 42, y + 42), '#E8D9A8')
        for k in range(8):
            a = math.radians(k * 45); px, py = x + 50 * math.cos(a), y + 50 * math.sin(a); c.ell((px - 9, py - 9, px + 9, py + 9), GOLD[1])
        c.ell((x - 13, y - 26, x + 13, y), LINEN[2]); c.poly([(x - 26, y + 34), (x + 26, y + 34), (x + 16, y - 2), (x - 16, y - 2)], LINEN[2])
        if i % 2 == 0: c.poly([(x - 13, y - 26), (x - 13, y - 40), (x - 6, y - 31), (x, y - 42), (x + 6, y - 31), (x + 13, y - 40), (x + 13, y - 26)], GOLD[1])
        else: c.arc((x - 18, y - 44, x + 18, y - 26), 180, 360, '#F8E070', 4)
    x, y = 320, 96
    c.ell((x - 84, y - 84, x + 84, y + 84), GOLD[1]); c.ell((x - 74, y - 74, x + 74, y + 74), '#E8D9A8')
    c.ell((x - 18, y - 46, x + 18, y - 10), LINEN[2]); c.poly([(x - 40, y + 60), (x + 40, y + 60), (x + 20, y - 12), (x - 20, y - 12)], '#3A4E82')
    c.ell((x + 2, y + 2, x + 30, y + 30), LINEN[2]); c.ell((x + 8, y - 8, x + 24, y + 8), '#E0B490')
    c.arc((x - 26, y - 60, x + 26, y - 38), 180, 360, '#F8E070', 5)
    c.finish(path=P('Props', 'JesseTree.png'))

jesse()

# ---------- 9. 断手：握拳 ----------
def mao():
    c = Canvas(128, 128)
    SK = ('#9A7050', '#C2946D', '#D8B08A'); BLOOD = ('#4A0E0E', '#8A1E1E'); BONE = '#E6DCC8'
    cy = 64
    c.poly([(14, cy - 12), (46, cy - 14), (46, cy + 14), (14, cy + 12)], SK[1])
    c.ell((6, cy - 13, 22, cy + 13), BLOOD[1]); c.ell((11, cy - 4, 17, cy + 4), BONE)
    c.rect((40, cy - 26, 96, cy + 22), SK[1], r=18)                         # 拳头整块
    for i in range(4):                                                      # 弯进去的四指：前沿四个指节鼓包 + 指缝
        y = cy - 22 + i * 11
        c.ell((84, y, 104, y + 12), SK[1]); c.ell((88, y + 2, 98, y + 6), SK[2])
        c.line([(78, y + 11), (100, y + 11)], SK[0], 2)
    c.poly([(48, cy + 12), (80, cy + 8), (92, cy + 18), (56, cy + 24)], SK[2])  # 拇指横压在指头外面
    c.line([(56, cy + 20), (90, cy + 16)], SK[0], 2)
    c.finish(rotate=40, path=P('Weapons', 'MaoEsquerda.png'))

mao()

# ---------- 10. 西瓜：深绿底 + 几道竖向浅绿波纹条 ----------
def melon(c, x, y, r=34):
    c.ell((x - r, y - r * 0.8, x + r, y + r * 0.8), '#244A22')
    for k in (-0.6, -0.3, 0.0, 0.3, 0.6):
        xs = x + k * r; h = r * 0.78 * math.sqrt(max(0, 1 - k * k))
        pts = [(xs + 3 * math.sin(j * 1.3), y - h + j * h / 4) for j in range(9)]
        c.line(pts, '#7AA05A', max(3, int(r / 7)))
    c.ell((x - r * 0.6, y - r * 0.6, x - r * 0.2, y - r * 0.35), '#3E6A34')

cc = Canvas(128, 128); melon(cc, 64, 70, 36); cc.finish(path=P('Props', 'Melancia', 'Melancia_a.png'))
cc = Canvas(128, 128)
for x, y in [(42, 58), (86, 62), (64, 86)]: melon(cc, x, y, 26)
cc.finish(path=P('Props', 'Melancia', 'Melancia_b.png'))
cc = Canvas(128, 128)
for x, y in [(48, 62), (80, 62), (64, 42), (34, 84), (64, 90), (94, 84)]: melon(cc, x, y, 22)
cc.finish(path=P('Props', 'Melancia', 'Melancia_c.png'))

# ---------- 11. 牛轭：改成俯视（横梁 + 两个套在牛颈上的椭圆颈圈），朝向由导演整体旋转 ----------
def canga(painted):
    c = Canvas(256, 128)
    for x in (64, 192):
        c.ell((x - 30, 50, x + 30, 92), '#5A3E28'); c.ell((x - 20, 58, x + 20, 84), (0, 0, 0, 0))
    for x in (64, 192): c.erase([(x - 19, 59), (x + 19, 59), (x + 19, 83), (x - 19, 83)])
    c.rect((10, 52, 246, 70), WOOD[2], r=8); c.rect((10, 52, 246, 58), '#9A7A58', r=4)
    if painted:
        cols = ('#A82A22', '#3E6A3A', '#F6F4EC')
        for k, x in enumerate(range(24, 236, 16)): c.ell((x - 5, 58, x + 5, 66), cols[k % 3])
    c.finish(path=P('Props', 'Canga', 'Canga' + ('_Pintada' if painted else '') + '.png'))

canga(False); canga(True)

# ---------- 12. 英国船：船头收尖，三根桅的横桁 + 收拢的白帆 ----------
def navio():
    c = Canvas(1536, 1536)
    y0, y1 = 520, 1016; cy = (y0 + y1) / 2
    hull = [(120, y0), (1300, y0), (1500, cy), (1300, y1), (120, y1), (60, y1 - 60), (60, y0 + 60)]
    c.poly(hull, '#1A1A1E')
    c.poly([(140, y1 - 70), (1290, y1 - 70), (1330, y1 - 40), (140, y1 - 40)], '#B08A3A')
    for row in (y1 - 120, y1 - 20):
        for x in range(180, 1260, 110): c.rect((x, row, x + 40, row + 20), '#0A0A0C')
    c.poly([(150, y0 + 40), (1290, y0 + 40), (1430, cy), (1290, y1 - 140), (150, y1 - 140)], '#5A4030')
    for y in range(y0 + 60, y1 - 140, 40): c.line([(160, y), (1280, y)], '#4A3426', 2)
    c.line([(1480, cy), (1536, cy - 20)], '#2A2018', 8)                  # 船首斜桅
    for x in (420, 820, 1160):
        c.line([(x, y0 - 40), (x, y1 + 20)], '#2A2018', 10)               # 横桁（俯视是一条横跨船宽的线）
        c.rect((x - 22, y0 - 30, x + 22, y1 + 10), LINEN[2], r=20); c.line([(x, y0 - 30), (x, y1 + 10)], LINEN[0], 3)
        c.ell((x - 20, cy - 20, x + 20, cy + 20), '#2A2018')
    c.rect((60, 600, 140, 660), '#C0392B'); c.rect((60, 600, 92, 625), '#E8ECF0')
    c.finish(path=P('Props', 'Navio_east.png'))

navio()

# ---------- 预览：大鸟合成（给美术看 1–4） ----------
if len(sys.argv) > 2:
    d = P('Props', 'Passarola', '')
    def comp(casco, vela, camo=None, head='Passarola_Cabeca', esfera=False):
        b = Image.new('RGBA', (1280, 1280), (120, 140, 100, 255))
        sh = Image.open(d + 'Passarola_Sombra.png').convert('RGBA'); sh.putalpha(sh.getchannel('A').point(lambda v: int(v * 0.35))); b.alpha_composite(sh, (40, 40))
        for side, x in (('L', C - 2.25 * 128 - 128), ('R', C + 2.25 * 128 - 128)):
            b.alpha_composite(Image.open(d + f'Passarola_Asa_{side}.png').convert('RGBA'), (int(x), C - 256))
        b.alpha_composite(Image.open(d + f'Passarola_Casco_{casco}.png').convert('RGBA'))
        if esfera:
            n = Image.open(d + 'Esfera_Nuvem.png').convert('RGBA').resize((96, 96)); n.putalpha(n.getchannel('A').point(lambda v: int(v * 0.8)))
            for dx in (-1, 1): b.alpha_composite(n, (C + dx * 128 - 48, C - 48))
        b.alpha_composite(Image.open(d + head + '.png').convert('RGBA'), (C - 128, int(C - 3.75 * 128 - 128)))
        t = Image.open(d + 'Passarola_Teto.png').convert('RGBA'); t.putalpha(t.getchannel('A').point(lambda v: int(v * 0.7))); b.alpha_composite(t)
        v = Image.open(d + f'Passarola_Vela_{vela}.png').convert('RGBA'); v.putalpha(v.getchannel('A').point(lambda x: int(x * 0.55))); b.alpha_composite(v)
        if camo: b.alpha_composite(Image.open(d + f'Passarola_Camuflagem_{camo}.png').convert('RGBA'))
        return b.resize((640, 640), Image.LANCZOS)
    M = Image.new('RGBA', (1920, 1280), (0, 0, 0, 255))
    M.paste(comp('Completa', 'Recolhida', esfera=True), (0, 0)); M.paste(comp('Completa', 'Aberta'), (640, 0))
    M.paste(comp('Podre', 'Aberta', 'Seca'), (1280, 0)); M.paste(comp('Podre', 'Aberta', 'Verde', 'Passarola_Cabeca_Ninho'), (0, 640))
    cl = Image.new('RGBA', (640, 640), (120, 140, 100, 255))
    v = Image.open(os.path.join(OUT, 'Flecks', 'Vontade.png')).convert('RGBA')
    tint = Image.new('RGBA', v.size, (70, 58, 82, 255)); tint.putalpha(v.getchannel('A')); vv = ImageChops.multiply(v, tint); vv.putalpha(v.getchannel('A'))
    cl.alpha_composite(vv.resize((256, 256)), (40, 40)); cl.alpha_composite(v.resize((256, 256)), (340, 40))
    f = Image.open(os.path.join(OUT, 'Props', 'Frasco', 'Frasco_Aberto.png')).convert('RGBA').resize((256, 256)); fn = Image.open(os.path.join(OUT, 'Props', 'Frasco', 'Frasco_Nuvem.png')).convert('RGBA').resize((110, 110))
    cl.alpha_composite(f, (190, 340)); cl.alpha_composite(fn, (263, 430))
    M.paste(cl, (640, 640))
    M.save(os.path.join(sys.argv[2], '第三四批_修改后_1-4预览.png'))
print('done')
