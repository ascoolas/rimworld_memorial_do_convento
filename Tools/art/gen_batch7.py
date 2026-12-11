"""第七批：E02 新道具、粒子、头部件。规格：/mnt/project-files/art/贴图规格_第七批_E02.md
运行：python3 gen_batch7.py <Mod/Textures/MemorialDirector 目录> [预览输出目录]
做了：血十字、勒嘴布、河石、海鸥、纸气球+影子、污物、嗝、四角帽。
没做（A 批已拍完，规格里本来就是“做不出来就不做”）：钥匙、苍蝇、驴眼罩。"""
import sys, os, math, random
from PIL import Image, ImageDraw, ImageFilter
from artkit import Canvas, hexc

OUT = sys.argv[1]
REVIEW = sys.argv[2] if len(sys.argv) > 2 else None
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path
made = {}
def keep(name, img): made[name] = img; return img

# ---------- 1. 血十字（不描黑边，内缘暗红，手指抹出来的笔画） ----------
def cruz():
    c = Canvas(128, 128); r = random.Random(51)
    def smear(x0, y0, x1, y1, w0, w1, col):
        # 手指抹的一笔：起笔粗、收笔细，边缘随机毛糙，端头不圆
        n = 24
        for i in range(n + 1):
            f = i / n; x = x0 + (x1 - x0) * f; y = y0 + (y1 - y0) * f
            w = (w0 + (w1 - w0) * f) * r.uniform(0.8, 1.15)
            dx, dy = (y1 - y0), -(x1 - x0); L = math.hypot(dx, dy); dx, dy = dx / L * w / 2, dy / L * w / 2
            ex, ey = (x1 - x0) / L * 1.6, (y1 - y0) / L * 1.6
            c.poly([(x - dx - ex, y - dy - ey), (x + dx - ex, y + dy - ey), (x + dx + ex, y + dy + ey), (x - dx + ex, y - dy + ey)], col)
    smear(64, 34, 63, 90, 11, 6, '#4A0E0E'); smear(50, 56, 79, 58, 9, 6, '#4A0E0E')     # 内缘（稍宽）
    smear(64, 35, 63, 89, 8, 4, '#7E1A1A'); smear(51, 56, 78, 58, 7, 4, '#7E1A1A')     # 竖长横短
    c.poly([(61, 60), (66, 61), (65, 70), (61, 68)], '#A83030')                         # 中段抹薄
    c.line([(63, 89), (64.5, 95), (64, 100)], '#7E1A1A', 1.5)                          # 只有下端拖细尾
    keep('Cruz_Sangue', c.finish(outline=0, path=P('Flecks', 'Cruz_Sangue.png')))

# ---------- 2. 勒嘴布（头部件，嘴的位置 south y≈84） ----------
LIN = ('#7A6E58', '#9E9278', '#CFC4A8')
def mordaca(f):
    c = Canvas(128, 128)
    if f == 'south':
        c.poly([(44, 80), (64, 84), (84, 80), (85, 88), (64, 93), (43, 88)], LIN[2])
        c.ell((56, 82, 72, 94), LIN[2])                       # 嘴里塞的布团鼓起
        c.line([(46, 88), (64, 92), (82, 88)], LIN[1], 2)
        c.arc((57, 83, 71, 93), 20, 160, LIN[1], 2)
    elif f == 'east':
        c.poly([(36, 78), (92, 80), (95, 88), (36, 88)], LIN[2])
        c.ell((86, 79, 98, 91), LIN[2])
        c.line([(38, 86), (92, 87)], LIN[1], 2)
        c.ell((30, 76, 42, 88), LIN[1])                       # 后脑的结
        c.poly([(33, 86), (38, 86), (34, 104), (29, 103)], LIN[1]); c.poly([(38, 86), (42, 86), (42, 101), (37, 102)], LIN[2])
        c.rect((29, 100, 35, 104), LIN[0]); c.rect((37, 98, 42, 102), LIN[0])
    else:
        c.poly([(42, 80), (86, 80), (86, 87), (42, 87)], LIN[2])
        c.ell((57, 77, 71, 89), LIN[1])
        c.poly([(59, 87), (64, 87), (60, 106), (55, 105)], LIN[1]); c.poly([(64, 87), (69, 87), (72, 103), (67, 104)], LIN[2])
        c.rect((55, 102, 60, 106), LIN[0]); c.rect((67, 100, 72, 104), LIN[0])
    keep('Mordaca_' + f, c.finish(path=P('Apparel', 'Mordaca', f'Mordaca_{f}.png')))

# ---------- 3. 河边坐的石头 256×128 ----------
def pedra():
    c = Canvas(256, 128)
    c.poly([(18, 70), (30, 40), (70, 30), (180, 28), (228, 38), (242, 66), (236, 98), (200, 110), (60, 112), (24, 100)], '#5E5C58')
    c.poly([(22, 66), (34, 42), (72, 34), (178, 32), (224, 42), (236, 64), (226, 84), (180, 90), (70, 92), (30, 86)], '#8C8A84')
    c.poly([(40, 50), (76, 40), (170, 38), (214, 46), (222, 60), (176, 66), (80, 68), (44, 64)], '#A8A6A0')   # 坐平的顶面
    c.poly([(24, 100), (60, 112), (200, 110), (236, 98), (232, 106), (200, 118), (60, 120), (26, 108)], '#4A4844')   # 下沿潮湿
    for (x, y) in [(36, 104), (44, 108), (214, 106), (222, 101), (205, 112)]:
        c.ell((x - 4, y - 3, x + 4, y + 3), '#6A7A4A')
    c.line([(110, 70), (124, 80), (120, 92)], '#6E6C66', 2); c.line([(170, 72), (162, 86)], '#6E6C66', 2)
    keep('Pedra_Assento', c.finish(path=P('Props', 'Pedra_Assento.png'), shade=10))

# ---------- 7. 海鸥 a 收翅 / b 半张翅（侧面朝东） ----------
GW, GG, GK, GY = '#EEEEEA', '#A8ACB0', '#1E1E22', '#E0B040'
def gaivota(open_):
    c = Canvas(128, 128)
    c.line([(54, 98), (52, 112)], '#D8A060', 3); c.line([(64, 98), (66, 112)], '#D8A060', 3)   # 腿
    c.poly([(24, 74), (40, 64), (80, 62), (96, 70), (84, 92), (50, 98), (30, 90)], GW)       # 身
    c.ell((78, 44, 104, 68), GW)                                                              # 头
    c.poly([(102, 56), (120, 58), (102, 62)], GY); c.ell((110, 58, 113, 61), '#C03020')       # 嘴 + 红点
    c.ell((92, 51, 97, 56), GK)
    if not open_:
        c.poly([(28, 70), (44, 64), (80, 66), (76, 80), (44, 84)], GG)                        # 收着的灰背
        c.poly([(10, 72), (28, 70), (44, 84), (24, 82)], GK)                                  # 黑翅尖
    else:
        c.poly([(40, 66), (72, 64), (60, 30), (30, 14), (34, 40)], GG)                        # 抬起的翅
        c.poly([(46, 66), (64, 64), (56, 40), (40, 30)], GW)                                  # 白色下翼
        c.poly([(30, 14), (14, 6), (22, 24), (34, 40)], GK)
        c.poly([(28, 72), (50, 70), (40, 82)], GG)
    keep('Gaivota_' + ('b' if open_ else 'a'), c.finish(path=P('Flecks', 'Gaivota_' + ('b' if open_ else 'a') + '.png')))

# ---------- 8. 纸气球 128×192 + 柔边影子 ----------
def balao():
    c = Canvas(128, 192)
    c.line([(52, 132), (58, 156)], '#6A5A44', 2); c.line([(76, 132), (70, 156)], '#6A5A44', 2)   # 吊绳
    c.ell((14, 10, 114, 116), '#E8DCC0')
    c.poly([(30, 96), (98, 96), (80, 136), (48, 136)], '#E8DCC0')                                  # 梨形下半
    c.ell((60, 14, 112, 112), '#C8B898'); c.ell((52, 12, 104, 110), '#E8DCC0')                    # 右侧暗面
    for k in range(-2, 4):                                                                          # 六条接缝
        x = 64 + k * 15
        c.line([(64, 12), (x - 4, 60), (64 + (x - 64) * 0.4, 134)], '#A89878', 2)
    c.ell((44, 128, 84, 140), '#B8A888')                                                          # 球口
    c.poly([(54, 156), (74, 156), (70, 166), (58, 166)], '#3E3E44')                               # 小铁碗
    c.poly([(58, 156), (64, 140), (70, 156)], '#F0A040'); c.poly([(61, 156), (64, 146), (67, 156)], '#E06020')
    keep('Balao', c.finish(path=P('Props', 'Balao.png'), shade=8))
    img = Image.new('RGBA', (256, 256), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.ellipse((40, 92, 216, 164), fill=(0, 0, 0, 255))
    img = img.filter(ImageFilter.GaussianBlur(18)).resize((128, 128), Image.LANCZOS)
    a = img.getchannel('A').point(lambda v: int(v * 0.35)); img.putalpha(a)
    img.save(P('Flecks', 'Balao_Sombra.png')); keep('Balao_Sombra', img)

# ---------- 9. 深褐污物三张（不描边，仿原版污物） ----------
def dejeto(k, seed):
    r = random.Random(seed); c = Canvas(128, 128)
    pts = []
    for i in range(14):
        a = i / 14 * 2 * math.pi; rr = r.uniform(20, 34)
        pts.append((64 + math.cos(a) * rr * 1.2, 66 + math.sin(a) * rr * 0.8))
    c.poly(pts, '#3E2A1A')
    for _ in range(3):                                  # 深处：几块不规则暗斑，不放中间
        a0 = r.uniform(0, 6.28); cx, cy = 64 + math.cos(a0) * 18, 66 + math.sin(a0) * 12
        c.poly([(cx + r.uniform(-7, 7), cy + r.uniform(-5, 5)) for _ in range(5)], '#2A1C10')
    for _ in range(2):                                  # 往河里（画面下方）流的细痕：短、斜、越往下越细
        x = r.uniform(50, 78); dx = r.uniform(-8, 8); L = r.uniform(8, 14)
        c.poly([(x - 4, 80), (x + 4, 80), (x + dx + 1, 80 + L), (x + dx - 1, 80 + L)], '#3E2A1A')
    for _ in range(r.choice((2, 3))):                   # 湿亮点：不规则小斑，散在边缘附近
        a0 = r.uniform(0, 6.28); cx, cy = 64 + math.cos(a0) * 24, 66 + math.sin(a0) * 16
        c.poly([(cx, cy), (cx + r.uniform(2, 5), cy + r.uniform(-1, 2)), (cx + r.uniform(0, 3), cy + r.uniform(2, 4))], '#6A5038')
    img = c.finish(outline=0)
    a = img.getchannel('A').point(lambda v: int(v * 0.9)); img.putalpha(a)
    img.save(P('Filth', 'Dejeto', f'Dejeto_{k}.png')); keep('Dejeto_' + k, img)

# ---------- 10. 嗝：三个空心小泡 ----------
def arroto():
    c = Canvas(128, 128)
    for (x, y, r) in [(40, 86, 13), (66, 58, 18), (94, 30, 10)]:
        c.ell((x - r, y - r, x + r, y + r), '#F2ECDC')
        c.ell((x - r + 4, y - r + 4, x + r - 4, y + r - 4), (0, 0, 0, 0))
        c.ell((x - r * 0.5, y - r * 0.6, x - r * 0.5 + 4, y - r * 0.6 + 4), '#FFFFFF')
    # 中间挖空：先画实心再挖，描边在内外两圈
    img = c.img; d = ImageDraw.Draw(img)
    for (x, y, r) in [(40, 86, 13), (66, 58, 18), (94, 30, 10)]:
        ri = r - 4
        d.ellipse(((x - ri) * 2, (y - ri) * 2, (x + ri) * 2, (y + ri) * 2), fill=(0, 0, 0, 0))
        d.ellipse(((x - r * 0.45) * 2, (y - r * 0.75) * 2, (x - r * 0.45 + 4) * 2, (y - r * 0.75 + 3) * 2), fill=(255, 255, 255, 255))
    keep('Arroto', c.finish(path=P('Flecks', 'Arroto.png')))

# ---------- 11. 四角帽（黑） ----------
B0, B1, B2 = '#0A0A0C', '#16161A', '#2E2E34'
def barrete(f):
    c = Canvas(128, 128)
    if f in ('south', 'north'):
        c.poly([(36, 56), (92, 56), (90, 32), (38, 32)], B1)              # 帽身
        c.arc((38, 14, 64, 46), 180, 360, B2, 5); c.arc((64, 14, 90, 46), 180, 360, B2, 5)   # 两道弧形棱
        c.poly([(38, 32), (51, 18), (64, 32)], B1); c.poly([(64, 32), (77, 18), (90, 32)], B1)
        c.line([(51, 18), (51, 32)], B2, 3); c.line([(77, 18), (77, 32)], B2, 3)
        c.ell((58, 8, 70, 20), B0)                                          # 绒球
        c.rect((36, 52, 92, 58), B2)
    else:
        c.poly([(34, 56), (96, 56), (90, 32), (40, 32)], B1)
        c.poly([(40, 32), (56, 16), (66, 32)], B1); c.poly([(66, 32), (80, 18), (90, 32)], B1)
        c.line([(56, 16), (58, 32)], B2, 3); c.line([(80, 18), (80, 32)], B2, 3)
        c.ell((60, 6, 72, 18), B0); c.rect((34, 52, 96, 58), B2)
    keep('Barrete_' + f, c.finish(path=P('Apparel', 'Barrete', f'Barrete_{f}.png')))

cruz()
for f in ('south', 'east', 'north'): mordaca(f); barrete(f)
pedra(); gaivota(False); gaivota(True); balao(); arroto()
for k, s in (('a', 71), ('b', 72), ('c', 73)): dejeto(k, s)

if REVIEW:
    order = ['Cruz_Sangue', 'Mordaca_south', 'Mordaca_east', 'Mordaca_north', 'Barrete_south', 'Barrete_east', 'Barrete_north',
             'Gaivota_a', 'Gaivota_b', 'Arroto', 'Dejeto_a', 'Dejeto_b', 'Dejeto_c', 'Balao_Sombra', 'Balao', 'Pedra_Assento']
    W = 8 * 140; sheet = Image.new('RGBA', (W, 3 * 220), (120, 112, 96, 255))
    x = y = 10
    for n in order:
        im = made[n]
        if x + im.width > W: x = 10; y += 210
        sheet.alpha_composite(im, (x, y)); ImageDraw.Draw(sheet).text((x, y + im.height + 2), n, fill=(255, 255, 255, 255))
        x += im.width + 12
    sheet.save(os.path.join(REVIEW, '第七批_预览_v1.png'))
print('done', len(made))

# ---------- 补：御床床单上的血迹（SH08 放血）。4×4 格贴图 512px，血在床左沿中部（王后右臂那边） ----------
def sangue_cama():
    c = Canvas(512, 512); r = random.Random(808)
    pts = []
    for i in range(16):
        a = i / 16 * 2 * math.pi; rr = r.uniform(16, 26)
        pts.append((104 + math.cos(a) * rr * 1.3, 290 + math.sin(a) * rr))
    c.poly(pts, '#8E1C1C')
    c.ell((92, 280, 116, 300), '#6E1212')
    for (x, y, s) in [(80, 262, 7), (132, 312, 5), (122, 262, 4), (76, 318, 6)]:
        c.ell((x - s, y - s, x + s, y + s), '#8E1C1C')
    img = c.finish(outline=0)
    a = img.getchannel('A').point(lambda v: int(v * 0.92)); img.putalpha(a)
    img.save(P('Props', 'RoyalBed', 'Sangue_A.png'))
sangue_cama()
