"""第三批 C 组（E01 小物件）和 D 组（粒子）贴图。规格：/mnt/project-files/art/贴图规格_第三批_E01其余.md
运行：python3 gen_batch3cd.py <Textures/MemorialDirector 目录>"""
import sys, os, math, random
from artkit import Canvas, rot, hexc
from PIL import Image, ImageDraw, ImageFont

OUT = sys.argv[1]
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

GOLD = ('#7A5A1E', '#C09A3A', '#F0D278'); SILVER = ('#6E7078', '#B4B8C0', '#E8ECF0')
BREAD = ('#8E5A2A', '#C88A48', '#E8B878'); FISH = ('#5A5E66', '#8C9098', '#C8CCD4'); FRY = '#A87038'
CLAY = ('#6A3420', '#8A4A2E', '#A85E3A'); GREEN = ('#3E6A2E', '#6A9A4A', '#9CC878')
WICKER = ('#7A6040', '#A88A5A', '#C9AC7A'); LINEN = ('#B8B4A8', '#E0DCD0', '#F6F4EC')
WOOD = ('#3E2A1C', '#5A3E28', '#7A5A3A'); IRON = ('#2E2E34', '#4A4A52', '#8C8C96')
ROYAL = ('#141E3A', '#24345E', '#3A4E82'); W = '#F2F0EA'; G = '#D8D8D8'

# ================= C 组：物品 128×128 =================
def pao_conduto():
    c = Canvas(128, 128)
    c.ell((18, 40, 110, 96), BREAD[1]); c.ell((24, 44, 96, 70), BREAD[2])
    c.poly([(22, 68), (106, 62), (104, 76), (24, 82)], '#8A3B2E')             # 香肠片
    for x in (40, 62, 84): c.ell((x, 68, x + 8, 74), '#B85A4A')
    c.line([(22, 66), (106, 60)], BREAD[0], 3)
    c.finish(path=P('Props', 'Food', 'Pao_Conduto.png'))

def sardine(c, x, y, ang, L=70):
    body = rot([(x - L / 2, y), (x - L / 4, y - 8), (x + L / 3, y - 6), (x + L / 2 - 8, y), (x + L / 3, y + 6), (x - L / 4, y + 8)], ang, x, y)
    c.poly(body, FISH[1])
    tail = rot([(x + L / 2 - 10, y), (x + L / 2 + 6, y - 9), (x + L / 2 + 6, y + 9)], ang, x, y); c.poly(tail, FISH[0])
    c.line(rot([(x - L / 4, y - 3), (x + L / 3, y - 3)], ang, x, y), FISH[2], 2)
    c.line(rot([(x - L / 8, y + 3), (x + L / 5, y + 4)], ang, x, y), FRY, 3)
    e = rot([(x - L / 2 + 8, y - 2)], ang, x, y)[0]; c.ell((e[0] - 2, e[1] - 2, e[0] + 2, e[1] + 2), '#1A1414')

def sardinhas():
    c = Canvas(128, 128)
    c.ell((10, 30, 118, 104), CLAY[1]); c.ell((18, 36, 110, 96), '#D8C8A0')
    for k, y in enumerate((50, 66, 82)): sardine(c, 64, y, -6 + k * 5, 72)
    c.finish(path=P('Props', 'Food', 'Sardinhas.png'))

def sardinhas_pao(n, letter):
    c = Canvas(128, 128)
    c.rect((16, 46, 112, 92), BREAD[1], r=14); c.rect((20, 50, 108, 60), BREAD[2], r=8)
    for k in range(n): sardine(c, 64, 60 + k * 12 - (n - 1) * 6, -4 + k * 4, 76)
    c.finish(path=P('Props', 'Food', 'Sardinhas_Pao', f'Sardinhas_Pao_{letter}.png'))

def alface():
    c = Canvas(128, 128)
    random.seed(4)
    for k in range(9):
        a = math.radians(k * 40); x, y = 64 + 22 * math.cos(a), 66 + 18 * math.sin(a)
        c.ell((x - 24, y - 20, x + 24, y + 20), GREEN[1] if k % 2 else GREEN[0])
    c.ell((44, 46, 84, 82), GREEN[2]); c.arc((50, 52, 78, 78), 200, 340, GREEN[0], 2)
    c.finish(path=P('Props', 'Food', 'Alface.png'))

def folha():
    c = Canvas(128, 128)
    c.poly([(24, 92), (40, 44), (76, 26), (104, 40), (100, 76), (66, 100)], GREEN[1])
    c.line([(28, 90), (92, 40)], GREEN[2], 3)
    for t in (0.3, 0.5, 0.7): x, y = 28 + 64 * t, 90 - 50 * t; c.line([(x, y), (x - 14, y - 16)], GREEN[2], 2); c.line([(x, y), (x + 14, y + 8)], GREEN[2], 2)
    c.arc((86, 30, 110, 54), 270, 90, GREEN[0], 4)                         # 卷边
    c.finish(path=P('Props', 'Food', 'Folha_Couve.png'))

def canastra():
    c = Canvas(128, 128)
    c.ell((10, 22, 118, 106), WICKER[1]); c.ell((18, 30, 110, 98), WICKER[0])
    for k in range(10):
        a = k * 36; x, y = 64 + 48 * math.cos(math.radians(a)), 64 + 37 * math.sin(math.radians(a))
        c.line([(64 + 54 * math.cos(math.radians(a)), 64 + 42 * math.sin(math.radians(a))), (x, y)], WICKER[2], 2)
    random.seed(9)
    for _ in range(11): sardine(c, random.randint(34, 94), random.randint(44, 86), random.randint(-40, 40), 40)
    c.finish(path=P('Props', 'Food', 'Canastra.png'))

def carcaca(kind):
    c = Canvas(128, 256)
    c.line([(64, 0), (64, 22)], IRON[1], 4); c.arc((52, 16, 76, 40), 300, 180, IRON[1], 5)   # 铁钩（挂点在顶端中央）
    meat, fat = ('#8A2E28', '#E8D8C0') if kind == 'Boi' else ('#D89A8A', '#F0DCD0')
    body = [(64, 36), (88, 54), (98, 120), (90, 196), (72, 246), (56, 246), (40, 196), (32, 120), (42, 54)]
    c.poly(body, meat)
    c.poly([(64, 36), (88, 54), (98, 120), (90, 196), (72, 246), (66, 246), (72, 190), (80, 120), (72, 56)], fat)
    for y in range(90, 200, 22): c.arc((40, y - 10, 84, y + 10), 200, 340, '#5A1E1A' if kind == 'Boi' else '#B87870', 3)   # 肋骨
    c.finish(path=P('Props', 'Food', f'Carcaca_{kind}.png'))

def frango():
    c = Canvas(128, 128)
    c.ell((20, 40, 98, 100), '#C88A3A'); c.ell((28, 44, 80, 72), '#E0A85A')
    for y in (46, 86):
        c.line([(88, y + 4), (112, y - 4)], '#B07030', 10); c.ell((106, y - 12, 120, y + 2), LINEN[2])
    c.finish(path=P('Props', 'Food', 'Frango.png'))

def bolo():
    c = Canvas(128, 128)
    for k, (w, y) in enumerate(((46, 92), (34, 66), (22, 42))):
        c.rect((64 - w, y - 20, 64 + w, y + 6), LINEN[1], r=6); c.rect((64 - w, y - 20, 64 + w, y - 12), LINEN[2], r=4)
        for x in range(64 - w + 6, 64 + w - 4, 10): c.ell((x, y - 2, x + 6, y + 4), '#F4A6C0')
    c.finish(path=P('Props', 'Food', 'Bolo.png'))

def prata_altar():
    c = Canvas(128, 128)
    for x in (24, 104):
        c.ell((x - 12, 98, x + 12, 110), SILVER[1]); c.rect((x - 3, 40, x + 3, 102), SILVER[1])
        c.ell((x - 8, 38, x + 8, 46), SILVER[1]); c.rect((x - 3, 22, x + 3, 40), LINEN[2])
    c.poly([(48, 40), (80, 40), (70, 68), (58, 68)], SILVER[1]); c.poly([(48, 40), (56, 40), (60, 66), (58, 68)], SILVER[2])   # 圣杯
    c.rect((61, 68, 67, 92), SILVER[1]); c.ell((48, 90, 80, 102), SILVER[1])
    c.finish(path=P('Props', 'Prata_Altar.png'))

def chapeu(facing):
    c = Canvas(128, 128)
    if facing == 'south':
        c.poly([(28, 52), (100, 52), (92, 36), (64, 26), (36, 36)], ROYAL[1]); c.line([(28, 52), (100, 52)], GOLD[1], 4)
        c.poly([(40, 40), (64, 28), (88, 40), (64, 46)], ROYAL[2])
    elif facing == 'north':
        c.poly([(28, 50), (64, 34), (100, 50), (64, 58)], ROYAL[1]); c.line([(28, 50), (64, 34), (100, 50)], GOLD[1], 4)
    else:
        c.poly([(34, 52), (98, 48), (90, 32), (62, 26), (40, 34)], ROYAL[1]); c.line([(34, 52), (98, 48)], GOLD[1], 4)
        c.poly([(84, 50), (104, 40), (96, 30)], ROYAL[2])
    c.finish(path=P('Apparel', 'ChapeuReal', f'ChapeuReal_{facing}.png'))

def ouro(facing):
    c = Canvas(128, 128)
    if facing != 'north':
        c.arc((40, 30, 88, 66), 20, 160, GOLD[1], 4)                            # 金项链
        c.ell((60, 60, 68, 68), GOLD[2])
    xs = (26, 94) if facing != 'east' else (70,)
    for x in xs:                                                                # 粗金手镯
        c.rect((x - 8, 80, x + 8, 88), GOLD[1], r=3); c.rect((x - 8, 80, x + 8, 83), GOLD[2])
    c.finish(path=P('Apparel', 'Ouro', f'Ouro_{facing}.png'))

def tocha():
    c = Canvas(128, 128)
    c.line([(24, 110), (84, 46)], WOOD[1], 8); c.line([(26, 106), (82, 48)], WOOD[2], 3)
    c.ell((76, 26, 104, 54), '#8A7E66'); c.line([(80, 34), (100, 46)], '#5A5040', 3); c.line([(78, 42), (96, 52)], '#5A5040', 3)
    c.finish(path=P('Weapons', 'Tocha.png'))

def mosquete():
    c = Canvas(128, 128)
    c.poly([(8, 118), (30, 92), (40, 100), (22, 124)], WOOD[1])                 # 枪托
    c.line([(28, 98), (70, 56)], WOOD[1], 8)
    c.line([(60, 66), (122, 4)], IRON[1], 5); c.line([(62, 62), (120, 4)], IRON[2], 2)   # 枪管
    c.rect((44, 76, 54, 86), IRON[0]); c.line([(48, 80), (40, 72)], IRON[1], 3)        # 燧发机
    c.finish(path=P('Weapons', 'Mosquete.png'))

def azulejo():
    img = Image.new('RGBA', (64, 64), hexc('#F0EEE8'))
    d = ImageDraw.Draw(img)
    for k in (0, 32): d.line([(k, 0), (k, 63)], fill=hexc('#C8C6C0'), width=1); d.line([(0, k), (63, k)], fill=hexc('#C8C6C0'), width=1)
    for x0, y0 in ((2, 2), (34, 2), (2, 34), (34, 34)): d.line([(x0, y0), (x0 + 10, y0)], fill=hexc('#FFFFFF'), width=1)
    img.save(P('Terrain', 'Azulejo.png'))

def filth_escamas():
    for k in range(3):
        c = Canvas(64, 64); random.seed(30 + k)
        for _ in range(9):
            x, y = random.randint(10, 54), random.randint(10, 54)
            c.ell((x - 4, y - 3, x + 4, y + 3), SILVER[random.randint(1, 2)])
        c.finish(outline=1, path=P('Filth', 'Escamas', f'Escamas_{"abc"[k]}.png'))

def filth_cebola():
    for k in range(3):
        c = Canvas(64, 64); random.seed(40 + k)
        for _ in range(4):
            x, y, r = random.randint(14, 50), random.randint(14, 50), random.randint(7, 11)
            c.arc((x - r, y - r, x + r, y + r), 0, 360, '#E8DCE8', 3); c.arc((x - r + 3, y - r + 3, x + r - 3, y + r - 3), 30, 300, '#B48AB4', 2)
        c.finish(outline=1, path=P('Filth', 'Cebola', f'Cebola_{"abc"[k]}.png'))

for f in (pao_conduto, sardinhas, alface, folha, canastra, frango, bolo, prata_altar, tocha, mosquete, azulejo, filth_escamas, filth_cebola): f()
for n, l in ((1, 'a'), (2, 'b'), (3, 'c')): sardinhas_pao(n, l)
for k in ('Boi', 'Porco'): carcaca(k)
for f in ('south', 'north', 'east'): chapeu(f); ouro(f)

# ================= D 组：粒子（白/浅灰单色，def 着色） =================
def fleck(name, w=128, h=128):
    return Canvas(w, h), (lambda c: c.finish(path=P('Flecks', f'{name}.png')))

c, done = fleck('Assobio')
c.ell((26, 54, 46, 74), W); c.ell((31, 59, 41, 69), '#9A9A9A')
for k, y in enumerate((40, 64, 88)): c.arc((48 + k * 4, y - 22, 108, y + 22), 300, 60, W, 6)
done(c)
c, done = fleck('Urro')
for r in (18, 34, 50): c.arc((64 - r, 70 - r, 64 + r, 70 + r), 180, 360, W, 8)
done(c)
c, done = fleck('Bofetada')
star = []
for k in range(16):
    r = 54 if k % 2 == 0 else 26; a = math.radians(k * 22.5)
    star.append((64 + r * math.cos(a), 64 + r * math.sin(a)))
c.poly(star, W)
c.poly([(52, 52), (58, 40), (62, 52), (66, 38), (70, 52), (74, 42), (76, 56), (82, 52), (78, 72), (56, 74)], G)    # 小手
done(c)

# 衬线数字：用 DejaVu Serif Bold 画，再描边
def numeral(name, text, size=96, canvas=128):
    c = Canvas(canvas, canvas)
    try: font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf', size * 2)
    except Exception: font = ImageFont.load_default()
    bbox = c.d.textbbox((0, 0), text, font=font)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    c.d.text(((canvas * 2 - tw) / 2 - bbox[0], (canvas * 2 - th) / 2 - bbox[1]), text, font=font, fill=hexc(W))
    c.finish(path=P('Flecks', f'{name}.png'))

numeral('Num_V', 'V')
for n in range(1, 10): numeral(f'Num_{n}', str(n))
numeral('Num_7_Grande', '7', size=210, canvas=256)

for frame in (0, 1):                                    # 臭虫 32×32，虫身约 10px
    c = Canvas(32, 32)
    for k, y in enumerate((12, 16, 20)):
        dx = 2 if (k + frame) % 2 else -1
        c.line([(16, y), (8, y + dx)], G, 1); c.line([(16, y), (24, y - dx)], G, 1)
    c.ell((11, 10, 21, 23), W); c.ell((13, 7, 19, 12), W)
    c.finish(outline=1, path=P('Flecks', f'Percevejo_{frame}.png'))

c, done = fleck('Rosario')
for k in range(24):
    a = math.radians(k * 15 + 90); x, y = 64 + 36 * math.cos(a), 56 + 36 * math.sin(a)
    if k in (0,): continue
    c.ell((x - 5, y - 5, x + 5, y + 5), W)
c.line([(64, 92), (64, 104)], W, 3); c.rect((61, 102, 67, 124), W); c.rect((55, 108, 73, 113), W)
done(c)
c, done = fleck('Aroma')
for k, x in enumerate((44, 64, 84)):
    pts = [(x + 10 * math.sin(t / 6 + k), 112 - t * 4) for t in range(0, 22)]
    c.line(pts, W, 4); c.ell((pts[-1][0] - 5, pts[-1][1] - 5, pts[-1][0] + 5, pts[-1][1] + 5), W)
done(c)
c, done = fleck('Vela_Coracao')                         # 原色，不着色
c.poly([(64, 120), (30, 86), (34, 66), (50, 62), (64, 74), (78, 62), (94, 66), (98, 86)], '#A8343E')
c.rect((56, 30, 72, 76), '#EEE2C0'); c.rect((56, 30, 60, 76), '#FFF6DC')
c.line([(64, 30), (64, 24)], '#1A1614', 2); c.poly([(64, 6), (70, 18), (64, 24), (58, 18)], '#F0B040')
done(c)
c, done = fleck('Golfinho')
body = [(14, 86), (30, 60), (58, 44), (90, 46), (110, 62), (118, 76), (104, 72), (88, 64), (60, 64), (36, 80), (26, 98)]
c.poly(body, W); c.poly([(58, 46), (70, 30), (74, 46)], W); c.poly([(14, 86), (2, 80), (8, 98), (26, 98)], W)
c.line([(36, 62), (60, 50), (88, 50)], '#FFFFFF', 3)
done(c)
c, done = fleck('Brilho_Agua')
c.poly([(64, 20), (72, 56), (108, 64), (72, 72), (64, 108), (56, 72), (20, 64), (56, 56)], W)
done(c)
c, done = fleck('Cabo', 128, 256)
pts = [(64 + 34 * math.sin(t / 12), 12 + t * 2.3) for t in range(0, 101)]
c.line(pts, G, 12); c.line([(x - 3, y) for x, y in pts], W, 3)
done(c)
c, done = fleck('Cruz_Bencao')
c.rect((60, 14, 68, 116), W); c.rect((38, 38, 90, 46), W)
for k in range(12):
    a = math.radians(k * 30); c.line([(64 + 50 * math.cos(a), 52 + 50 * math.sin(a)), (64 + 60 * math.cos(a), 52 + 60 * math.sin(a))], G, 3)
done(c)
c, done = fleck('Gota')
c.poly([(64, 34), (82, 74), (64, 96), (46, 74)], W); c.ell((46, 60, 82, 96), W)
done(c)
c, done = fleck('Sino')
c.poly([(44, 84), (48, 50), (64, 36), (80, 50), (84, 84)], W); c.rect((40, 82, 88, 90), W)
c.ell((58, 88, 70, 100), G); c.rect((60, 18, 68, 38), G)
c.arc((86, 40, 118, 96), 300, 60, W, 4); c.arc((10, 40, 42, 96), 120, 240, W, 4)
done(c)
print('done')
