"""第八批 B 组（M1 批要用的）：肩布三档、主教冠、枢机红帽、首饰盒、小金太阳、乳猪、节庆拱门。
规格：/mnt/project-files/art/贴图规格_第八批_E03.md 第 B1–B8 节。驮轿 B3 用后备 MD_Coche，襁褓 B7 用原版婴儿衣染色（演员卡里已写后备）。
运行：python3 gen_batch8b.py <Mod/Textures/MemorialDirector 目录> [预览输出目录]"""
import sys, os, math, random
from PIL import Image, ImageDraw, ImageFilter
from artkit import Canvas

OUT = sys.argv[1]; REVIEW = sys.argv[2] if len(sys.argv) > 2 else None
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path
made = {}
def keep(n, img): made[n] = img; return img

# ---------- B1 肩布（Belt 层、只占肩：不顶掉巴尔塔萨的外套），三档血迹 × 5 体型 × 3 向 ----------
BODY = {'Male': (34, 94), 'Female': (38, 90), 'Thin': (40, 88), 'Hulk': (24, 104), 'Fat': (22, 106)}
LIN, LIND = '#D8D0BC', '#B8AE96'; BL1, BL2 = '#7E1A1A', '#5A1010'
def pano(stage, body, f):
    x0, x1 = BODY[body]; c = Canvas(128, 128); r = random.Random(hash((stage, body, f)) & 0xffff)
    if f == 'east':
        cx = 64; w = (x1 - x0) * 0.34
        c.poly([(cx - w, 36), (cx + w * 0.6, 34), (cx + w * 0.8, 52), (cx - w * 1.1, 60)], LIN)   # 一侧肩上一块，往背后垂
        c.line([(cx - w * 1.1, 60), (cx + w * 0.8, 52)], LIND, 2)
        spots = [(cx - w * 0.6, 48), (cx, 42)]
    elif f == 'south':
        c.poly([(x0 + 2, 36), (x0 + 16, 32), (x0 + 20, 62), (x0 + 6, 66)], LIN)                     # 搭在两肩的布边垂到胸口
        c.poly([(x1 - 2, 36), (x1 - 16, 32), (x1 - 20, 62), (x1 - 6, 66)], LIN)
        c.line([(x0 + 6, 66), (x0 + 20, 62)], LIND, 2); c.line([(x1 - 6, 66), (x1 - 20, 62)], LIND, 2)
        spots = [(x0 + 10, 44), (x1 - 10, 48), (x1 - 12, 38)]
    else:
        c.poly([(x0 + 2, 34), (x1 - 2, 34), (x1 - 8, 76), (x0 + 8, 76)], LIN)                       # 背上一大片
        c.line([(x0 + 8, 76), (x1 - 8, 76)], LIND, 2)
        spots = [(64, 50), (x0 + 16, 42), (x1 - 18, 60)]
    if stage >= 1:
        for (x, y) in spots:
            k = 5 if stage == 1 else 14
            c.ell((x - k, y - k * 0.8, x + k, y + k * 0.8), BL1)
            if stage == 2: c.ell((x - k * 0.5, y - k * 0.4, x + k * 0.5, y + k * 0.5), BL2)
    if stage == 2 and f == 'north':
        c.poly([(x0 + 10, 40), (x1 - 12, 38), (x1 - 14, 64), (64, 70), (x0 + 12, 62)], BL1); c.ell((52, 44, 76, 62), BL2)
    name = ['Limpo', 'Manchas', 'Sangue'][stage]
    img = c.finish(path=P('Apparel', 'Pano_Ombros', f'Pano_Ombros_{name}_{body}_{f}.png'))
    if body == 'Male': keep(f'Pano_{name}_{f}', img)

# ---------- B2 主教冠（白缎金边，两瓣尖） / 枢机红帽（宽檐平顶） ----------
def mitra(f):
    c = Canvas(128, 128); W_, G_ = '#F0ECE0', '#C9A23A'
    if f == 'north':
        c.line([(54, 50), (48, 72)], G_, 5); c.line([(74, 50), (80, 72)], G_, 5)                     # 背后两条飘带
    if f in ('south', 'north'):
        c.poly([(42, 54), (44, 22), (64, 2), (84, 22), (86, 54)], W_)
        c.line([(44, 22), (64, 30), (84, 22)], '#D8D2C2', 2)                                          # 两瓣之间的缝
        c.rect((42, 48, 86, 56), G_); c.rect((60, 6, 68, 52), G_)
    else:
        c.poly([(46, 54), (50, 20), (68, 2), (82, 24), (82, 54)], W_)
        c.rect((46, 48, 82, 56), G_); c.line([(68, 4), (66, 50)], G_, 6)
        c.line([(48, 52), (40, 74)], G_, 5)
    keep('Mitra_' + f, c.finish(path=P('Apparel', 'Mitra', f'Mitra_{f}.png')))
def cardeal(f):
    c = Canvas(128, 128); R, RD = '#A01E22', '#6E1418'
    if f in ('south', 'north'):
        c.ell((22, 36, 106, 62), RD); c.ell((24, 34, 104, 58), R)                                    # 宽帽檐
        c.ell((42, 22, 86, 48), RD); c.poly([(42, 34), (44, 26), (84, 26), (86, 34), (64, 44)], R); c.ell((44, 18, 84, 34), R)   # 平顶帽身
        c.line([(26, 52), (22, 70)], R, 3); c.line([(102, 52), (106, 70)], R, 3)                   # 两侧一小段流苏绳
        c.ell((18, 68, 26, 76), RD); c.ell((102, 68, 110, 76), RD)
    else:
        c.ell((20, 38, 108, 58), RD); c.ell((22, 36, 106, 54), R)
        c.poly([(44, 40), (46, 20), (84, 20), (86, 40)], R); c.rect((44, 18, 86, 24), RD)
        c.line([(30, 52), (26, 70)], R, 3); c.ell((22, 68, 30, 76), RD)
    keep('Chapeu_Cardeal_' + f, c.finish(path=P('Apparel', 'Chapeu_Cardeal', f'Chapeu_Cardeal_{f}.png')))

# ---------- B5 首饰盒（合 / 开） ----------
def caixa():
    c = Canvas(128, 128)
    c.rect((34, 54, 94, 92), '#5A1418', r=6); c.rect((34, 46, 94, 66), '#7E1E24', r=6); c.rect((60, 60, 68, 70), '#C9A23A')
    keep('Caixa_Joias_Fechada', c.finish(path=P('Props', 'Caixa_Joias_Fechada.png'), shade=6))
    c = Canvas(128, 128)
    c.rect((36, 14, 92, 52), '#7E1E24', r=6); c.rect((42, 20, 86, 46), '#E8E0CC', r=4)           # 立起的盖子，缎衬
    c.rect((34, 54, 94, 94), '#5A1418', r=6); c.rect((40, 58, 88, 88), '#F4F0E8', r=4)
    for k in range(9):
        a = math.pi * (0.1 + 0.8 * k / 8); x = 64 + 18 * math.cos(a); y = 66 + 14 * math.sin(a)
        c.ell((x - 3, y - 3, x + 3, y + 3), '#FFFFFF'); c.line([(x - 4, y), (x + 4, y)], '#C8D8F0', 1); c.line([(x, y - 4), (x, y + 4)], '#C8D8F0', 1)
    c.ell((60, 78, 68, 86), '#FFFFFF')
    keep('Caixa_Joias_Aberta', c.finish(path=P('Props', 'Caixa_Joias_Aberta.png'), shade=6))

# ---------- B6 小金太阳 fleck（不在气泡里，带一圈柔光） ----------
def sol():
    S = 4; im = Image.new('RGBA', (128 * S, 128 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im); gold = (232, 184, 64, 255)
    for k in range(8):
        a = k * math.pi / 4
        p = [(64 + math.cos(a) * 50, 64 + math.sin(a) * 50), (64 + math.cos(a + 0.25) * 30, 64 + math.sin(a + 0.25) * 30), (64 + math.cos(a - 0.25) * 30, 64 + math.sin(a - 0.25) * 30)]
        d.polygon([(x * S, y * S) for x, y in p], fill=gold)
    d.ellipse([36 * S, 36 * S, 92 * S, 92 * S], fill=gold); d.ellipse([46 * S, 44 * S, 70 * S, 62 * S], fill=(248, 224, 140, 255))
    im = im.resize((128, 128), Image.LANCZOS)
    glow = Image.new('RGBA', (128, 128), (0, 0, 0, 0)); ImageDraw.Draw(glow).ellipse((14, 14, 114, 114), fill=(240, 200, 90, 110))
    glow = glow.filter(ImageFilter.GaussianBlur(12)); glow.alpha_composite(im)
    keep('Sol_Dourado', glow); glow.save(P('Flecks', 'Sol_Dourado.png'))

# ---------- B8 乳猪（1 / 2 / 4 只叠放） ----------
def leitao_one(c, x, y, s=1.0):
    PK, PD = '#E8C8B8', '#C89A88'
    c.ell((x - 26 * s, y - 13 * s, x + 22 * s, y + 13 * s), PD); c.ell((x - 26 * s, y - 15 * s, x + 22 * s, y + 9 * s), PK)
    c.ell((x + 14 * s, y - 12 * s, x + 34 * s, y + 6 * s), PK); c.ell((x + 30 * s, y - 6 * s, x + 38 * s, y + 2 * s), PD)   # 头、鼻
    c.poly([(x + 18 * s, y - 12 * s), (x + 22 * s, y - 20 * s), (x + 26 * s, y - 11 * s)], PD)                            # 耳
    for dx in (-18, -10, 6, 12): c.line([(x + dx * s, y + 9 * s), (x + (dx + 4) * s, y + 16 * s)], PD, 3)                 # 并拢的蹄
    c.ell((x + 26 * s, y - 6 * s, x + 29 * s, y - 3 * s), '#4A3A34')
def leitao():
    c = Canvas(128, 128); leitao_one(c, 60, 66); keep('Leitao_a', c.finish(path=P('Props', 'Leitao', 'Leitao_a.png'), shade=6))
    c = Canvas(128, 128); leitao_one(c, 56, 78, 0.9); leitao_one(c, 62, 54, 0.9); keep('Leitao_b', c.finish(path=P('Props', 'Leitao', 'Leitao_b.png'), shade=6))
    c = Canvas(128, 128)
    for (x, y) in [(50, 88), (70, 84), (56, 64), (66, 44)]: leitao_one(c, x, y, 0.75)
    keep('Leitao_c', c.finish(path=P('Props', 'Leitao', 'Leitao_c.png'), shade=6))

# ---------- B4 节庆木拱门 5×1，画高 3 格（640×384） ----------
def arco():
    c = Canvas(640, 384); WD, WL = '#6E4A2C', '#9A6E44'
    for x in (40, 560):                                                                          # 两根方木柱
        c.rect((x, 120, x + 40, 372), WD); c.rect((x + 6, 120, x + 22, 372), WL)
        c.ell((x - 18, 330, x + 58, 384), '#4E6A34'); c.ell((x - 8, 318, x + 48, 364), '#6A8A44')   # 柱脚绿叶枝
        c.ell((x + 4, 150, x + 36, 182), '#F0C060'); c.rect((x + 14, 136, x + 26, 152), '#3E3E44')    # 柱上小灯
    c.arc((40, 40, 600, 330), 180, 360, WD, 28); c.arc((48, 48, 592, 322), 180, 360, WL, 8)       # 拱
    cols = ['#B23A2E', '#C9A23A', '#E8E0CC']
    for k in range(3):                                                                           # 三道彩布垂弧
        x0 = 100 + k * 150; x1 = x0 + 140
        for j in range(3):
            c.arc((x0, 90 + j * 10 - 40, x1, 170 + j * 10), 10, 170, cols[(k + j) % 3], 9)
    c.poly([(296, 30), (304, 8), (312, 24), (320, 2), (328, 24), (336, 8), (344, 30)], '#C9A23A'); c.rect((296, 30, 344, 40), '#C9A23A')   # 小王冠
    keep('Arco_Festa', c.finish(path=P('Props', 'Arco_Festa.png'), shade=10))

for st in range(3):
    for b in BODY:
        for f in ('south', 'north', 'east'): pano(st, b, f)
for f in ('south', 'north', 'east'): mitra(f); cardeal(f)
caixa(); sol(); leitao(); arco()
if REVIEW:
    names = list(made); W = 150; sheet = Image.new('RGBA', (W * 12, 170 * ((len(names) + 11) // 12)), (232, 226, 212, 255)); d = ImageDraw.Draw(sheet)
    for i, n in enumerate(names):
        im = made[n].copy(); im.thumbnail((128, 128)); x = (i % 12) * W; y = (i // 12) * 170
        sheet.alpha_composite(im, (x + 11 + (128 - im.width) // 2, y + 8 + (128 - im.height) // 2)); d.text((x + 6, y + 148), n, fill=(30, 30, 30, 255))
    sheet.save(os.path.join(REVIEW, '第八批B组_预览.png'))
print(len(made))
