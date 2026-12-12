"""第八批 C 组（M4 家，D 批要用的）：布帘（关/开 × 横/竖）、木板床+毯子、席子、头顶包袱、肩扛大捆、磁铁箱（关/开）、花钥匙、大鸟“拆散”船身、白界桩。
规格：/mnt/project-files/art/贴图规格_第八批_E03.md 第 D1–D8 节。虱子 D7 用现有 MD_Percevejo 缩小（规格允许）。
运行：python3 gen_batch8c.py <Mod/Textures/MemorialDirector 目录> [预览输出目录]"""
import sys, os, math, random
from PIL import Image, ImageDraw, ImageFilter
from artkit import Canvas

OUT = sys.argv[1]; REVIEW = sys.argv[2] if len(sys.argv) > 2 else None
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path
made = {}
def keep(n, img): made[n] = img; return img

LIN, FOLD, WIRE = '#D8D0BC', '#B8AE98', '#4A4A52'

# ---------- D1 布帘：横（north/south，画 3×2，下沿离地一点）/ 竖（east/west，俯视一条 1×3 的布，带褶） ----------
def pad(img, x, y):
    out = Image.new('RGBA', (384, 384), (0, 0, 0, 0)); out.alpha_composite(img, (x, y)); return out
def cortina():
    for st in ('Fechada', 'Aberta'):
        c = Canvas(384, 256)
        c.line([(6, 40), (378, 40)], WIRE, 3)
        if st == 'Fechada':
            c.poly([(10, 44), (374, 44), (370, 230), (14, 230)], LIN)
            for x in range(40, 360, 38): c.line([(x, 48), (x + 4, 226)], FOLD, 3)
            for x in range(14, 374, 24): c.ell((x - 4, 36, x + 4, 46), '#8A8070')
        else:
            c.poly([(10, 44), (70, 44), (80, 230), (6, 230)], LIN)                 # 拢到西端一束
            for x in (24, 40, 56): c.line([(x, 48), (x + 4, 226)], FOLD, 3)
            for x in range(14, 74, 12): c.ell((x - 4, 36, x + 4, 46), '#8A8070')
            for x in range(90, 374, 40): c.ell((x - 4, 36, x + 4, 46), '#8A8070')
        img = pad(c.finish(shade=6), 0, 22)                                    # 画在 3×3 画布里：布帘下沿落在本格
        for f in ('south', 'north'): img.save(P('Props', 'Cortina', f'Cortina_{st}_{f}.png'))
        keep(f'Cortina_{st}_h', img)
        c = Canvas(128, 384)
        if st == 'Fechada':
            c.rect((52, 8, 76, 376), LIN)
            for y in range(20, 376, 28): c.line([(52, y), (76, y + 6)], FOLD, 3)
        else:
            c.rect((48, 8, 80, 80), LIN)
            for y in (24, 44, 64): c.line([(48, y), (80, y + 6)], FOLD, 3)
        c.line([(64, 2), (64, 382)], WIRE, 3)
        img = pad(c.finish(shade=4), 128, 0)
        for f in ('east', 'west'): img.save(P('Props', 'Cortina', f'Cortina_{st}_{f}.png'))
        keep(f'Cortina_{st}_v', img)

# ---------- D2 木板床 2×2（床头朝北画；朝南摆由游戏转 180°）+ 毯子层（盖在人上） ----------
def cama():
    c = Canvas(256, 256); WD, WK = '#7A5A3E', '#4E3826'; r = random.Random(7)
    c.rect((14, 10, 242, 250), WK, r=4)
    for k in range(6):                                                         # 六块没刨平的板
        x0 = 18 + k * 37; c.rect((x0, 14, x0 + 34, 246), WD)
        c.line([(x0 + 8, 20 + r.randint(0, 40)), (x0 + 10, 230 - r.randint(0, 40))], '#6A4C34', 2)
    c.rect((10, 4, 246, 26), WK)                                               # 床头横木
    c.rect((26, 30, 230, 238), '#C8B898', r=10)                                # 草垫
    for y in range(50, 230, 26): c.line([(30, y), (226, y)], '#B4A47E', 2)
    c.ell((40, 36, 120, 76), '#D8CCB0'); c.ell((136, 36, 216, 76), '#D8CCB0')  # 两个枕头卷
    keep('Cama_Tabuas', c.finish(path=P('Props', 'Cama_Tabuas', 'Cama_Tabuas.png'), shade=8))
    c = Canvas(256, 256)
    c.poly([(24, 104), (232, 100), (234, 242), (22, 244)], '#5A4630')          # 深褐粗毯盖下半
    c.poly([(196, 100), (232, 100), (232, 140)], '#C8B898')                    # 掀起一角
    for y in range(120, 240, 22): c.line([(28, y), (228, y - 2)], '#4A3826', 2)
    keep('Cama_Manta', c.finish(path=P('Props', 'Cama_Tabuas', 'Cama_Manta.png'), shade=6))

# ---------- 席子 1×2 ----------
def esteira():
    c = Canvas(128, 256)
    c.rect((16, 16, 112, 240), '#C8B080', r=6)
    for y in range(24, 236, 10): c.line([(18, y), (110, y)], '#A89060', 2)
    c.line([(16, 16), (16, 240)], '#8A7048', 4); c.line([(112, 16), (112, 240)], '#8A7048', 4)
    keep('Esteira', c.finish(path=P('Props', 'Esteira.png'), shade=3))

# ---------- D3 头顶包袱（EyeCover 层，不顶掉头巾）/ 肩扛大捆（背包层，挂在钩子上扛着） ----------
TW, TB = '#E8E0CC', '#9AB0C8'
def trouxa(f):
    c = Canvas(128, 128)
    c.ell((40, 30, 88, 42), '#B8AE98')                                        # 垫圈
    if f == 'east':
        c.ell((40, 2, 86, 36), TW); c.poly([(76, 6), (92, 0), (86, 14)], TW)
    else:
        c.ell((34, 2, 94, 36), TW); c.poly([(38, 8), (28, 0), (44, 2)], TW); c.poly([(90, 8), (100, 0), (84, 2)], TW)
    for k in range(4):
        c.line([(42 + k * 13, 6), (40 + k * 13, 34)], TB, 2)
    c.line([(36, 18), (92, 18)], TB, 2)
    keep('Trouxa_' + f, c.finish(path=P('Apparel', 'Trouxa', f'Trouxa_{f}.png')))
def trouxa_grande(f):
    c = Canvas(128, 128); B, BD = '#7A6448', '#5A4832'
    if f == 'south':                                                          # 从身后露出两头
        c.ell((10, 14, 118, 46), B); c.line([(36, 16), (34, 44)], BD, 3); c.line([(92, 16), (94, 44)], BD, 3)
    elif f == 'north':
        c.ell((10, 14, 118, 50), B); c.line([(36, 16), (34, 48)], BD, 3); c.line([(92, 16), (94, 48)], BD, 3)
        c.ell((46, 46, 86, 86), '#26262A'); c.ell((52, 52, 80, 78), '#3A3A40')   # 背上露出黑铁锅底
    else:
        c.ell((20, 12, 70, 62), B); c.line([(22, 30), (68, 28)], BD, 3)
        c.ell((14, 40, 44, 74), '#26262A')
    keep('Trouxa_Grande_' + f, c.finish(path=P('Apparel', 'Trouxa_Grande', f'Trouxa_Grande_{f}.png')))

# ---------- D4 磁铁箱（关/开） ----------
def imans():
    c = Canvas(128, 128)
    c.rect((26, 46, 102, 98), '#6E4A2C', r=3); c.rect((26, 38, 102, 58), '#8A5E38', r=3)
    for (x, y) in [(26, 38), (94, 38), (26, 90), (94, 90)]: c.rect((x, y, x + 8, y + 8), '#3A3A40')
    keep('Caixa_Imans_Fechada', c.finish(path=P('Props', 'Caixa_Imans', 'Caixa_Imans_Fechada.png'), shade=6))
    c = Canvas(128, 128)
    c.rect((26, 10, 102, 40), '#8A5E38', r=3)                                  # 立起的盖
    c.rect((26, 46, 102, 100), '#6E4A2C', r=3); c.rect((32, 52, 96, 94), '#3E2C1C')
    for k in range(6):
        x = 36 + k * 10; c.rect((x, 60, x + 7, 86), '#2A2A30'); c.line([(x + 1, 62), (x + 1, 84)], '#4A4A54', 1)
        if k < 5: c.line([(x + 7, 66 + k % 2 * 8), (x + 10, 70 + k % 2 * 8)], '#8A8A94', 1)
    keep('Caixa_Imans_Aberta', c.finish(path=P('Props', 'Caixa_Imans', 'Caixa_Imans_Aberta.png'), shade=6))

# ---------- D5 花钥匙 ----------
def chave():
    c = Canvas(128, 128); FE, HI = '#4A4A52', '#8A8A94'
    for (dx, dy) in [(0, -10), (-9, 5), (9, 5)]: c.ell((34 + dx - 9, 64 + dy - 9, 34 + dx + 9, 64 + dy + 9), FE)  # 三叶环
    c.ell((28, 58, 40, 70), (0, 0, 0, 0))
    c.rect((44, 60, 104, 68), FE); c.line([(46, 61), (100, 61)], HI, 2)
    c.rect((92, 68, 98, 80), FE); c.rect((100, 68, 106, 76), '#7A4A2E')
    keep('Chave', c.finish(path=P('Props', 'Chave.png'), shade=4))

# ---------- D6 大鸟“拆散”：骨架2 船身侧倒（转 90°、压扁 15%），翅膀不画 ----------
def desmontada():
    src = Image.open(os.path.join(OUT, 'Props', 'Passarola', 'Passarola_Casco_Esqueleto_2.png')).convert('RGBA')
    w, h = src.size; im = src.rotate(90, expand=False)
    sq = im.resize((w, int(h * 0.85)), Image.LANCZOS); out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    out.alpha_composite(sq, (0, (h - sq.height) // 2 + int(h * 0.04)))
    out.save(P('Props', 'Passarola', 'Passarola_Casco_Desmontada.png')); keep('Passarola_Desmontada', out)

# ---------- D8 白界桩 1×1，画 1×2 高 ----------
def marco():
    c = Canvas(128, 256); W_, WS = '#E6E2D8', '#C8C2B4'
    c.rect((40, 80, 88, 240), W_); c.rect((76, 80, 88, 240), WS)
    c.poly([(40, 80), (64, 46), (88, 80)], W_); c.poly([(64, 46), (88, 80), (76, 80)], WS)
    c.line([(64, 110), (64, 150)], '#A8A298', 3); c.line([(52, 122), (76, 122)], '#A8A298', 3)
    keep('Marco', c.finish(path=P('Props', 'Marco.png'), shade=6))

cortina(); cama(); esteira()
for f in ('south', 'north', 'east'): trouxa(f); trouxa_grande(f)
imans(); chave(); desmontada(); marco()
if REVIEW:
    names = list(made); W = 150; sheet = Image.new('RGBA', (W * 10, 170 * ((len(names) + 9) // 10)), (232, 226, 212, 255)); d = ImageDraw.Draw(sheet)
    for i, n in enumerate(names):
        im = made[n].copy(); im.thumbnail((128, 128)); x = (i % 10) * W; y = (i // 10) * 170
        sheet.alpha_composite(im, (x + 11 + (128 - im.width) // 2, y + 8 + (128 - im.height) // 2)); d.text((x + 6, y + 148), n, fill=(30, 30, 30, 255))
    sheet.save(os.path.join(REVIEW, '第八批C组_预览.png'))
print(len(made))
