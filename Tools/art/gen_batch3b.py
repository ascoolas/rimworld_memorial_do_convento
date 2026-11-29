"""第三批 B 组（E01 主场景道具）贴图。规格：/mnt/project-files/art/贴图规格_第三批_E01其余.md
运行：python3 gen_batch3b.py <Textures/MemorialDirector 目录>"""
import sys, os, math, random
from artkit import Canvas, rot, hexc
from PIL import Image, ImageOps

OUT = sys.argv[1]
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

GOLD = ('#7A5A1E', '#C09A3A', '#F0D278'); SILVER = ('#6E7078', '#B4B8C0', '#E8ECF0')
CRIMSON = ('#4A1018', '#7A1E28', '#A8343E'); BLACK = ('#141416', '#24242A', '#3A3A42')
LINEN = ('#B8B4A8', '#E0DCD0', '#F6F4EC'); WALNUT = ('#2A1C12', '#3E2A1C', '#5A3E28')
TAR = ('#2A2018', '#4A3626', '#6A5038'); CANVAS_ = ('#A89A7A', '#D2C6A4', '#ECE2C6')
TOY = ('#B8AC94', '#E6DCC8', '#F4EEE0'); IRON = ('#2E2E34', '#4A4A52', '#6E6E78')
FRIAR = ('#4A3220', '#6B4A2B', '#8A6440'); SKIN = ('#B88A6A', '#E0B490', '#F0CCAA')
LEAF = '#7A7A2E'; FLAME = '#F0B040'
FITA = {'Rosa': '#F4A6C0', 'Verde': '#3BA55C', 'Amarelo': '#E8C547', 'Lilas': '#B79FD8', 'Vermelho': '#C0392B', 'Azul': '#6EC1E4'}

def variants(img, folder, name, mirror_west=True):
    """存 _north 原图，另存 _east/_south/_west（旋转），给 {rot} 用。原图朝北（船头朝上）。"""
    img.save(P('Props', folder, f'{name}_north.png'))
    img.rotate(-90, expand=True).save(P('Props', folder, f'{name}_east.png'))
    img.rotate(180, expand=True).save(P('Props', folder, f'{name}_south.png'))
    img.rotate(90, expand=True).save(P('Props', folder, f'{name}_west.png'))

# ---------- B1. 大教堂模型：3×2，画布 384，正立面朝南；五个阶段 ----------
def basilica(stage):
    c = Canvas(384, 384)
    x0, x1, yb = 40, 344, 300           # 立面左右、底线（画面下方 = 南）
    # 地板平面（所有阶段都有）
    c.rect((32, 140, 352, 310), TOY[1]); c.rect((32, 140, 352, 148), TOY[2])
    for x in range(48, 352, 38): c.line([(x, 150), (x, 306)], TOY[0], 2)
    if stage == 0:
        for x in range(60, 340, 38): c.ell((x - 10, yb - 14, x + 10, yb + 2), TOY[0])
        random.seed(3)
        for _ in range(9):           # 散放的构件
            x, y = random.randint(60, 320), random.randint(170, 260)
            c.rect((x, y, x + random.randint(16, 40), y + 10), TOY[2])
    if stage >= 3:                   # 后墙和侧翼
        c.rect((44, 150, 340, 176), TOY[0]); c.rect((44, 150, 340, 158), TOY[1])
        for xs in ((24, 60), (324, 360)):
            c.rect((xs[0], 170, xs[1], 300), TOY[1]); c.rect((xs[0], 170, xs[1], 180), TOY[2])
            for y in range(196, 296, 26): c.rect((xs[0] + 8, y, xs[1] - 8, y + 12), TOY[0])
    if stage >= 1:                   # 八根巨柱
        h = 60 if stage == 1 else 120
        for k in range(8):
            x = x0 + 18 + k * 38
            c.rect((x - 8, yb - h, x + 8, yb), TOY[1]); c.rect((x - 8, yb - h, x - 3, yb), TOY[2])
            c.rect((x - 11, yb - 6, x + 11, yb), TOY[0])
    if stage >= 2:                   # 门楣 + 铭文条 + 山花 + 圣像台座
        c.rect((x0, yb - 148, x1, yb - 118), TOY[1]); c.rect((x0, yb - 148, x1, yb - 142), TOY[2])
        c.rect((x0 + 20, yb - 140, x1 - 20, yb - 126), TOY[2])                  # 铭文条
        for k in range(12):
            x = x0 + 34 + k * 20
            if k == 6:
                c.line([(x - 5, yb - 138), (x, yb - 128), (x + 5, yb - 138)], GOLD[2], 3)   # 金色 V
            else:
                c.line([(x, yb - 138), (x, yb - 128)], TOY[0], 2)
        c.poly([(150, yb - 148), (234, yb - 148), (192, yb - 182)], TOY[1])     # 山花
        c.poly([(162, yb - 152), (222, yb - 152), (192, yb - 172)], TOY[0])
        for k in range(8):                                                       # 空台座
            x = x0 + 18 + k * 38
            c.rect((x - 7, yb - 160, x + 7, yb - 148), TOY[0])
        for x in (x0 + 2, x1 - 10):                                              # 铜合页（笑点）
            for y in (yb - 100, yb - 40):
                c.rect((x, y, x + 8, y + 14), GOLD[1]); c.ell((x + 2, y + 5, x + 6, y + 9), GOLD[0])
        c.rect((176, yb - 60, 208, yb), WALNUT[1])                               # 中门
    if stage >= 4:                   # 侧翼顶端的钟楼底座（仍无穹顶）
        for xs in ((24, 60), (324, 360)):
            c.rect((xs[0] + 4, 150, xs[1] - 4, 172), TOY[2])
    c.finish(path=P('Props', 'BasilicaModel', f'BasilicaModel_{stage}.png'))

for s in range(5): basilica(s)

# ---------- B2. 木箱 ----------
def chest(open_):
    c = Canvas(256, 256)
    bx = (16, 84, 240, 196)
    if open_:
        c.rect((16, 30, 240, 92), WALNUT[2]); c.rect((22, 36, 234, 86), WALNUT[1])   # 竖起的盖子
    c.rect(bx, WALNUT[1]); c.rect((16, 84, 240, 94), WALNUT[2])
    if open_:
        c.rect((26, 96, 230, 186), CRIMSON[0])
        random.seed(5)
        for _ in range(14):                                                           # 天鹅绒包
            x, y = random.randint(32, 200), random.randint(100, 160)
            c.rect((x, y, x + 30, y + 24), CRIMSON[1], r=6); c.line([(x + 4, y + 6), (x + 24, y + 8)], CRIMSON[2], 2)
        for x, y in ((70, 112), (150, 140), (196, 108)):                              # 露出白色石头尖角
            c.poly([(x, y), (x + 10, y - 12), (x + 16, y)], TOY[2])
    for x in (16, 228):                                                               # 铜角
        for y in (84, 184):
            c.rect((x, y, x + 12, y + 12), GOLD[1])
    if not open_:
        c.rect((120, 84, 136, 104), GOLD[1]); c.ell((124, 92, 132, 100), GOLD[0])     # 锁扣
        c.line([(20, 140), (236, 140)], WALNUT[0], 2)
    c.finish(path=P('Props', 'VelvetChest', 'VelvetChest_' + ('Aberto' if open_ else 'Fechado') + '.png'))

chest(False); chest(True)

def cupola_chest():
    c = Canvas(256, 256)
    c.rect((14, 70, 242, 240), WALNUT[1])
    c.ell((14, 20, 242, 120), WALNUT[2])                                              # 拱形盖
    c.rect((14, 70, 242, 82), WALNUT[2])
    c.arc((30, 30, 226, 110), 200, 340, '#7A5A40', 4)                                  # 高光
    for x in (14, 230):
        for y in (70, 228): c.rect((x, y, x + 12, y + 12), GOLD[1])
    c.rect((118, 70, 138, 96), GOLD[1])
    for y in (120, 180): c.line([(18, y), (238, y)], WALNUT[0], 2)
    c.finish(path=P('Props', 'CupolaChest.png'))

cupola_chest()

def veludo():
    c = Canvas(128, 128)
    c.rect((26, 34, 102, 98), CRIMSON[1], r=12); c.rect((26, 34, 102, 46), CRIMSON[2], r=8)
    c.line([(64, 34), (64, 98)], GOLD[1], 4); c.line([(26, 66), (102, 66)], GOLD[1], 4)
    c.line([(64, 66), (50, 50)], GOLD[2], 3); c.line([(64, 66), (80, 52)], GOLD[2], 3)
    c.finish(path=P('Props', 'Veludo_Pacote.png'))

veludo()

# ---------- B3. 荷兰御床：512 画布（4×4），床 3×4 居中，床头朝北；三层 ----------
def royal_bed():
    # Base：床围下摆 + 床垫 + 枕头（人物下层）
    c = Canvas(512, 512)
    bx0, by0, bx1, by1 = 64, 0, 448, 512
    c.rect((bx0, by0 + 4, bx1, by1 - 4), CRIMSON[1], r=10)                        # 垂到地的床围
    for k in range(4):                                                             # 金线卷草纹
        y = 60 + k * 120
        pts = [(bx0 + 6 + i * 6, y + 8 * math.sin(i / 3)) for i in range(64)]
        c.line(pts, GOLD[1], 2)
    c.rect((bx0 + 24, by0 + 24, bx1 - 24, by1 - 30), LINEN[1], r=8)                # 床垫
    c.rect((bx0 + 24, by0 + 24, bx1 - 24, by0 + 36), LINEN[2], r=6)
    for x in (bx0 + 60, bx0 + 200):                                                # 两个枕头
        c.rect((x, 70, x + 124, 130), LINEN[2], r=16); c.line([(x + 10, 100), (x + 114, 100)], LINEN[0], 2)
    for x, y in ((bx0, by0), (bx1 - 24, by0), (bx0, by1 - 28), (bx1 - 24, by1 - 28)):   # 包了布的床柱
        c.rect((x, y + 4, x + 24, y + 28), CRIMSON[0], r=6)
    c.finish(path=P('Props', 'RoyalBed', 'RoyalBed_Base.png'))
    # Dossel：床头华盖（只盖北侧约 1 格），金流苏
    d = Canvas(512, 512)
    d.rect((bx0 - 6, 0, bx1 + 6, 96), CRIMSON[1], r=8); d.rect((bx0 + 10, 10, bx1 - 10, 40), CRIMSON[2], r=6)
    d.rect((bx0 - 6, 0, bx1 + 6, 10), GOLD[1])
    for x in range(bx0, bx1 + 1, 12): d.line([(x, 96), (x, 112)], GOLD[1], 4)
    d.finish(path=P('Props', 'RoyalBed', 'RoyalBed_Dossel.png'))
    # 被子：平整白缎被 / 巨大羽绒被
    n = Canvas(512, 512)
    n.rect((bx0 + 20, 150, bx1 - 20, by1 - 26), LINEN[2], r=10)
    n.rect((bx0 + 20, 150, bx1 - 20, 166), GOLD[1], r=6)
    n.line([(bx0 + 40, 300), (bx1 - 40, 300)], LINEN[0], 2)
    n.finish(path=P('Props', 'RoyalBed', 'Colcha_Normal.png'))
    e = Canvas(512, 512)
    e.rect((bx0 - 8, 110, bx1 + 8, by1 - 6), LINEN[1], r=70)                       # 鼓包几乎盖满床
    for (x, y, w, h) in ((bx0 + 10, 130, 230, 200), (bx0 + 170, 160, 220, 230), (bx0 + 20, 300, 240, 190), (bx0 + 180, 330, 200, 170)):
        e.ell((x, y, x + w, y + h), LINEN[2])
        e.arc((x + 10, y + 10, x + w - 10, y + h - 6), 20, 160, LINEN[0], 2)
    e.erase([(bx0 + 150, 100), (bx0 + 234, 100), (bx0 + 226, 136), (bx0 + 158, 136)])  # 露出王后头顶
    e.finish(path=P('Props', 'RoyalBed', 'Colcha_Edredao.png'))

royal_bed()

# ---------- B4. 铃绳、告解格栅、跪凳 ----------
def bellcord(frame):
    c = Canvas(128, 256)
    ang = 0 if frame == 0 else 10
    top = (64, 0)
    pts = rot([(58, 0), (70, 0), (70, 200), (58, 200)], -ang, *top)
    c.poly(pts, CRIMSON[1])
    c.line(rot([(61, 4), (61, 196)], -ang, *top), CRIMSON[2], 2)
    tx, ty = rot([(64, 214)], -ang, *top)[0]
    c.ell((tx - 12, ty - 16, tx + 12, ty + 8), GOLD[1])
    for k in range(-2, 3): c.line([(tx + k * 4, ty + 4), (tx + k * 5, ty + 30)], GOLD[1], 3)
    c.finish(path=P('Props', 'BellCord', f'BellCord_{frame}.png'))

bellcord(0); bellcord(1)

def confessional():
    c = Canvas(256, 256)
    # 竖放（南北 2 格），两人分坐东西两侧
    c.rect((110, 4, 146, 252), WALNUT[1]); c.rect((110, 4, 118, 252), WALNUT[2])
    c.rect((104, 70, 152, 186), GOLD[1])
    c.rect((110, 76, 146, 180), WALNUT[1])
    for y in range(84, 176, 14):
        for x in (116, 130):
            c.erase_rect((x, y, x + 10, y + 9))                                    # 格子透明
    for x, y in ((40, 128), (216, 128)):                                           # 两侧跪垫
        c.rect((x - 26, y - 22, x + 26, y + 22), CRIMSON[1], r=8); c.rect((x - 26, y - 22, x + 26, y - 14), CRIMSON[2], r=6)
    c.finish(path=P('Props', 'Confessional.png'))

confessional()

def genuflexorio():
    c = Canvas(128, 128)
    c.rect((22, 20, 106, 40), WALNUT[2]); c.rect((22, 20, 106, 26), '#7A5A40')     # 扶手（北）
    c.rect((26, 40, 34, 100), WALNUT[1]); c.rect((94, 40, 102, 100), WALNUT[1])
    c.rect((24, 76, 104, 112), CRIMSON[1], r=8); c.rect((24, 76, 104, 84), CRIMSON[2], r=6)
    c.finish(path=P('Props', 'Genuflexorio.png'))

genuflexorio()

# ---------- B5. 灵柩台 1×2 ----------
def bier():
    c = Canvas(256, 256)
    c.rect((70, 8, 186, 248), BLACK[1], r=6); c.rect((70, 8, 186, 16), BLACK[2])
    c.rect((122, 60, 134, 196), LINEN[2]); c.rect((96, 100, 160, 112), LINEN[2])
    for x, y in ((56, 6), (186, 6), (56, 236), (186, 236)):                        # 四角矮铁烛台（不发光）
        c.ell((x - 2, y + 2, x + 16, y + 16), IRON[1]); c.rect((x + 4, y - 8, x + 10, y + 6), LINEN[2])
        c.poly([(x + 7, y - 18), (x + 10, y - 10), (x + 7, y - 7), (x + 4, y - 10)], FLAME)
    c.finish(path=P('Props', 'Bier.png'))

bier()

# ---------- B6. 银吊灯、吊链、被偷的灯 ----------
def silver_lamp(name, scale=1.0, side=False):
    c = Canvas(128, 128)
    cx, cy, r = 64, 70, 34 * scale
    if side:
        c.poly([(28, 70), (100, 70), (86, 92), (42, 92)], SILVER[1])
        for k in range(5): c.ell((30 + k * 15, 60, 42 + k * 15, 72), SILVER[2])
        c.line([(64, 70), (64, 40)], SILVER[0], 2)
    else:
        for k in range(10):
            a = math.radians(k * 36)
            px, py = cx + r * math.cos(a), cy + r * 0.8 * math.sin(a)
            c.ell((px - 10, py - 8, px + 10, py + 8), SILVER[1])
        c.ell((cx - r + 4, cy - r * 0.8 + 4, cx + r - 4, cy + r * 0.8 - 4), SILVER[1])
        c.ell((cx - r + 12, cy - r * 0.8 + 10, cx + r - 12, cy + r * 0.8 - 8), SILVER[0])
        c.ell((cx - 10, cy - 8, cx + 10, cy + 6), '#2A2A30')
        c.poly([(cx, cy - 16), (cx + 4, cy - 6), (cx, cy - 2), (cx - 4, cy - 6)], FLAME)
        c.ell((cx - r + 8, cy - r * 0.8 + 6, cx - 6, cy - 6), SILVER[2])
    c.finish(path=P('Props', 'SilverLamp', f'{name}.png'))

silver_lamp('SilverLamp')
silver_lamp('Candeeiro_Prata', side=True)

def chain():
    c = Canvas(128, 256)
    def links(x0, y0, x1, y1, n):
        for i in range(n):
            t = i / max(1, n - 1); x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            c.ell((x - 4, y - 5, x + 4, y + 5), SILVER[1] if i % 2 else SILVER[0])
    links(64, 2, 64, 128, 14)                                    # 主链：挂点在画布顶部中央
    for ex in (30, 64, 98): links(64, 128, ex, 214, 9)            # 三股收向灯
    c.finish(path=P('Props', 'SilverLamp', 'Chain.png'))

chain()

# ---------- B7. 圣安多尼像：128×256，三种状态，圣子始终在 ----------
def st_anthony(state):
    c = Canvas(128, 256)
    c.rect((30, 226, 98, 250), TOY[0], r=3)                                       # 台座
    c.poly([(48, 96), (80, 96), (96, 228), (32, 228)], FRIAR[1])                  # 方济各褐袍
    c.poly([(48, 96), (58, 96), (44, 228), (32, 228)], FRIAR[2])
    c.line([(40, 150), (90, 150)], LINEN[2], 4); c.line([(52, 150), (50, 196)], LINEN[2], 3)   # 白绳
    c.ell((48, 58, 80, 94), SKIN[1]); c.ell((52, 62, 62, 76), SKIN[2])            # 头
    if state == 'Completo':
        c.rect((48, 50, 80, 62), SILVER[1]); c.poly([(48, 50), (54, 40), (60, 50), (64, 38), (68, 50), (74, 40), (80, 50)], SILVER[1])
    else:
        c.ell((54, 58, 74, 68), SKIN[2]); c.arc((48, 56, 80, 80), 200, 340, FRIAR[0], 4)          # 剃度头顶
    # 左臂（画面右侧）抱圣子
    c.ell((70, 108, 104, 142), LINEN[2]); c.ell((78, 96, 96, 114), SKIN[1])       # 圣子身、头
    c.arc((74, 90, 100, 104), 180, 360, GOLD[2], 3)
    c.line([(74, 104), (96, 140)], FRIAR[1], 10)
    if state != 'SemCoroa_SemCruz':                                                 # 右手持细十字架
        c.line([(52, 110), (34, 130)], FRIAR[1], 10)
        c.rect((26, 74, 31, 150), SILVER[1]); c.rect((18, 88, 40, 93), SILVER[1])
    else:
        c.line([(52, 110), (40, 160)], FRIAR[1], 10)                                # 手空着垂下
    c.finish(path=P('Props', 'StAnthony', f'StAnthony_{state}.png'))

for s in ('Completo', 'SemCoroa', 'SemCoroa_SemCruz'): st_anthony(s)

# ---------- B8. 鞭子（武器）+ 彩带版 ----------
def chicote(ribbon=None):
    c = Canvas(128, 128)
    c.line([(20, 108), (52, 76)], '#5A3E28', 8); c.line([(22, 104), (50, 76)], '#7A5A3A', 3)   # 木柄
    random.seed(8)
    for k in range(6):
        a = math.radians(-70 + k * 16)
        ex, ey = 52 + 62 * math.cos(a), 76 + 62 * math.sin(a) - 4
        mx, my = 52 + 30 * math.cos(a) + 4, 76 + 30 * math.sin(a)
        c.line([(52, 76), (mx, my), (ex, ey)], '#6E4828', 3)
        c.ell((ex - 6, ey - 6, ex + 6, ey + 6), '#D8C8A0'); c.ell((ex - 2, ey - 3, ex + 1, ey), '#FFFFFF')
    if ribbon:
        col = FITA[ribbon]
        c.line([(46, 82), (34, 70), (40, 56), (30, 44)], col, 5)
    c.finish(path=P('Weapons', 'Chicote' + (f'_{ribbon}' if ribbon else '') + '.png'))

chicote()
for r in FITA: chicote(r)

# ---------- B9. 黑斗篷 Manto（头罩）、女人头巾 Lenço ----------
def manto(facing):
    c = Canvas(128, 128)
    if facing == 'south':
        c.poly([(64, 18), (96, 52), (100, 120), (28, 120), (32, 52)], BLACK[1])
        c.arc((34, 22, 94, 80), 200, 340, BLACK[2], 3)
        c.rect((46, 60, 82, 68), SKIN[1])                                       # 眼缝露出肤色
        c.ell((52, 61, 58, 67), '#1A1414'); c.ell((70, 61, 76, 67), '#1A1414')
    elif facing == 'north':
        c.poly([(64, 18), (96, 52), (100, 120), (28, 120), (32, 52)], BLACK[1])
        c.line([(64, 24), (64, 116)], BLACK[0], 2)
    else:
        c.poly([(60, 18), (92, 50), (96, 120), (30, 120), (34, 52)], BLACK[1])
        c.rect((80, 60, 94, 68), SKIN[1]); c.ell((84, 61, 90, 67), '#1A1414')
    c.finish(path=P('Apparel', 'Manto', f'Manto_{facing}.png'))

for f in ('south', 'north', 'east'): manto(f)

def lenco(facing, color):
    c = Canvas(128, 128)
    L = (hexc(color)[:3])
    dark = '#%02x%02x%02x' % tuple(int(v * 0.75) for v in L); base = color
    if facing == 'south':
        c.ell((34, 30, 94, 96), base)                                          # 包住头顶和两侧
        c.poly([(40, 70), (88, 70), (78, 100), (50, 100)], base)
        c.erase([(46, 58), (82, 58), (80, 82), (72, 94), (56, 94), (48, 82)])   # 露出脸
        c.arc((36, 32, 92, 70), 200, 340, dark, 3)
        c.poly([(58, 96), (70, 96), (76, 110), (52, 110)], dark)                # 下巴下的结
    elif facing == 'north':
        c.ell((34, 30, 94, 94), base); c.poly([(44, 78), (84, 78), (64, 112)], dark)   # 三角巾尾
        c.arc((38, 34, 90, 70), 200, 340, dark, 3)
    else:
        c.ell((34, 30, 90, 94), base)
        c.erase([(76, 56), (96, 50), (96, 96), (74, 92)])                        # 侧脸露出
        c.poly([(34, 66), (46, 70), (30, 100)], dark)
    return c

for f in ('south', 'north', 'east'):
    lenco(f, '#F0EEE8').finish(path=P('Apparel', 'Lenco', f'Lenco_Branco_{f}.png'))
    for k, v in FITA.items():
        lenco(f, v).finish(path=P('Apparel', 'Lenco', f'Lenco_{k}_{f}.png'))

# ---------- B10. 渡船 Fragata：5×12，画布 1536（12×12），船头朝上（north） ----------
def fragata():
    c = Canvas(1536, 1536)
    cx = 768; y0, y1 = 96, 1440          # 船头、船尾
    hw = 300                              # 半宽（约 2.35 格）
    hull = [(cx, y0 - 40)]
    for i in range(1, 11): t = i / 10; hull.append((cx + hw * math.sin(t * math.pi / 2), y0 + 220 * t))
    hull += [(cx + hw, y1 - 80), (cx + hw - 50, y1), (cx - hw + 50, y1), (cx - hw, y1 - 80)]
    for i in range(10, 0, -1): t = i / 10; hull.append((cx - hw * math.sin(t * math.pi / 2), y0 + 220 * t))
    # 吃水湿痕（比船身大一圈的深色）
    c.poly([(x + (6 if x > cx else -6), y + 6) for x, y in hull], TAR[0])
    c.poly(hull, TAR[1])
    inner = [(cx + (x - cx) * 0.88, y0 + 30 + (y - y0) * 0.95) for x, y in hull]
    c.poly(inner, TAR[2])
    for y in range(y0 + 200, y1 - 30, 64):                                       # 横向甲板木板
        c.line([(cx - hw + 46, y), (cx + hw - 46, y)], TAR[1], 3)
    c.poly([(cx, y0 - 70), (cx + 22, y0 - 20), (cx - 22, y0 - 20)], '#141416')   # 船头黑色尖嘴
    c.rect((cx - 12, y1 - 10, cx + 12, y1 + 60), TAR[0])                         # 舵
    c.ell((cx - 22, 520, cx + 22, 564), TAR[0])                                   # 桅杆（俯视）
    for y in (560, 960):                                                          # 桨架
        for x in (cx - hw + 10, cx + hw - 30):
            c.rect((x, y, x + 20, y + 26), TAR[0])
    img = c.finish()
    variants(img, 'Fragata', 'Fragata')
    # 帆：落下（卷在斜桁上）/ 张开（大三角斜向船尾），60% 透明另在 def 里给
    s = Canvas(1536, 1536)
    s.line([(cx - 200, 600), (cx + 220, 470)], CANVAS_[0], 30); s.line([(cx - 200, 594), (cx + 220, 464)], CANVAS_[1], 14)
    s.line([(cx, 542), (cx + 240, 460)], TAR[0], 8)
    variants(s.finish(), 'Fragata', 'Vela_Baixa')
    a = Canvas(1536, 1536)
    tri = [(cx + 130, 420), (cx - 20, 1150), (cx - 290, 1010)]                 # 三角帆：斜桁从船头上方斜向船尾
    a.poly(tri, CANVAS_[1])
    a.poly([(cx + 130, 420), (cx - 20, 1150), (cx - 60, 1130)], CANVAS_[2])
    for k in range(1, 6):
        t = k / 6
        a.line([(cx + 130 - 150 * t, 420 + 730 * t), (cx + 130 - 420 * t, 420 + 590 * t)], CANVAS_[0], 3)
    a.line([(cx + 150, 400), (cx - 30, 1170)], TAR[0], 8)
    variants(a.finish(), 'Fragata', 'Vela_Alta')

fragata()

def remo():
    c = Canvas(128, 384)
    c.rect((58, 8, 70, 290), TAR[2]); c.rect((58, 8, 62, 290), '#8A6E50')
    c.poly([(48, 280), (80, 280), (86, 376), (42, 376)], TAR[2]); c.line([(64, 290), (64, 368)], TAR[1], 3)
    c.finish(path=P('Props', 'Fragata', 'Remo.png'))

def prancha():
    c = Canvas(128, 384)
    c.rect((24, 6, 104, 378), TAR[2]); c.rect((24, 6, 104, 16), '#8A6E50')
    for y in range(40, 378, 44): c.rect((30, y, 98, y + 6), TAR[1])
    c.finish(path=P('Props', 'Prancha.png'))

remo(); prancha()

# ---------- B11. 英国船：64px/格，1536 画布 = 24 格；只露靠码头的左舷一段 ----------
def navio():
    c = Canvas(1536, 1536)
    y0, y1 = 520, 1016                    # 船宽 ~8 格 = 512px（俯视，船身东西向）
    c.rect((40, y0, 1496, y1), '#1A1A1E', r=120)
    c.rect((40, y1 - 70, 1496, y1 - 40), '#B08A3A')                               # 黄赭舷带
    for row in (y1 - 120, y1 - 20):
        for x in range(140, 1440, 110): c.rect((x, row, x + 40, row + 20), '#0A0A0C')   # 炮门
    c.rect((80, y0 + 40, 1456, y1 - 140), '#5A4030')                              # 甲板
    for y in range(y0 + 60, y1 - 140, 40): c.line([(90, y), (1446, y)], '#4A3426', 2)
    for x in (400, 800, 1150):                                                    # 三桅 + 卷起的白帆
        c.ell((x - 20, 740, x + 20, 780), '#2A2018')
        c.rect((x - 26, 560, x + 26, 960), LINEN[2], r=20); c.line([(x, 560), (x, 960)], LINEN[0], 3)
    c.rect((1440, 600, 1520, 660), '#C0392B'); c.rect((1440, 600, 1470, 625), '#E8ECF0')   # 船尾红旗
    c.finish(path=P('Props', 'Navio_east.png'))

navio()

# ---------- B12. 耶西之树：640×896，根在底部中央 ----------
def jesse():
    c = Canvas(640, 896)
    random.seed(12)
    trunk = [(320, 896), (300, 760), (346, 640), (296, 520), (340, 400), (310, 280), (320, 170)]
    c.line(trunk, GOLD[1], 22); c.line([(x - 6, y) for x, y in trunk], GOLD[2], 6)
    crowns = [(150, 720), (490, 700), (120, 560), (520, 540), (170, 400), (470, 380), (130, 250), (510, 230), (230, 110), (410, 100)]
    for i, (x, y) in enumerate(crowns):
        tx, ty = trunk[min(len(trunk) - 1, 1 + (896 - y) // 130)]
        mx = (x + tx) / 2 + random.randint(-30, 30)
        c.line([(tx, ty), (mx, (y + ty) / 2 - 30), (x, y)], GOLD[1], 10)
        for k in range(3):
            lx, ly = mx + random.randint(-40, 40), (y + ty) / 2 + random.randint(-30, 30)
            c.ell((lx - 14, ly - 8, lx + 14, ly + 8), LEAF)
        c.ell((x - 46, y - 46, x + 46, y + 46), GOLD[1]); c.ell((x - 38, y - 38, x + 38, y + 38), '#E8D9A8')
        c.ell((x - 12, y - 24, x + 12, y), LINEN[2]); c.poly([(x - 22, y + 30), (x + 22, y + 30), (x + 14, y - 2), (x - 14, y - 2)], LINEN[2])
        if i % 2 == 0: c.poly([(x - 12, y - 24), (x - 12, y - 36), (x - 6, y - 28), (x, y - 38), (x + 6, y - 28), (x + 12, y - 36), (x + 12, y - 24)], GOLD[1])
        else: c.arc((x - 16, y - 40, x + 16, y - 24), 180, 360, '#F8E070', 4)
    x, y = 320, 96                                                                  # 树顶：圣母抱圣子
    c.ell((x - 74, y - 74, x + 74, y + 74), GOLD[1]); c.ell((x - 64, y - 64, x + 64, y + 64), '#E8D9A8')
    c.ell((x - 16, y - 40, x + 16, y - 8), LINEN[2]); c.poly([(x - 34, y + 50), (x + 34, y + 50), (x + 18, y - 10), (x - 18, y - 10)], '#3A4E82')
    c.ell((x + 2, y + 2, x + 26, y + 26), LINEN[2]); c.arc((x - 22, y - 52, x + 22, y - 34), 180, 360, '#F8E070', 4)
    c.finish(path=P('Props', 'JesseTree.png'))

jesse()

# ---------- B13. 高跷：脚下两根细杆，约 0.7 格 ----------
def andas(facing):
    c = Canvas(128, 128)
    if facing == 'east':
        c.rect((58, 0, 70, 96), BLACK[1]); c.rect((50, 10, 78, 18), BLACK[2])
    else:
        for x in (44, 76):
            c.rect((x, 0, x + 8, 96), BLACK[1]); c.rect((x - 6, 10, x + 14, 18), BLACK[2])
    c.finish(path=P('Apparel', 'Andas', f'Andas_{facing}.png'))

for f in ('south', 'north', 'east'): andas(f)
print('done')
