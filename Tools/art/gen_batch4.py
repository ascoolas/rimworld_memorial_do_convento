"""第四批（全剧核心复用资产）贴图。规格：/mnt/project-files/art/贴图规格_第四批_全剧核心资产.md
运行：python3 gen_batch4.py <Textures/MemorialDirector 目录>
大鸟只出朝北（头朝上）的图，其他朝向由导演 Mod 整体旋转。"""
import sys, os, math, random
from artkit import Canvas, rot, hexc
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

TAR = ('#141416', '#26262C', '#44444E'); VIME = ('#6E5428', '#A8884A', '#D2B474')
CHAPA = ('#3A3A40', '#62626C', '#9696A0'); AMBER = ('#8A4E0E', '#D88A1E', '#F6C25A')
MARBLE = ('#B8B4AC', '#E6E2DA', '#FAF8F4'); DRY = ('#4A3A28', '#7A6448', '#9E8868')
LEAF = ('#2E4A28', '#4E7A3A', '#7AA05A'); BERRY = ('#1E1028', '#3A1E44', '#F0E0E8')
WOOD = ('#3E2A1C', '#5A3E28', '#7A5A3A'); ROT = '#2A2018'; GOLD = ('#7A5A1E', '#C09A3A', '#F0D278')
LINEN = ('#B8B4A8', '#E0DCD0', '#F6F4EC'); CLOUD = '#2A2430'

C = 640                       # 大鸟画布中心（1280 画布，128px/格）
def cell(dx, dz): return (C + dx * 128, C - dz * 128)     # 格坐标 → 像素（z 向上）

# 船身贝壳轮廓：前窄、中间最宽、船尾收圆，边缘起伏（船头在 z=+3，船尾在 z=-3.5）
def half_width(z):
    t = min(1, max(0, (3.0 - z) / 6.5))
    return 1.45 * math.sin(math.pi * (0.12 + 0.8 * t)) ** 0.7

def shell_outline(scale=1.0):
    pts = []
    for i in range(0, 41):
        t = i / 40                                 # 0 = 船头，1 = 船尾
        z = 3.0 - 6.5 * t
        w = half_width(z) + 0.05 * math.sin(t * 40)   # 扇贝起伏
        pts.append(cell(w * scale, z))
    back = [cell(-x, z) for x, z in []]
    left = [(2 * C - x, y) for x, y in reversed(pts)]
    return pts + left

def shell_ribs(c, n=7, full=True):
    for k in range(n):
        f = -1 + 2 * k / (n - 1)
        pts = [cell(f * half_width(z) * 0.92, z) for z in [3 - 0.25 * j for j in range(27)]]
        if not full: pts = pts[:14]
        c.line(pts, CHAPA[1], 6)

def weave(c, box, color, step=14):
    """编织纹：只画在已经有颜色的地方（裁到形状里）。"""
    from PIL import ImageChops
    x0, y0, x1, y1 = box
    layer = Image.new('RGBA', c.img.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    for y in range(int(y0), int(y1), step):
        for x in range(int(x0) + (y // step % 2) * step // 2, int(x1), step):
            d.line([(x * 2, y * 2), ((x + 6) * 2, (y + 6) * 2)], fill=hexc(color), width=4)
    layer.putalpha(ImageChops.multiply(layer.getchannel('A'), c.img.getchannel('A')))
    c.img = Image.alpha_composite(c.img, layer); c.d = ImageDraw.Draw(c.img)

def deck(c, rotten=False, half=False):
    zs = [2.2 - 0.32 * j for j in range(18)]
    if half: zs = zs[9:]
    for z in zs:
        w = half_width(z) * 0.78
        (x0, y0), (x1, _) = cell(-w, z), cell(w, z)
        c.rect((x0, y0 - 18, x1, y0 + 18), WOOD[1]); c.line([(x0, y0 + 18), (x1, y0 + 18)], WOOD[0], 2)
    if rotten:
        random.seed(20)
        for z in (1.6, 0.0, -1.3, -2.2):
            x = random.uniform(-0.5, 0.3); (px, py) = cell(x, z)
            c.rect((px, py - 18, px + 90, py + 18), ROT)
            c.line([(px + 10, py - 10), (px + 40, py + 2), (px + 70, py - 6)], '#120E0A', 3)
    if not half:                                   # 太阳和月亮木板（全剧母题）
        (px, py) = cell(0, -2.45)
        c.rect((px - 70, py - 22, px + 70, py + 22), '#8A6440')
        c.ell((px - 52, py - 14, px - 24, py + 14), '#F0C040')
        c.ell((px + 22, py - 14, px + 50, py + 14), LINEN[2]); c.ell((px + 30, py - 16, px + 56, py + 10), '#8A6440')

def sphere(c, dx, dz):
    (x, y) = cell(dx, dz); r = 56
    c.rect((x - 8, y - r - 10, x + 8, y + r + 10), CHAPA[0])               # 铁架
    c.ell((x - r, y - r, x + r, y + r), AMBER[1]); c.ell((x - r + 10, y - r + 10, x + r - 6, y + r - 6), AMBER[2])
    c.ell((x - r + 6, y - r + 8, x + r - 14, y + r - 12), AMBER[1])
    c.arc((x - r + 12, y - r + 12, x + 8, y + 12), 200, 260, '#FFF6E0', 6)   # 月牙高光

def bellows(c):
    (x, y) = cell(0, -2.0)
    c.poly([(x - 34, y - 30), (x + 34, y - 30), (x + 44, y + 40), (x - 44, y + 40)], '#6A4A2C')
    for k in range(3): c.line([(x - 40 + k * 4, y - 16 + k * 16), (x + 40 - k * 4, y - 16 + k * 16)], '#3E2A1C', 3)
    for sx in (-1, 1): c.rect((x + sx * 52 - 8, y + 10, x + sx * 52 + 8, y + 26), CHAPA[1])   # 脚镫
    c.line([(x, y - 30), (x, y - 200)], CHAPA[1], 8)                                       # 风管

def mast(c):
    (x, y) = cell(0, 1.0); c.ell((x - 18, y - 18, x + 18, y + 18), WOOD[0])

def rudder(c):
    (x, y) = cell(0, -3.6)
    c.poly([(x - 20, y - 20), (x + 20, y - 20), (x + 70, y + 90), (x - 70, y + 90)], VIME[1])
    weave(c, (x - 60, y, x + 60, y + 80), VIME[0], 16)
    for k in (-1, 0, 1): c.line([(x, y - 16), (x + k * 60, y + 88)], CHAPA[1], 4)

def wires(c):
    random.seed(7)
    pts = shell_outline()
    for i in range(0, len(pts), 2):
        x, y = pts[i]; a = math.atan2(y - C, x - C) + random.uniform(-0.4, 0.4)
        L = random.randint(14, 26)
        c.line([(x, y), (x + L * math.cos(a), y + L * math.sin(a))], CHAPA[2], 3)

def casco(state):
    c = Canvas(1280, 1280)
    outline = shell_outline()
    if state == 'Esqueleto_1':
        # 半个篮子：只有船身后半的编藤，前半只有肋线，到处戳着铁丝头
        back = [p for p in outline if p[1] > C - 40]
        c.poly(back, VIME[1]); weave(c, (C - 220, C - 40, C + 220, C + 460), VIME[0])
        shell_ribs(c, 7, True)
        c.line(outline + [outline[0]], CHAPA[1], 6)
        wires(c)
    else:
        c.poly(outline, VIME[1]); weave(c, (C - 230, C - 420, C + 230, C + 470), VIME[0])
        shell_ribs(c, 7, True)
        c.line(outline + [outline[0]], CHAPA[1], 8)                          # 船舷铁片包边
        deck(c, rotten=(state == 'Podre'), half=(state == 'Esqueleto_2'))
        mast(c); rudder(c)
        if state != 'Esqueleto_2':
            sphere(c, -1.0, 0.0); sphere(c, 1.0, 0.0); bellows(c)
        else:
            wires(c)
    c.finish(path=P('Props', 'Passarola', f'Passarola_Casco_{state}.png'))

for s in ('Esqueleto_1', 'Esqueleto_2', 'Completa', 'Podre'): casco(s)

def sombra():
    img = Image.new('RGBA', (1280, 1280), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.polygon(shell_outline(), fill=(0, 0, 0, 255))
    for sx in (-1, 1):                              # 两翼
        d.polygon([cell(sx * 1.4, 1.0), cell(sx * 3.0, 1.6), cell(sx * 3.0, -1.2), cell(sx * 1.4, -1.6)], fill=(0, 0, 0, 255))
    d.ellipse([cell(-0.25, 4.6)[0], cell(0, 4.6)[1], cell(0.25, 4.6)[0], cell(0, 3.0)[1]], fill=(0, 0, 0, 255))
    img = img.filter(ImageFilter.GaussianBlur(6))
    img.save(P('Props', 'Passarola', 'Passarola_Sombra.png'))

sombra()

# 翅膀：画布 256×512（2×4 格），翼根在画布右边（左翼）；右翼镜像
def asa(bones_only):
    c = Canvas(256, 512)
    root = (236, 256)
    tip = [(24, 70), (8, 200), (20, 360), (60, 470)]
    shape = [(236, 120), (130, 60), (24, 70), (8, 200), (20, 360), (60, 470), (150, 450), (236, 380)]
    if not bones_only:
        c.poly(shape, VIME[1]); weave(c, (10, 60, 236, 470), VIME[0], 16)
        c.line(shape + [shape[0]], CHAPA[1], 5)
    for t in tip: c.line([root, t], CHAPA[1], 8)
    c.line([root, (236, 120)], CHAPA[1], 8); c.line([root, (236, 380)], CHAPA[1], 8)
    img = c.finish()
    name = 'Asa_Osso' if bones_only else 'Asa'
    img.save(P('Props', 'Passarola', f'Passarola_{name}_L.png'))
    img.transpose(Image.FLIP_LEFT_RIGHT).save(P('Props', 'Passarola', f'Passarola_{name}_R.png'))

asa(False); asa(True)

# 头颈：画布 256×256（2×2 格），颈根在画布底部中央
def cabeca(ninho=False):
    c = Canvas(256, 256)
    neck = [(128, 250), (120, 200), (128, 150), (146, 110), (140, 76)]
    c.line(neck, VIME[1], 30); c.line([(x - 8, y) for x, y in neck], VIME[2], 6)
    c.ell((106, 36, 168, 92), VIME[1]); c.ell((114, 42, 150, 66), VIME[2])           # 头
    c.poly([(146, 46), (196, 34), (204, 44), (186, 52), (154, 64)], CHAPA[1])         # 嘴（铁）
    c.poly([(196, 34), (210, 42), (204, 50)], CHAPA[0])                               # 嘴钩
    c.ell((134, 50, 144, 60), '#141416')
    if ninho:                                                                          # 脑袋像吊起来的鸟窝
        random.seed(31)
        for _ in range(26):
            a = random.uniform(0, math.pi * 2); r = random.uniform(30, 52)
            x, y = 136 + r * math.cos(a), 62 + r * math.sin(a)
            c.line([(x, y), (x + random.randint(-30, 30), y + random.randint(-20, 20))], random.choice(LEAF + DRY[:2]), 4)
    c.finish(path=P('Props', 'Passarola', 'Passarola_Cabeca' + ('_Ninho' if ninho else '') + '.png'))

cabeca(); cabeca(True)

def teto(burnt=False):
    c = Canvas(1280, 1280)
    x0, y0 = cell(-1.25, 2.4); x1, y1 = cell(1.25, -1.9)
    c.rect((x0, y0, x1, y1), (0, 0, 0, 0))
    lines = []
    for k in range(-20, 21):
        lines.append([(x0 + k * 40, y0), (x0 + k * 40 + (y1 - y0), y1)])
        lines.append([(x1 - k * 40, y0), (x1 - k * 40 - (y1 - y0), y1)])
    layer = Image.new('L', (1280 * 2, 1280 * 2), 0); d = ImageDraw.Draw(layer)
    for ln in lines: d.line([(p[0] * 2, p[1] * 2) for p in ln], fill=255, width=4)
    mask = Image.new('L', layer.size, 0); ImageDraw.Draw(mask).rounded_rectangle([x0 * 2, y0 * 2, x1 * 2, y1 * 2], radius=120, fill=255)
    if burnt: ImageDraw.Draw(mask).polygon([(x1 * 2, y0 * 2), (x1 * 2, (y0 + 360) * 2), ((x1 - 260) * 2, y0 * 2)], fill=0)
    from PIL import ImageChops
    net = ImageChops.multiply(layer, mask)
    col = Image.new('RGBA', layer.size, hexc(CHAPA[1])); col.putalpha(net)
    c.img = Image.alpha_composite(c.img, col); c.d = ImageDraw.Draw(c.img)
    c.d.rounded_rectangle([x0 * 2, y0 * 2, x1 * 2, y1 * 2], radius=120, outline=hexc(CHAPA[0]), width=10)
    random.seed(11)
    for k in range(10):                                            # 挂着的小琥珀球
        x = x0 + 50 + (k % 5) * ((x1 - x0 - 100) / 4); y = y0 + 90 + (k // 5) * ((y1 - y0) - 180)
        if burnt and x > x1 - 200 and y < y0 + 300: continue
        c.line([(x, y - 22), (x, y)], CHAPA[1], 2); c.ell((x - 13, y - 4, x + 13, y + 22), AMBER[1]); c.ell((x - 8, y, x - 1, y + 7), AMBER[2])
    if burnt:
        c.line([(x1 - 40, y0 + 380), (x1 - 300, y0 + 20)], '#2A2220', 14)
    c.finish(path=P('Props', 'Passarola', 'Passarola_Teto' + ('_Queimado' if burnt else '') + '.png'))

teto(); teto(True)

def vela(opened):
    c = Canvas(1280, 1280)
    if opened:   # 黑帆整张张开，盖住顶棚和琥珀
        x0, y0 = cell(-1.45, 2.6); x1, y1 = cell(1.45, -2.1)
        c.rect((x0, y0, x1, y1), TAR[1], r=40)
        for k in range(1, 5): c.line([(x0 + k * (x1 - x0) / 5, y0 + 10), (x0 + k * (x1 - x0) / 5, y1 - 10)], TAR[0], 3)   # 缝线
        random.seed(5)
        for _ in range(9):
            x, y = random.uniform(x0 + 40, x1 - 120), random.uniform(y0 + 40, y1 - 80)
            c.poly([(x, y), (x + random.randint(40, 90), y + random.randint(-10, 10)), (x + random.randint(30, 70), y + random.randint(20, 40))], TAR[2])
    else:        # 收拢：卷在帆柱横杆上
        (x, y) = cell(0, 1.0)
        c.line([(x - 200, y), (x + 200, y)], TAR[1], 36); c.line([(x - 200, y - 8), (x + 200, y - 8)], TAR[2], 6)
        for k in range(-3, 4): c.line([(x + k * 55, y - 18), (x + k * 55 + 6, y + 18)], TAR[0], 3)
    c.ell((C - 18, cell(0, 1.0)[1] - 18, C + 18, cell(0, 1.0)[1] + 18), WOOD[0])
    c.finish(path=P('Props', 'Passarola', 'Passarola_Vela_' + ('Aberta' if opened else 'Recolhida') + '.png'))

vela(False); vela(True)

def camuflagem(kind):
    c = Canvas(1280, 1280)
    random.seed(17)
    cols = DRY if kind == 'Seca' else LEAF
    for _ in range(170):
        z = random.uniform(-3.2, 2.8); w = half_width(z)
        x = random.uniform(-w - 0.2, w + 0.2)
        (px, py) = cell(x, z); a = random.uniform(0, math.pi); L = random.randint(60, 150)
        c.line([(px, py), (px + L * math.cos(a), py + L * math.sin(a))], cols[random.randint(0, 1)], random.choice((3, 4, 6)))
        if kind != 'Seca' and random.random() < 0.6:
            lx, ly = px + L * 0.6 * math.cos(a), py + L * 0.6 * math.sin(a)
            c.ell((lx - 12, ly - 7, lx + 12, ly + 7), LEAF[random.randint(1, 2)])
    if kind != 'Seca':
        for _ in range(26):                                         # 黑莓和小白花
            (px, py) = cell(random.uniform(-1.6, 1.6), random.uniform(-3, 2.6))
            if random.random() < 0.6: c.ell((px - 8, py - 8, px + 8, py + 8), BERRY[1])
            else: c.ell((px - 7, py - 7, px + 7, py + 7), BERRY[2])
    c.finish(outline=2, path=P('Props', 'Passarola', f'Passarola_Camuflagem_{kind}.png'))

camuflagem('Seca'); camuflagem('Verde')

def nuvem(name, size=128):
    c = Canvas(size, size); s = size / 128
    for x, y, r in ((64, 66, 34), (40, 58, 18), (88, 58, 18), (50, 88, 18), (80, 90, 18), (64, 36, 16)):
        c.ell(((x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s), '#BEBEC6')
    c.ell((52 * s, 54 * s, 76 * s, 78 * s), '#8A8A94')
    img = c.finish(outline=0)
    img.save(P(*name))

# 琥珀球里的云改由 gen_e06_vontade_esfera.py 画（2026-12-29）

# 远景：64px/格，头朝东
def longe():
    base = Image.new('RGBA', (1280, 1280), (0, 0, 0, 0))
    d = P('Props', 'Passarola', '')
    for f in ('Passarola_Casco_Completa', 'Passarola_Teto', 'Passarola_Vela_Recolhida'):
        base.alpha_composite(Image.open(os.path.join(d, f + '.png')).convert('RGBA'))
    for side, x in (('L', C - 2.25 * 128 - 128), ('R', C + 2.25 * 128 - 128)):
        w = Image.open(os.path.join(d, f'Passarola_Asa_{side}.png')).convert('RGBA'); base.alpha_composite(w, (int(x), int(C - 256 - 0.0)))
    h = Image.open(os.path.join(d, 'Passarola_Cabeca.png')).convert('RGBA'); base.alpha_composite(h, (C - 128, int(C - 3.75 * 128 - 128)))
    base.rotate(-90).resize((640, 640), Image.LANCZOS).save(P('Props', 'Passarola', 'Passarola_Longe_east.png'))

# 材料堆、图纸
def materials():
    c = Canvas(128, 128); c.ell((20, 40, 108, 96), LINEN[1]); c.arc((36, 50, 92, 86), 0, 360, LINEN[0], 3); c.arc((50, 58, 78, 78), 0, 360, LINEN[0], 3)
    c.finish(path=P('Props', 'Material', 'Material_Lona.png'))
    c = Canvas(128, 128)
    for k in range(6): c.line([(14, 52 + k * 6), (114, 40 + k * 6)], WOOD[2 if k % 2 else 1], 6)
    c.line([(40, 46), (40, 86)], VIME[0], 4); c.line([(90, 40), (90, 80)], VIME[0], 4)
    c.finish(path=P('Props', 'Material', 'Material_Ripa.png'))
    c = Canvas(128, 128)
    for k in range(9): c.arc((30 + k * 2, 34 + k * 2, 98 - k * 2, 94 - k * 2), k * 40, k * 40 + 300, CHAPA[1 + k % 2], 3)
    c.finish(path=P('Props', 'Material', 'Material_Arame.png'))
    c = Canvas(128, 128)
    for k in range(5): c.poly([(22, 80 - k * 7), (96, 70 - k * 7), (108, 84 - k * 7), (34, 94 - k * 7)], CHAPA[1 + k % 2])
    c.finish(path=P('Props', 'Material', 'Material_Chapa.png'))
    c = Canvas(128, 128)
    for k in range(8): c.line([(16, 70 + (k - 4) * 4), (112, 60 + (k - 4) * 5)], VIME[1 + k % 2], 4)
    for x in (44, 86): c.line([(x, 44), (x - 4, 90)], VIME[0], 6)
    c.finish(path=P('Props', 'Material', 'Material_Vime.png'))
    c = Canvas(256, 128)
    c.rect((10, 14, 246, 114), '#E2D2A8'); c.rect((10, 14, 246, 22), '#F0E2BE')
    B = '#6E4828'
    c.arc((60, 40, 180, 100), 0, 180, B, 3); c.line([(60, 70), (180, 70)], B, 2)
    c.line([(180, 70), (200, 48), (214, 50)], B, 3); c.line([(120, 70), (120, 32)], B, 2)
    c.poly([(120, 34), (160, 44), (120, 60)], B); c.arc((84, 28, 156, 52), 180, 360, B, 2)
    c.finish(path=P('Props', 'Material', 'Desenho_Passarola.png'))

materials()

# ================= 2. 悔罪服、尖帽、大蜡烛 =================
YEL = '#D8B83A'; RED = '#A82A22'; FIRE = '#C84A1E'; GREY = '#6E6A64'
BODY = {'Male': (34, 94, 30, 112), 'Female': (38, 90, 30, 112), 'Thin': (40, 88, 30, 112), 'Hulk': (24, 104, 28, 114), 'Fat': (22, 106, 30, 114)}

def flame(c, x, y, h, down, col):
    s = -1 if down else 1
    c.poly([(x - h * 0.35, y), (x, y - s * h), (x + h * 0.35, y), (x, y - s * h * 0.25)], col)

def devil(c, x, y):
    c.ell((x - 6, y - 4, x + 6, y + 10), '#141416'); c.ell((x - 5, y - 12, x + 5, y - 2), '#141416')
    c.poly([(x - 5, y - 10), (x - 8, y - 18), (x - 2, y - 11)], '#141416'); c.poly([(x + 5, y - 10), (x + 8, y - 18), (x + 2, y - 11)], '#141416')
    c.line([(x + 6, y + 8), (x + 14, y + 12), (x + 12, y + 4)], '#141416', 2)

def sambenito(kind, body, facing):
    x0, x1, y0, y1 = BODY[body]
    if facing == 'east': x0, x1 = 64 - (x1 - x0) * 0.32, 64 + (x1 - x0) * 0.32
    c = Canvas(128, 128)
    base = GREY if kind == 'Samarra' else YEL
    c.poly([(x0 + 6, y0), (x1 - 6, y0), (x1, y1), (x0, y1)], base)
    c.erase([(56, y0 - 2), (72, y0 - 2), (68, y0 + 8), (60, y0 + 8)])        # 领口
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2 + 6
    hw, hh = (x1 - x0) / 2 - 8, (y1 - y0) / 2 - 8
    if kind == 'Aspa':
        c.line([(cx - hw, cy - hh), (cx + hw, cy + hh)], RED, 9); c.line([(cx + hw, cy - hh), (cx - hw, cy + hh)], RED, 9)
    elif kind == 'FogoRevolto':
        for k in range(-1, 2):
            flame(c, cx + k * hw * 0.6, cy - hh * 0.3, 26, True, FIRE); flame(c, cx + k * hw * 0.6 + 6, cy - hh * 0.3, 16, True, '#E8A040')
    else:
        c.ell((cx - 8, cy - 10, cx + 8, cy + 6), '#E0B490')                  # 人头
        for k in range(5):
            a = math.pi * (0.15 + 0.7 * k / 4); flame(c, cx + 20 * math.cos(a) * 1.3, cy + 26 - 6 * math.sin(a), 22, False, FIRE)
        if facing != 'east':
            devil(c, cx - hw + 6, cy - hh + 8); devil(c, cx + hw - 8, cy + hh - 10)
    c.finish(path=P('Apparel', 'Sambenito', f'Sambenito_{kind}_{body}_{facing}.png'))

for kind in ('Aspa', 'FogoRevolto', 'Samarra'):
    for body in BODY:
        for f in ('south', 'north', 'east'): sambenito(kind, body, f)

def carocha(kind, facing):
    c = Canvas(128, 128)
    base = GREY if kind == 'Samarra' else YEL
    tipx = 72 if facing != 'north' else 58                                    # 帽尖略歪
    c.poly([(tipx, 4), (88, 56), (40, 56)], base)
    c.line([(40, 56), (88, 56)], '#4A4440', 3)
    if kind == 'Aspa':
        c.line([(52, 24), (78, 50)], RED, 5); c.line([(78, 24), (52, 50)], RED, 5)
    elif kind == 'FogoRevolto':
        flame(c, 56, 30, 18, True, FIRE); flame(c, 74, 34, 16, True, FIRE)
    else:
        flame(c, 54, 52, 20, False, FIRE); flame(c, 74, 52, 22, False, FIRE); devil(c, 64, 30)
    c.finish(path=P('Apparel', 'Carocha', f'Carocha_{kind}_{facing}.png'))

for kind in ('Aspa', 'FogoRevolto', 'Samarra'):
    for f in ('south', 'north', 'east'): carocha(kind, f)

def cirio(name, wax):
    c = Canvas(128, 256)
    c.rect((56, 40, 72, 250), wax); c.rect((56, 40, 61, 250), '#FFFFFF' if wax != '#3E6A3A' else '#5E8A5A')
    c.line([(64, 40), (64, 30)], '#1A1614', 3); c.poly([(64, 4), (72, 22), (64, 32), (56, 22)], '#F0B040'); c.poly([(64, 14), (67, 22), (64, 28), (61, 22)], '#FFF0B0')
    c.finish(path=P('Weapons', f'{name}.png'))

cirio('Cirio', '#EEE2C0'); cirio('Cirio_Verde', '#3E6A3A')

# ================= 3. 大键琴（翼形，2×3），画布 384，朝北：键盘在南端 =================
def cravo(opened, lacquer, name):
    c = Canvas(384, 384)
    curve = [(254 - 104 * (1 - math.cos(t * math.pi / 2)), 230 - 200 * math.sin(t * math.pi / 2)) for t in [k / 12 for k in range(13)]]
    body = [(130, 352), (254, 352)] + curve + [(136, 30), (130, 40)]          # 一边直、一边弧形收窄的翼形
    c.poly(body, lacquer); c.line(body + [body[0]], GOLD[1], 4)
    for x, y in ((140, 350), (244, 350), (150, 60)): c.rect((x - 6, y - 6, x + 6, y + 6), '#2A1C12')   # 弯腿脚
    c.rect((136, 316, 248, 346), '#D8C08A')                                                   # 键盘（黄杨白键）
    for x in range(140, 248, 8): c.line([(x, 318), (x, 344)], '#8E7A50', 1)
    for x in range(144, 244, 16): c.rect((x, 318, x + 5, 332), '#1A1414')
    if opened:
        inner = [(140, 306), (244, 306)] + [(x - 10 * (x > 150), y + 8) for x, y in curve[:-1]] + [(140, 52)]
        c.poly(inner, '#C9A06A')
        for k in range(11): c.line([(146 + k * 8, 300), (146 + k * 3, 60 + k * 14)], '#E8ECF0', 1)       # 琴弦
        lid = [(254, 300), (360, 250), (360, 40), (300, 12), (254, 30)]                          # 掀起的盖子 + 内侧风景画
        c.poly(lid, '#3E6A4A'); inner_lid = [(262, 286), (350, 244), (350, 52), (300, 26), (262, 40)]
        c.poly(inner_lid, '#9CC8E8')
        c.poly([(262, 200), (300, 150), (350, 190), (350, 244), (262, 286)], '#4E7A3A')
        c.poly([(262, 240), (320, 200), (350, 230), (350, 244), (262, 286)], '#2E5A2E')
        c.ell((290, 80, 330, 100), '#FFFFFF')
    else:
        c.line([(150, 120), (240, 120)], '#000000' if False else GOLD[1], 2)
    img = c.finish()
    img.save(P('Props', 'Cravo', f'{name}_north.png'))
    img.rotate(-90).save(P('Props', 'Cravo', f'{name}_east.png'))
    img.rotate(180).save(P('Props', 'Cravo', f'{name}_south.png'))
    img.rotate(90).save(P('Props', 'Cravo', f'{name}_west.png'))

for lac, suf in (('#2E4A38', ''), ('#7A1E28', '_Vermelho')):
    cravo(False, lac, 'Cravo' + suf + '_Fechado'); cravo(True, lac, 'Cravo' + suf + '_Aberto')

c = Canvas(128, 128)
c.rect((30, 40, 98, 90), '#7A1E28', r=10); c.rect((30, 40, 98, 50), '#A8343E', r=8)
for x, y in ((34, 92), (90, 92)): c.rect((x, y, x + 6, y + 14), '#2A1C12')
c.finish(path=P('Props', 'Cravo', 'Banco_Cravo.png'))

# ================= 4. 琥珀玻璃瓶 + 意志密云 =================
def frasco(state):
    c = Canvas(128, 128)
    glass = (200, 216, 224, 110)
    c.ell((40, 54, 88, 104), glass); c.rect((56, 30, 72, 58), glass)
    c.poly([(48, 92), (62, 84), (78, 88), (82, 98), (56, 102)], AMBER[1])                # 瓶底琥珀
    c.poly([(56, 90), (64, 86), (70, 90), (62, 94)], AMBER[2])
    c.arc((42, 56, 86, 102), 0, 360, '#C8D8E0', 3); c.line([(56, 30), (56, 58)], '#C8D8E0', 3); c.line([(72, 30), (72, 58)], '#C8D8E0', 3)
    c.line([(48, 66), (46, 82)], '#FFFFFF', 3)
    if state in ('Fechado', 'Embrulhado'): c.rect((55, 20, 73, 34), '#8E6A42', r=3)
    if state == 'Embrulhado':
        c.poly([(34, 58), (94, 58), (96, 108), (32, 108)], '#A89070')
        for y in (70, 86, 100): c.line([(36, y), (92, y - 4)], '#7A6448', 2)
        c.line([(52, 56), (76, 60)], '#6E5E44', 4)
    c.finish(path=P('Props', 'Frasco', f'Frasco_{state}.png'))

for s in ('Aberto', 'Fechado', 'Embrulhado'): frasco(s)
nuvem(('Props', 'Frasco', 'Frasco_Nuvem.png'))

c = Canvas(128, 128)
for x, y, r in ((64, 64, 30), (40, 58, 16), (88, 60, 16), (54, 86, 15), (78, 86, 15), (60, 38, 14), (74, 40, 12)):
    c.ell((x - r, y - r, x + r, y + r), '#C8C8D0')
c.ell((50, 50, 78, 78), '#9A9AA4')
c.finish(path=P('Flecks', 'Vontade.png'))
img = Image.new('RGBA', (256, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
for k in range(40):
    t = k / 39; r = 4 + 20 * t; x = 10 + 220 * t
    d.ellipse([x - r, 32 - r, x + r, 32 + r], fill=(200, 200, 208, int(30 + 140 * t)))
img.filter(ImageFilter.GaussianBlur(3)).save(P('Flecks', 'Vontade_Rasto.png'))

# ================= 5. 巨石、印度船平板车、牛轭 =================
def pedra(name, lavrada):
    c = Canvas(640, 640)
    x0, y0, x1, y1 = 40, 240, 600, 400                                   # 顶面（5×2 格内）
    if lavrada: x0, y0, x1, y1 = 60, 252, 580, 390
    rough = [] if lavrada else [(x0 + 20, y0 - 6), (x1 - 40, y0 + 4), (x1 + 4, y0 + 30), (x1 - 6, y1 - 10), (x0 + 30, y1 + 6), (x0 - 4, y1 - 30)]
    top = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)] if lavrada else [(x0, y0 + 10), (x0 + 20, y0 - 6), (x1 - 40, y0 + 4), (x1, y0 + 14), (x1 + 4, y0 + 30), (x1 - 6, y1 - 10), (x0 + 30, y1 + 6), (x0 - 4, y1 - 30)]
    front = [(p[0], p[1]) for p in top if p[1] > (y0 + y1) / 2]
    c.poly([(x0 - 4, y1 - 30), (x1, y1 - 10), (x1, y1 + 50), (x0, y1 + 46)], MARBLE[0])                 # 前侧面（厚度）
    c.poly(top, MARBLE[1])
    random.seed(19 if not lavrada else 21)
    for _ in range(6 if not lavrada else 3):
        x = random.randint(x0 + 40, x1 - 120); y = random.randint(y0 + 20, y1 - 30)
        c.line([(x, y), (x + random.randint(60, 140), y + random.randint(-14, 14))], MARBLE[0], 2)
    if not lavrada:
        for _ in range(14):
            x = random.choice([random.randint(x0, x0 + 30), random.randint(x1 - 30, x1)]); y = random.randint(y0, y1)
            c.line([(x, y), (x + random.randint(-8, 8), y + 10)], MARBLE[0], 2)
    else:
        c.line([(x0 + 10, y0 + 8), (x1 - 10, y0 + 8)], MARBLE[2], 3)
    c.finish(path=P('Props', 'Pedra', f'{name}.png'))

pedra('Pedra_Mae', False); pedra('Pedra_Mae_Lavrada', True)

def carro_india():
    c = Canvas(768, 768)
    x0, x1, y0, y1 = 60, 640, 240, 528                                   # 平台（东西 6 格方向，头朝东）
    for x in (150, 350, 550):                                            # 六个实心大轮（两侧各三）
        for y in (y0 - 18, y1 + 18):
            c.ell((x - 76, y - 24, x + 76, y + 24), WOOD[0]); c.ell((x - 68, y - 18, x + 68, y + 18), WOOD[1])
            for k in range(-4, 5): c.line([(x, y), (x + k * 16, y + (18 if k % 2 else -18))], WOOD[0], 2)
            c.ell((x - 10, y - 8, x + 10, y + 8), '#4A4A52')
    hull = [(x0, y0), (x1, y0), (740, 384), (x1, y1), (x0, y1)]            # 前端收尖翘起，像船头
    c.poly(hull, WOOD[1])
    c.poly([(x0 + 24, y0 + 24), (x1 - 10, y0 + 24), (700, 384), (x1 - 10, y1 - 24), (x0 + 24, y1 - 24)], WOOD[2])
    for y in range(y0 + 40, y1 - 20, 36): c.line([(x0 + 30, y), (x1 - 20, y)], WOOD[1], 2)
    for y in (360, 384, 408): c.ell((744, y - 8, 760, y + 8), '#4A4A52')   # 系缆铁环
    img = c.finish()
    img.save(P('Props', 'CarroIndia', 'CarroIndia_east.png'))
    img.rotate(90).save(P('Props', 'CarroIndia', 'CarroIndia_north.png'))
    img.rotate(180).save(P('Props', 'CarroIndia', 'CarroIndia_west.png'))
    img.rotate(-90).save(P('Props', 'CarroIndia', 'CarroIndia_south.png'))

carro_india()

c = Canvas(128, 128); c.poly([(20, 100), (108, 100), (30, 40)], MARBLE[0]); c.poly([(30, 96), (90, 96), (36, 56)], '#9A968E')
c.finish(path=P('Props', 'Pedra', 'Calco.png'))

def canga(painted):
    c = Canvas(256, 128)
    c.poly([(12, 50), (128, 34), (244, 50), (244, 66), (128, 52), (12, 66)], WOOD[2])      # 弯木横梁
    for x in (64, 192):                                                                       # 两个 U 形颈圈
        c.arc((x - 30, 40, x + 30, 112), 0, 180, WOOD[1], 8)
    if painted:
        cols = ('#A82A22', '#3E6A3A', '#F6F4EC')
        for k, x in enumerate(range(30, 230, 18)): c.ell((x - 5, 44 - abs(128 - x) * 0.12, x + 5, 54 - abs(128 - x) * 0.12), cols[k % 3])
    c.finish(path=P('Props', 'Canga', 'Canga' + ('_Pintada' if painted else '') + '.png'))

canga(False); canga(True)
c = Canvas(128, 128)
c.rect((0, 56, 128, 72), '#A89070')
for x in range(-8, 128, 12): c.line([(x, 72), (x + 12, 56)], '#7A6448', 3)
c.finish(outline=0, path=P('Props', 'Canga', 'Cabo_Tracao.png'))

longe()
print('done')
