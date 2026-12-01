"""第二批贴图（规格：/mnt/project-files/art/贴图规格_第二批_S06-S09-S10.md）。运行：python3 gen_batch2.py <Textures/MemorialDirector 目录>"""
import sys, os, math, random
from artkit import Canvas, stripes_h, rot, hexc
from PIL import Image

OUT = sys.argv[1]
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

# 调色板
IRON = ('#4A4A52', '#8C8C96', '#C8C8D2'); LEATHER = ('#462D19', '#6E4828', '#8E6440')
OAK = ('#3E2A1C', '#5A3E28', '#7A5A3A'); CUT = ('#8E6A42', '#C9A06A', '#E2C28E')
JUTE = ('#6E5E44', '#A89070', '#C9B592'); WOOL = ('#8A7E66', '#B8A98A', '#DCD0B4')
MADDER = ('#5E2A22', '#8A3B2E', '#A8584A'); COPPER = ('#5A3418', '#8A5428', '#C08048')
BLOOD = ('#4A0E0E', '#8A1E1E', '#B83A32'); BONE = '#E6DCC8'

# ---------- 1. 背袋 Alforge ----------
# 注意：2026-12-01 起背袋贴图由 gen_alforge_v2.py 生成（小号素色斜挎包）。重跑本文件后要再跑一次 gen_alforge_v2.py。
def pouch(c, box, full, show_leather):
    x0, y0, x1, y1 = box
    if full:
        c.rect(box, WOOL[1], r=14)
        c.ell((x0 + 4, y1 - 22, x1 - 4, y1 + 4), WOOL[1])
    else:
        c.poly([(x0 + 2, y0), (x1 - 2, y0), (x1 - 6, y1 - 10), ((x0 + x1) / 2, y1), (x0 + 6, y1 - 10)], WOOL[1])
    stripes_h(c, (x0, y0 + 10, x1, y1), [MADDER[1], '#3E342A'], 5, 9, 0)
    c.rect((x0, y0, x1, y0 + 6), LEATHER[1])                     # 袋口滚边
    if full and show_leather:
        c.rect(((x0 + x1) / 2 - 6, y0 - 10, (x0 + x1) / 2 + 6, y0 + 2), LEATHER[1], r=3)   # 露出皮套
        c.rect(((x0 + x1) / 2 - 6, y0 - 10, (x0 + x1) / 2 - 2, y0 + 2), LEATHER[2])
    if not full:
        c.line([(x0 + 10, y0 + 18), (x0 + 16, y1 - 16)], WOOL[0], 2)
        c.line([(x1 - 12, y0 + 20), (x1 - 18, y1 - 18)], WOOL[0], 2)

def alforge(state, facing):
    full = state == 'Cheio'
    c = Canvas(128, 128)
    if facing == 'south':   # 面对镜头：他的左肩在画面右边；胸前一个口袋
        c.line([(84, 30), (90, 50)], WOOL[1], 11)
        pouch(c, (70, 50, 102, 92) if full else (72, 50, 100, 90), full, True)
    elif facing == 'north': # 背对镜头：他的左肩在画面左边；背后口袋更大
        c.line([(46, 28), (42, 46)], WOOL[1], 11)
        pouch(c, (24, 46, 62, 98) if full else (26, 46, 60, 94), full, True)
    else:                   # 侧面：前后两个口袋的侧边，中间宽带跨过肩头
        c.line([(44, 40), (64, 30), (86, 40)], WOOL[1], 10)
        w = 14 if full else 10
        pouch(c, (34 - w // 2, 44, 46 + w // 2, 92), full, False)
        pouch(c, (80 - w // 2, 46, 92 + w // 2, 88), full, False)
    c.finish(path=P('Apparel', 'Alforge', f'Alforge_{state}_{facing}.png'))

for s in ('Vazio', 'Cheio'):
    for f in ('north', 'south', 'east'):
        alforge(s, f)

# ---------- 2. 钩子 / 长钉（物品版，带两条皮带） ----------
def iron_item(kind, blood=False):
    c = Canvas(128, 128)
    # 先横着画：皮套在左，铁件朝右；再整体转 45°（铁件朝右上）
    cy = 64
    c.poly([(14, cy - 13), (54, cy - 9), (54, cy + 9), (14, cy + 13)], LEATHER[1])           # 皮套
    c.poly([(14, cy - 13), (54, cy - 9), (54, cy - 4), (14, cy - 6)], LEATHER[2])
    c.line([(28, cy - 11), (28, cy + 11)], LEATHER[0], 2); c.line([(42, cy - 10), (42, cy + 10)], LEATHER[0], 2)
    c.rect((52, cy - 10, 58, cy + 10), IRON[0])                                              # 铁箍
    if kind == 'Gancho':
        c.rect((58, cy - 4, 92, cy + 4), IRON[1])
        c.arc((80, cy - 34, 116, cy + 4), 270, 120, IRON[1], 8)                                # 钩弯
        c.line([(60, cy - 2), (90, cy - 2)], IRON[2], 2)
    else:
        c.poly([(58, cy - 5), (100, cy - 2), (118, cy), (100, cy + 2), (58, cy + 5)], IRON[1])  # 长钉
        c.line([(60, cy - 2), (104, cy - 1)], IRON[2], 2)
        if blood:                                                                              # 暗红污迹（第4章）
            c.poly([(60, cy - 4), (71, cy - 3), (76, cy - 1), (70, cy + 4), (60, cy + 5)], BLOOD[0])
            c.poly([(78, cy - 2), (86, cy - 3), (90, cy + 1), (83, cy + 3)], BLOOD[0])
            c.poly([(92, cy - 1), (96, cy - 2), (97, cy + 1)], BLOOD[0])
            c.line([(70, cy + 4), (72, cy + 9)], BLOOD[0], 2)
    # 两条皮带（一长一短），末端小铁扣；长的绕一圈
    c.line([(16, cy + 10), (10, cy + 26), (18, cy + 36)], LEATHER[1], 6)
    c.rect((14, cy + 34, 22, cy + 40), IRON[1])
    c.line([(20, cy + 12), (26, cy + 34), (44, cy + 46), (58, cy + 36), (50, cy + 26), (38, cy + 34), (34, cy + 52)], LEATHER[1], 6)
    c.rect((30, cy + 50, 38, cy + 56), IRON[1])
    c.finish(rotate=40, path=P('Props', f'{kind}_Item' + ('_Sangue' if blood else '') + '.png'))

iron_item('Gancho'); iron_item('Espigao'); iron_item('Espigao', blood=True)

# ---------- 3. 破碗（四种内容）+ 铜币 ----------
def tigela(content):
    c = Canvas(128, 128)
    c.ell((22, 44, 106, 100), '#8A4A2E')               # 外壁暗
    c.ell((22, 40, 106, 94), '#A85E3A')                # 外壁
    c.ell((30, 44, 98, 80), '#D8C8A0')                 # 内釉
    if content == 'Vinho': c.ell((36, 50, 92, 78), '#4A1A2A')
    if content == 'Sopa':
        c.ell((36, 50, 92, 78), '#A08A5A'); c.ell((52, 58, 60, 63), '#5A7A3A'); c.ell((70, 64, 77, 68), '#5A7A3A')
    c.erase([(84, 38), (98, 38), (90, 52)])            # 碗口缺口
    c.poly([(86, 44), (96, 44), (90, 52)], '#B87048')
    c.line([(40, 82), (46, 90), (44, 97)], '#5E3020', 2)  # 裂纹
    c.finish(path=P('Props', 'Tigela', f'Tigela_{content}.png'))

for t in ('Vazia', 'Vinho', 'Sopa'):
    tigela(t)

def coin(c, x, y, r=14, old=False, edge=False):
    base = '#6A6A44' if old else COPPER[1]
    if edge:
        c.ell((x - r, y - r * 0.45, x + r, y + r * 0.45), COPPER[0]); c.ell((x - r, y - r * 0.6, x + r, y + r * 0.2), base)
        return
    c.ell((x - r, y - r + 2, x + r, y + r + 2), COPPER[0])
    c.ell((x - r, y - r, x + r, y + r), base)
    c.ell((x - r + 3, y - r + 3, x + r - 5, y + r - 5), COPPER[2] if not old else '#8A8A5E')
    c.ell((x - r + 5, y - r + 5, x + r - 5, y + r - 5), base)
    c.line([(x, y - 6), (x, y + 6)], COPPER[0], 2); c.line([(x - 5, y - 1), (x + 5, y - 1)], COPPER[0], 2)

random.seed(1711)
c = Canvas(128, 128); coin(c, 64, 70); c.finish(path=P('Props', 'Moeda', 'Moeda_a.png'))
c = Canvas(128, 128)
for i, (x, y) in enumerate([(40, 58), (66, 52), (88, 64), (52, 80), (78, 86), (62, 70), (96, 84)]):
    coin(c, x, y, 13, old=(i == 3))
c.finish(path=P('Props', 'Moeda', 'Moeda_b.png'))
c = Canvas(128, 128)
pts = [(64 + random.uniform(-26, 26), 76 + random.uniform(-14, 14)) for _ in range(16)]
for i, (x, y) in enumerate(sorted(pts, key=lambda p: p[1])):
    coin(c, x, y, 13, old=(i in (4, 11)))
for i, (x, y) in enumerate([(56, 60), (72, 58), (64, 50)]):
    coin(c, x, y, 13, edge=True)
c.finish(path=P('Props', 'Moeda', 'Moeda_c.png'))

# ---------- 4. 车子 Carroça（2×3，east；板缝透明）+ 车下压暗 ----------
def carroca():
    c = Canvas(384, 384)
    bx0, bx1, by0, by1 = 20, 280, 96, 288
    # 辕杆
    c.poly([(bx1 - 10, 184), (376, 188), (376, 196), (bx1 - 10, 200)], OAK[1])
    c.line([(bx1, 186), (372, 190)], OAK[2], 2)
    # 实心轮（俯视扁椭圆，放射拼板 + 铁箍）
    for wy in (by0 - 6, by1 + 6):
        c.ell((90, wy - 22, 230, wy + 22), IRON[0])
        c.ell((96, wy - 17, 224, wy + 17), OAK[1])
        for k in range(-3, 4):
            c.line([(160 + k * 18, wy - 15), (160 + k * 9, wy + 15)], OAK[0], 2)
        c.ell((152, wy - 6, 168, wy + 6), OAK[0])
    # 车床：横木板，中间留透明缝
    c.rect((bx0, by0, bx1, by1), OAK[1])
    for x in range(bx0, bx1, 37):
        c.line([(x + 4, by0 + 4), (x + 4, by1 - 4)], OAK[2], 3)
    for gx in (66, 140, 214):
        c.erase_rect((gx, by0 + 10, gx + 12, by1 - 10))
    # 护栏短木桩
    for x in range(bx0 + 6, bx1, 32):
        for y in (by0 - 2, by1 - 12):
            c.rect((x, y, x + 12, y + 14), OAK[0]); c.rect((x + 2, y, x + 10, y + 5), CUT[1])
    c.finish(path=P('Props', 'Carroca_east.png'))
    s = Canvas(384, 384)
    s.rect((bx0 - 4, by0 - 20, bx1 + 4, by1 + 20), (0, 0, 0, 102), r=24)
    s.finish(outline=0, path=P('Props', 'Carroca_Sombra_east.png'))

carroca()

# ---------- 5. 断手 Mão esquerda（握拳，断口左下） ----------
def mao():
    c = Canvas(128, 128)
    SK = ('#9A7050', '#C2946D', '#D8B08A')
    cy = 64
    c.poly([(16, cy - 12), (46, cy - 14), (46, cy + 14), (16, cy + 12)], SK[1])           # 手腕
    c.poly([(16, cy - 12), (30, cy - 13), (30, cy + 13), (16, cy + 12)], '#A88468')
    c.ell((8, cy - 13, 24, cy + 13), BLOOD[1]); c.ell((13, cy - 4, 19, cy + 4), BONE)       # 断口
    c.rect((42, cy - 24, 98, cy + 24), SK[1], r=16)                                         # 拳
    for i in range(4):                                                                      # 指节
        y = cy - 20 + i * 12
        c.ell((88, y - 1, 108, y + 13), SK[1]); c.ell((92, y + 1, 104, y + 7), SK[2])
        c.line([(70, y + 12), (96, y + 12)], SK[0], 2)
    c.poly([(52, cy - 26), (84, cy - 20), (90, cy - 10), (60, cy - 14)], SK[2])            # 拇指压在食指上
    c.line([(60, cy - 14), (88, cy - 11)], SK[0], 2)
    c.finish(rotate=40, path=P('Weapons', 'MaoEsquerda.png'))

mao()

# ---------- 6. 火刑柱 Stake（128×384）与柴堆（384×384，前后两层，三档 + 灰堆） ----------
def stake(name, wood, dark, burnt):
    c = Canvas(128, 384)
    c.rect((50, 36, 78, 372), wood)
    c.rect((50, 36, 58, 372), dark)
    for y in (90, 150, 300): c.line([(62, y), (70, y + 30)], dark, 2)
    seat = 384 - int(0.9 * 128) - 14
    c.rect((28, seat, 100, seat + 14), wood); c.rect((28, seat + 10, 100, seat + 14), dark)
    ring = seat - int(0.6 * 128)
    c.arc((40, ring - 10, 88, ring + 10), 0, 360, IRON[0], 6)
    for k in range(4): c.ell((60, ring + 10 + k * 10, 68, ring + 20 + k * 10), IRON[1])
    if burnt:
        for y in (60, 120, 210, 330): c.line([(54, y), (74, y + 8)], '#5A5450', 3)
    c.finish(path=P('Props', f'{name}.png'))

stake('Stake_Novo', OAK[2], OAK[1], False)
stake('Stake_Queimado', '#2A2220', '#1A1614', True)

def bundle(c, x, y, ang, L=92, W=34):
    pts = rot([(x - L / 2, y - W / 2), (x + L / 2, y - W / 2), (x + L / 2, y + W / 2), (x - L / 2, y + W / 2)], ang, x, y)
    c.poly(pts, OAK[1])
    for k in (-0.5, -0.17, 0.17, 0.5):          # 枝条纹
        a = rot([(x - L / 2 + 6, y + k * W * 0.8), (x + L / 2 - 6, y + k * W * 0.8)], ang, x, y)
        c.line(a, OAK[2], 2)
    for t in (-0.22, 0.22):                      # 两道绳
        a = rot([(x + t * L, y - W / 2), (x + t * L, y + W / 2)], ang, x, y)
        c.line(a, JUTE[1], 5)
    end = rot([(x + L / 2, y)], ang, x, y)[0]     # 断面小圆
    for k in (-0.3, 0, 0.3):
        p = rot([(x + L / 2 - 2, y + k * W)], ang, x, y)[0]
        c.ell((p[0] - 5, p[1] - 5, p[0] + 5, p[1] + 5), CUT[1])

# 柴堆是一座围着柱子的柴捆小丘：柱子立在中心格（柱脚在画布 y=256），
# Frente 是整座小丘（盖住柱脚和柱身下段，c 档码到坐板以下），Tras 是小丘后面斜靠的几捆，露出层次。
def mound(rows, seed):
    random.seed(seed); out = []
    for y, xs in rows:
        for x in xs:
            out.append((x + random.randint(-6, 6), y + random.randint(-4, 4), random.choice([0, 180]) + random.randint(-8, 8)))
    return out
FRONT = {
    'a': [(296, [140, 250]), (322, [196])],
    'b': [(222, [150, 234]), (252, [112, 192, 272]), (282, [80, 160, 228, 304]), (312, [110, 192, 274])],
    'c': [(164, [160, 226]), (194, [124, 194, 262]), (224, [96, 162, 226, 290]), (254, [70, 140, 210, 280, 318]),
          (284, [60, 130, 196, 262, 326]), (314, [100, 176, 252, 312])],
}
BACK = {
    'a': [(150, 250, 75)],
    'b': [(130, 196, 70), (254, 196, -70), (192, 176, 90)],
    'c': [(110, 150, 65), (274, 150, -65), (150, 128, 80), (236, 128, -80)],
}
for st in 'abc':
    c = Canvas(384, 384)
    for x, y, a in BACK[st]: bundle(c, x, y, a)
    c.finish(path=P('Props', 'WoodPile', f'WoodPile_Tras_{st}.png'))
    c = Canvas(384, 384)
    for x, y, a in mound(FRONT[st], ord(st)): bundle(c, x, y, a)
    c.finish(path=P('Props', 'WoodPile', f'WoodPile_Frente_{st}.png'))
c = Canvas(384, 384)
c.ell((50, 110, 334, 330), '#3A3634'); c.ell((90, 140, 294, 300), '#4A4542')
for x, y, a in [(140, 200, 30), (250, 240, -40), (200, 280, 80)]:
    bundle(c, x, y, a, 60, 18)
c.finish(path=P('Props', 'WoodPile', 'WoodPile_Cinzas.png'))

# ---------- 7. 西瓜 ----------
def melon(c, x, y, r=34):
    c.ell((x - r, y - r * 0.8, x + r, y + r * 0.8), '#2E4A28')
    for k in (-0.55, -0.2, 0.15, 0.5):
        xs = x + k * r
        c.line([(xs, y - r * 0.75), (xs + 4, y - r * 0.3), (xs - 3, y + r * 0.2), (xs + 2, y + r * 0.7)], '#6A8A4A', 5)
c = Canvas(128, 128); melon(c, 64, 70, 36); c.finish(path=P('Props', 'Melancia', 'Melancia_a.png'))
c = Canvas(128, 128)
for x, y in [(42, 58), (86, 62), (64, 86)]: melon(c, x, y, 26)
c.finish(path=P('Props', 'Melancia', 'Melancia_b.png'))
c = Canvas(128, 128)
for x, y in [(34, 84), (64, 90), (94, 84), (48, 62), (80, 62), (64, 42)]: melon(c, x, y, 22)
c.finish(path=P('Props', 'Melancia', 'Melancia_c.png'))
c = Canvas(128, 128)
c.poly([(20, 92), (108, 92), (64, 34)], '#3E6A34')
c.poly([(26, 88), (102, 88), (64, 40)], '#E8E0C0')
c.poly([(32, 84), (96, 84), (64, 46)], '#D8484A')
for x, y in [(50, 74), (64, 66), (78, 74), (58, 58), (70, 58)]: c.ell((x - 3, y - 4, x + 3, y + 4), '#1A1414')
c.finish(path=P('Props', 'Melancia_Fatia.png'))

# ---------- 9. 回忆插入道具 ----------
PALE = ('#B09884', '#D8C0A8')
def stump(c, x, y, r):
    c.ell((x - r * 0.55, y - r, x + r * 0.55, y + r), BLOOD[1]); c.ell((x - 3, y - 3, x + 3, y + 3), BONE)
def limb(name, parts):
    c = Canvas(128, 128)
    for kind, args in parts:
        if kind == 'seg':
            (x0, y0, x1, y1, w) = args
            c.line([(x0, y0), (x1, y1)], PALE[1], w)
            c.line([(x0, y0 - w / 3), (x1, y1 - w / 3)], '#E6D2BC', max(2, w // 5))
        elif kind == 'hand':
            x, y = args; c.ell((x - 12, y - 10, x + 14, y + 12), PALE[1]); c.ell((x + 6, y - 6, x + 18, y + 4), PALE[0])
        elif kind == 'foot':
            x, y = args; c.poly([(x - 8, y - 10), (x + 26, y - 4), (x + 28, y + 8), (x - 8, y + 10)], PALE[1])
        elif kind == 'stump':
            stump(c, *args)
    c.finish(rotate=30, path=P('Props', 'Pedaco', f'Pedaco_{name}.png'))
limb('Braco', [('seg', (24, 64, 86, 64, 18)), ('hand', (94, 64)), ('stump', (22, 64, 10))])
limb('Perna', [('seg', (22, 64, 86, 64, 22)), ('foot', (92, 64)), ('stump', (20, 64, 12))])
limb('Coxa', [('seg', (30, 64, 98, 64, 30)), ('stump', (28, 64, 16)), ('stump', (100, 64, 14))])

def saco(open_):
    c = Canvas(128, 128)
    c.ell((26, 46, 102, 112), JUTE[0]); c.ell((28, 42, 100, 106), JUTE[1])
    for k in range(4): c.line([(36 + k * 14, 56), (48 + k * 14, 98)], JUTE[2], 2)
    if open_:
        c.ell((40, 30, 88, 54), JUTE[1]); c.ell((46, 34, 82, 50), '#2A2420')
        c.line([(58, 44), (54, 56), (60, 64)], '#2B1E16', 3); c.line([(64, 44), (62, 58)], '#3B2A1E', 2)
    else:
        c.poly([(50, 46), (78, 46), (72, 26), (56, 26)], JUTE[1])
        c.line([(52, 44), (76, 44)], LEATHER[1], 5); c.line([(70, 44), (80, 58)], LEATHER[1], 4)
    c.finish(path=P('Props', 'Saco', f'Saco_{"Aberto" if open_ else "Fechado"}.png'))
saco(False); saco(True)

c = Canvas(128, 128)
c.ell((24, 46, 106, 90), WOOL[1]); c.ell((26, 46, 104, 80), WOOL[2])
c.ell((92, 52, 108, 70), '#C8A080')                 # 一点头顶
c.line([(48, 44), (52, 90)], MADDER[2], 6); c.line([(70, 46), (66, 90)], MADDER[2], 6)
c.line([(58, 68), (50, 80), (62, 86)], MADDER[2], 4)
c.finish(path=P('Props', 'Enxoval.png'))

# ---------- 10. 粒子（白色单色图，def 里着色） ----------
W_ = ('#9A9A9A', '#FFFFFF')
c = Canvas(128, 128); c.ell((30, 74, 62, 98), W_[1]); c.rect((56, 24, 64, 86), W_[1]); c.poly([(60, 24), (96, 46), (92, 56), (62, 38)], W_[1])
c.finish(path=P('Flecks', 'Nota_1.png'))
c = Canvas(128, 128)
c.ell((18, 76, 48, 98), W_[1]); c.ell((70, 68, 100, 90), W_[1])
c.rect((42, 30, 50, 88), W_[1]); c.rect((94, 22, 102, 80), W_[1])
c.poly([(42, 30), (102, 22), (102, 32), (42, 40)], W_[1]); c.poly([(42, 44), (102, 36), (102, 44), (42, 52)], W_[1])
c.finish(path=P('Flecks', 'Nota_2.png'))
c = Canvas(128, 128); c.poly([(64, 18), (88, 66), (40, 66)], W_[1]); c.ell((38, 50, 90, 104), W_[1]); c.ell((50, 62, 60, 72), '#FFFFFF')
c.finish(path=P('Flecks', 'Lagrima.png'))
c = Canvas(128, 128)
c.poly([(64, 16), (80, 40), (82, 92), (46, 92), (48, 40)], W_[1])
c.line([(64, 20), (64, 90)], W_[0], 3)
c.rect((40, 92, 88, 106), W_[1]); c.line([(40, 96), (88, 96)], W_[0], 2)
c.finish(path=P('Flecks', 'Prece.png'))
c = Canvas(128, 128)
for ang in (0, 90, 180, 270):
    pts = []
    for t in range(0, 11):
        a = math.radians(ang + 20 + t * 5)
        pts.append((64 + math.cos(a) * 18 + math.cos(math.radians(ang + 45)) * 18, 64 + math.sin(a) * 18 + math.sin(math.radians(ang + 45)) * 18))
    c.line(pts, W_[1], 12)
c.finish(path=P('Flecks', 'Ira.png'))
print('done')
