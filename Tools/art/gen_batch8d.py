"""第八批 D 组（斗牛场，C 批要用的）：公牛（三向）、彩绘泥人 a–d、陶片污物、飞鸽、鞭炮、三角旗（旗面可着色）、纸条。
规格：/mnt/project-files/art/贴图规格_第八批_E03.md 第 C1–C4 节。公牛只换贴图，身体/动作借原版牛（导演 AnimalSkins）。
运行：python3 gen_batch8d.py <Mod/Textures/MemorialDirector 目录> [预览输出目录]"""
import sys, os, math, random
from PIL import Image, ImageDraw, ImageFilter
from artkit import Canvas

OUT = sys.argv[1]; REVIEW = sys.argv[2] if len(sys.argv) > 2 else None
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path
made = {}
def keep(n, img): made[n] = img; return img

BK, BH, HORN, HT = '#1E1A18', '#3A3230', '#E8E0CC', '#3A3230'
# ---------- C1 公牛：黑、肩峰隆起、长而前翘的角、细尾末端一簇毛 ----------
def touro(f):
    c = Canvas(256, 256)
    if f == 'east':
        c.line([(40, 118), (26, 150), (30, 176)], BK, 5); c.ell((22, 170, 38, 190), BK)        # 尾
        for x in (66, 90, 150, 172): c.rect((x, 150, x + 14, 214), BK); c.rect((x, 206, x + 14, 216), '#2A2420')   # 腿、蹄
        c.ell((40, 96, 190, 172), BK)                                                           # 身体
        c.ell((120, 76, 196, 140), BK)                                                          # 肩峰
        c.ell((60, 104, 150, 126), BH)                                                          # 背上亮面
        c.poly([(176, 96), (226, 108), (236, 138), (214, 156), (186, 146)], BK)               # 头
        c.ell((222, 134, 240, 152), '#2A2420')                                                  # 鼻
        c.ell((204, 112, 212, 120), '#EDE4D0')                                                  # 眼白点
        c.poly([(196, 98), (182, 70), (196, 52), (206, 60), (196, 74), (204, 96)], HORN)      # 角：先往后再往前翘
        c.poly([(196, 52), (206, 60), (210, 50)], HT)
    elif f == 'south':
        for x in (84, 102, 140, 158): c.rect((x, 160, x + 14, 220), BK); c.rect((x, 212, x + 14, 222), '#2A2420')
        c.ell((70, 86, 186, 190), BK); c.ell((80, 70, 176, 130), BK)
        c.ell((98, 96, 158, 186), BK); c.ell((104, 150, 152, 190), '#2A2420')                 # 头、口鼻
        c.ell((108, 118, 118, 128), '#EDE4D0'); c.ell((138, 118, 148, 128), '#EDE4D0')
        c.poly([(104, 104), (64, 90), (46, 58), (58, 54), (76, 80), (110, 92)], HORN)          # 两只角向外再向上翘
        c.poly([(152, 104), (192, 90), (210, 58), (198, 54), (180, 80), (146, 92)], HORN)
        c.poly([(46, 58), (58, 54), (50, 44)], HT); c.poly([(210, 58), (198, 54), (206, 44)], HT)
    else:  # north 背面
        for x in (84, 102, 140, 158): c.rect((x, 160, x + 14, 220), BK)
        c.ell((70, 76, 186, 196), BK); c.ell((84, 60, 172, 120), BK); c.ell((100, 96, 156, 150), BH)
        c.line([(128, 186), (128, 226)], BK, 5); c.ell((120, 220, 136, 240), BK)
        c.poly([(104, 74), (64, 62), (46, 34), (58, 30), (76, 52), (110, 62)], HORN)
        c.poly([(152, 74), (192, 62), (210, 34), (198, 30), (180, 52), (146, 62)], HORN)
    keep('Touro_' + f, c.finish(path=P('Animals', 'Touro', f'Touro_{f}.png'), shade=10))

# ---------- C2 彩绘泥人 2×2，画 2×3：下半身圆鼓陶罐、上半身人形双臂上举；陶土底 + 白蓝赭三色 ----------
CL, CLD, WH, BL, OC = '#B8643C', '#8A4628', '#E8E0CC', '#2C4A7A', '#C9A23A'
def boneco(v):
    c = Canvas(256, 384); r = random.Random(v)
    c.ell((48, 220, 208, 370), CL); c.ell((60, 236, 196, 300), '#C87850')                  # 陶罐肚子
    c.rect((88, 140, 168, 240), CL)                                                          # 躯干
    c.poly([(92, 150), (56, 70), (70, 62), (104, 140)], CL); c.poly([(164, 150), (200, 70), (186, 62), (152, 140)], CL)   # 双臂上举
    c.ell((54, 46, 78, 72), CL); c.ell((178, 46, 202, 72), CL)                              # 手
    c.ell((92, 74, 164, 146), CL)                                                            # 头
    c.ell((108, 98, 120, 110), WH); c.ell((136, 98, 148, 110), WH); c.ell((112, 101, 118, 107), BL); c.ell((140, 101, 146, 107), BL)
    c.line([(116, 126), (140, 126)], '#7A2A1E', 3)
    pat = v
    if pat == 'a':
        for y in (262, 300, 336): c.line([(70, y), (186, y)], BL, 5)
        for x in range(80, 180, 24): c.ell((x, 276, x + 12, 288), OC)
    elif pat == 'b':
        for k in range(6):
            a = k * math.pi / 3; x = 128 + 46 * math.cos(a); y = 296 + 34 * math.sin(a); c.ell((x - 10, y - 10, x + 10, y + 10), WH); c.ell((x - 5, y - 5, x + 5, y + 5), BL)
        c.ell((116, 284, 140, 308), OC)
    elif pat == 'c':
        for x in range(64, 196, 18): c.line([(x, 250), (x + 10, 350)], OC, 4)
        c.rect((88, 170, 168, 186), BL)
    else:
        for y in range(256, 352, 20):
            for x in range(72, 184, 20): c.poly([(x, y + 10), (x + 10, y), (x + 20, y + 10), (x + 10, y + 20)], BL if (x + y) % 40 else WH)
    c.rect((88, 200, 168, 214), WH); c.rect((96, 146, 160, 156), OC)
    keep('Boneco_' + v, c.finish(path=P('Props', 'Boneco_Barro', f'Boneco_Barro_{v}.png'), shade=10))
def cacos():
    for k in range(3):
        c = Canvas(128, 128); r = random.Random(40 + k)
        for i in range(6):
            x, y, s = r.randint(18, 100), r.randint(18, 100), r.randint(8, 18)
            pts = [(x + s * math.cos(a) * r.uniform(0.6, 1.1), y + s * math.sin(a) * r.uniform(0.6, 1.1)) for a in [j * math.pi * 2 / 5 for j in range(5)]]
            c.poly(pts, [CL, CLD, '#C87850', CL, WH, BL][i])
        keep(f'Caco_{k}', c.finish(path=P('Filth', 'Barro', f'Barro_{"abc"[k]}.png'), outline=2))

# ---------- C3 飞鸽（俯视展翅，头朝上=北） ----------
def pomba():
    c = Canvas(128, 128); G, GD = '#C8CCD0', '#8A9098'
    c.poly([(64, 40), (8, 58), (12, 70), (62, 66)], G); c.poly([(64, 40), (120, 58), (116, 70), (66, 66)], G)   # 两翼
    c.line([(14, 64), (58, 60)], GD, 2); c.line([(114, 64), (70, 60)], GD, 2)
    c.ell((54, 30, 74, 92), G); c.ell((56, 22, 72, 40), '#B8BCC4'); c.poly([(62, 18), (66, 18), (64, 12)], '#E8A0A0')   # 身、头、喙
    c.ell((57, 38, 71, 46), '#6A8A7A')                                                         # 颈部虹彩
    c.poly([(56, 88), (72, 88), (78, 108), (50, 108)], G)                                     # 尾扇
    keep('Pomba_Voo', c.finish(path=P('Flecks', 'Pomba_Voo.png'), outline=2))

# ---------- 鞭炮：小白烟 + 橙红火星 ----------
def foguete():
    S = 4; im = Image.new('RGBA', (128 * S, 128 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im); r = random.Random(5)
    for i in range(7):
        x, y, s = 64 + r.randint(-18, 18), 64 + r.randint(-18, 18), r.randint(16, 26)
        d.ellipse([(x - s) * S, (y - s) * S, (x + s) * S, (y + s) * S], fill=(236, 232, 224, 170))
    for i in range(12):
        a = r.uniform(0, math.pi * 2); rr = r.uniform(30, 56); x, y = 64 + rr * math.cos(a), 64 + rr * math.sin(a)
        d.ellipse([(x - 3) * S, (y - 3) * S, (x + 3) * S, (y + 3) * S], fill=(240, 120, 40, 255))
    im = im.resize((128, 128), Image.LANCZOS)
    keep('Foguete', im); im.save(P('Flecks', 'Foguete.png'))

# ---------- C4 三角旗 1×1 画 1×3：细木杆 + 燕尾三角旗（旗面在遮罩里，可着色） ----------
def bandeirola():
    c = Canvas(128, 384); m = Image.new('RGBA', (128, 384), (0, 0, 0, 255)); md = ImageDraw.Draw(m)
    flag = [(66, 40), (122, 58), (100, 70), (122, 82), (66, 100)]
    c.poly(flag, '#FFFFFF'); md.polygon(flag, fill=(255, 0, 0, 255))
    c.rect((58, 30, 66, 370), '#6E4A2C'); c.ell((56, 22, 68, 34), '#C9A23A')
    keep('Bandeirola', c.finish(path=P('Props', 'Bandeirola.png'), shade=4))
    m.save(P('Props', 'Bandeirola_m.png'))

# ---------- 纸条（鸽子脖子上解下来的） ----------
def papel():
    c = Canvas(128, 128)
    c.rect((40, 52, 92, 76), '#F0EADA', r=8); c.ell((84, 50, 98, 78), '#E0D8C4')
    for x in (52, 62, 72): c.line([(x, 58), (x, 70)], '#B8AE98', 1)
    c.line([(60, 50), (60, 78)], '#B23A2E', 3); c.line([(60, 78), (54, 92)], '#B23A2E', 2)
    keep('Papel', c.finish(path=P('Props', 'Papel.png'), shade=3))

for f in ('east', 'south', 'north'): touro(f)
for v in 'abcd': boneco(v)
cacos(); pomba(); foguete(); bandeirola(); papel()
if REVIEW:
    names = list(made); W = 150; sheet = Image.new('RGBA', (W * 9, 170 * ((len(names) + 8) // 9)), (232, 226, 212, 255)); d = ImageDraw.Draw(sheet)
    for i, n in enumerate(names):
        im = made[n].copy(); im.thumbnail((128, 128)); x = (i % 9) * W; y = (i // 9) * 170
        sheet.alpha_composite(im, (x + 11 + (128 - im.width) // 2, y + 8 + (128 - im.height) // 2)); d.text((x + 6, y + 148), n, fill=(30, 30, 30, 255))
    sheet.save(os.path.join(REVIEW, '第八批D组_预览.png'))
print(len(made))
