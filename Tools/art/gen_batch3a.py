"""第三批 A 组（跨集复用）贴图。规格：/mnt/project-files/art/贴图规格_第三批_E01其余.md
运行：python3 gen_batch3a.py <Textures/MemorialDirector 目录>"""
import sys, os, math
from artkit import Canvas, rot, hexc
from PIL import Image, ImageOps

OUT = sys.argv[1]
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

# 第三批新增调色板（暗、基、亮）
GOLD = ('#7A5A1E', '#C09A3A', '#F0D278'); SILVER = ('#6E7078', '#B4B8C0', '#E8ECF0')
CRIMSON = ('#4A1018', '#7A1E28', '#A8343E'); ROYAL = ('#141E3A', '#24345E', '#3A4E82')
CANDLE = ('#C8B488', '#EEE2C0', '#FFF6DC'); BLACK = ('#141416', '#24242A', '#3A3A42')
LINEN = ('#B8B4A8', '#E0DCD0', '#F6F4EC'); IRON = ('#2E2E34', '#4A4A52', '#6E6E78')
OAK = ('#3E2A1C', '#5A3E28', '#7A5A3A'); SHUTTER = ('#1E3226', '#2E4A38', '#44664F')
FLAME = '#F0B040'; MARBLE = ('#B4AEA2', '#E6E2DA', '#F6F4EE')

def save_rot(img, path, deg):
    img.rotate(deg, expand=True).save(path)

# ---------- A1. 窗户：窗洞透明，只画窗套、窗台、两扇向内开的百叶 ----------
def window():
    c = Canvas(128, 128)
    # 厚窗套（左右画到画布边，和相邻墙段对齐）
    c.rect((0, 10, 128, 118), LINEN[1])
    c.rect((0, 10, 128, 16), LINEN[2])
    # 百叶：两扇贴着窗套内侧斜开
    for side in (-1, 1):
        x_h = 64 + side * 37                     # 铰链
        pts = [(x_h, 24), (x_h + side * 20, 30), (x_h + side * 20, 96), (x_h, 102)]
        c.poly(pts, SHUTTER[1])
        for k in range(5):                       # 百叶条
            y = 38 + k * 12
            c.line([(x_h + side * 2, y), (x_h + side * 18, y + 2)], SHUTTER[0], 2)
        c.line([(x_h, 24), (x_h, 102)], SHUTTER[2], 2)
    # 窗台石条（画面下沿 = 窗朝外的一侧）
    c.rect((6, 104, 122, 122), LINEN[0])
    c.rect((6, 104, 122, 109), LINEN[1])
    # 窗洞挖空（约 70×70）
    c.erase_rect((29, 24, 99, 100))
    # 百叶重画在窗洞边缘外沿（挖空后补回可见部分）
    img = c.finish()
    img.save(P('Props', 'Window', 'Window_south.png'))
    save_rot(img, P('Props', 'Window', 'Window_north.png'), 180)
    save_rot(img, P('Props', 'Window', 'Window_east.png'), 90)

window()

# ---------- A2. 烛台：落地三枝，128×256，底部对齐所在格 ----------
def candelabro(name, metal, lit):
    c = Canvas(128, 256)
    d, b, l = metal
    # 三脚底座
    c.poly([(40, 246), (64, 222), (88, 246), (80, 250), (64, 236), (48, 250)], b)
    c.ell((52, 214, 76, 230), b); c.ell((56, 216, 66, 222), l)
    # 立柱 + 两节球
    c.rect((60, 96, 68, 222), b); c.rect((60, 96, 63, 222), l)
    for y in (150, 186):
        c.ell((54, y - 7, 74, y + 7), b); c.ell((57, y - 5, 64, y), l)
    # 三枝：中枝直上，左右弯臂
    c.line([(64, 104), (40, 96), (30, 80), (30, 66)], b, 6)
    c.line([(64, 104), (88, 96), (98, 80), (98, 66)], b, 6)
    for x in (30, 64, 98):
        y0 = 66 if x != 64 else 52
        c.ell((x - 12, y0 - 2, x + 12, y0 + 8), b)          # 烛盘
        c.ell((x - 8, y0 - 1, x - 1, y0 + 3), l)
        c.rect((x - 5, y0 - 34, x + 5, y0 + 2), CANDLE[1])  # 蜡烛
        c.rect((x - 5, y0 - 34, x - 2, y0 + 2), CANDLE[2])
        c.line([(x, y0 - 34), (x, y0 - 40)], '#1A1614', 2)  # 烛芯
        if lit:
            c.poly([(x, y0 - 56), (x + 5, y0 - 44), (x, y0 - 38), (x - 5, y0 - 44)], FLAME)
            c.poly([(x, y0 - 48), (x + 2, y0 - 43), (x, y0 - 40), (x - 2, y0 - 43)], '#FFF0B0')
    c.finish(path=P('Props', 'Candelabro', f'{name}.png'))

for metal, pre in ((GOLD, 'Candelabro'), (IRON, 'Candelabro_Ferro')):
    candelabro(pre + '_Aceso', metal, True)
    candelabro(pre + '_Apagado', metal, False)

# ---------- A3. 圣像：白袍底图，def 着色；三种姿态 ----------
def santo(pose):
    c = Canvas(128, 128)
    R = ('#9C9890', '#D8D4CC', '#F2F0EA')     # 袍子灰白，留给着色
    c.ell((40, 8, 88, 26), GOLD[1]); c.ell((46, 12, 82, 22), (0, 0, 0, 0))   # 光环
    c.erase([(46, 12), (82, 12), (82, 22), (46, 22)])
    c.arc((40, 8, 88, 26), 0, 360, GOLD[1], 4)
    c.poly([(52, 34), (76, 34), (88, 116), (40, 116)], R[1])                 # 袍
    c.poly([(52, 34), (60, 34), (50, 116), (40, 116)], R[2])
    c.rect((38, 112, 90, 122), MARBLE[0], r=2)                               # 底座
    c.line([(64, 48), (62, 112)], R[0], 2); c.line([(72, 52), (78, 110)], R[0], 2)
    c.ell((54, 16, 74, 38), R[1]); c.ell((56, 18, 64, 28), R[2])             # 头（同色，大理石感）
    if pose == 'A':   # 右手抬起祝福
        c.line([(70, 46), (84, 40), (88, 26)], R[1], 8)
        c.line([(88, 26), (88, 20)], R[2], 4)
        c.line([(56, 48), (50, 70)], R[1], 8)
    elif pose == 'B': # 抱书
        c.line([(56, 48), (58, 66)], R[1], 8); c.line([(72, 48), (70, 66)], R[1], 8)
        c.rect((52, 58, 78, 76), '#6A3A22', r=2); c.rect((54, 60, 76, 63), GOLD[1])
    else:             # 双手合十
        c.line([(56, 48), (64, 60)], R[1], 8); c.line([(72, 48), (64, 60)], R[1], 8)
        c.poly([(61, 44), (67, 44), (66, 60), (62, 60)], R[2])
    c.finish(path=P('Props', 'Santo', f'Santo_{pose}.png'))

for p in 'ABC':
    santo(p)

# ---------- A4. 华盖：3×3，方形锦缎顶篷半透明，四角细杆，流苏 ----------
def palio():
    c = Canvas(384, 384)
    poles = [(64, 64), (320, 64), (64, 320), (320, 320)]
    for x, y in poles:
        c.ell((x - 10, y - 10, x + 10, y + 10), GOLD[1]); c.ell((x - 5, y - 6, x + 1, y), GOLD[2])
    img = c.finish()
    t = Canvas(384, 384)
    # 顶篷（中间微微下垂：边缘向内收的弧形）
    pts = []
    for i in range(21): pts.append((64 + i * 12.8, 64 + 10 * math.sin(math.pi * i / 20)))
    for i in range(21): pts.append((320 - 10 * math.sin(math.pi * i / 20), 64 + i * 12.8))
    for i in range(21): pts.append((320 - i * 12.8, 320 - 10 * math.sin(math.pi * i / 20)))
    for i in range(21): pts.append((64 + 10 * math.sin(math.pi * i / 20), 320 - i * 12.8))
    t.poly(pts, CRIMSON[1])
    t.poly([(96, 96), (288, 96), (288, 140), (96, 140)], CRIMSON[2])     # 褶的亮面
    t.line([(192, 92), (192, 292)], GOLD[1], 8); t.line([(110, 192), (274, 192)], GOLD[1], 8)   # 金线十字
    for k in range(4):
        t.line([(100 + k * 60, 300), (100 + k * 60 + 30, 300)], CRIMSON[0], 2)
    for x in range(72, 316, 14):                                          # 流苏
        for y0, y1 in ((60, 52), (324, 334)):
            t.line([(x, y0), (x, y1)], GOLD[1], 4)
    for y in range(72, 316, 14):
        for x0, x1 in ((60, 52), (324, 334)):
            t.line([(x0, y), (x1, y)], GOLD[1], 4)
    top = t.finish()
    a = top.getchannel('A').point(lambda v: int(v * 0.55))
    top.putalpha(a)
    Image.alpha_composite(img, top).save(P('Props', 'Palio.png'))

palio()

# ---------- A5. 圣像肩舆：3×2 镀金台 + 两根抬杆，512 画布，不含圣像 ----------
def andor():
    c = Canvas(512, 512)
    cx, cy = 256, 256
    # 抬杆（东西向，前后各伸出 1 格）
    for y in (cy - 70, cy + 70):
        c.rect((0, y - 7, 512, y + 7), OAK[1]); c.line([(4, y - 3), (508, y - 3)], OAK[2], 2)
        for x in (8, 504): c.rect((x - 6, y - 9, x + 6, y + 9), GOLD[1])
    # 平台 3×2 格 = 384×256（含杆）；台面 300×180
    c.rect((cx - 160, cy - 100, cx + 160, cy + 100), GOLD[0], r=8)
    c.rect((cx - 150, cy - 90, cx + 150, cy + 90), GOLD[1], r=6)
    c.rect((cx - 150, cy - 90, cx + 150, cy - 78), GOLD[2])
    c.rect((cx - 110, cy - 60, cx + 110, cy + 60), CRIMSON[1], r=4)        # 台上红布
    c.rect((cx - 40, cy - 30, cx + 40, cy + 30), GOLD[1], r=4)             # 圣像底座
    # 四角花瓶插花
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = cx + sx * 128, cy + sy * 68
            c.ell((x - 14, y - 14, x + 14, y + 14), GOLD[0]); c.ell((x - 10, y - 10, x + 10, y + 10), GOLD[1])
            for k, col in enumerate(('#F6F4EC', '#F4A6C0', '#F6F4EC', '#F4A6C0', '#F6F4EC')):
                a = k * 72
                px, py = x + 12 * math.cos(math.radians(a)), y + 12 * math.sin(math.radians(a))
                c.ell((px - 6, py - 6, px + 6, py + 6), col)
            c.ell((x - 4, y - 4, x + 4, y + 4), '#E8C547')
    img = c.finish()
    img.save(P('Props', 'Andor', 'Andor_east.png'))
    save_rot(img, P('Props', 'Andor', 'Andor_north.png'), 90)
    save_rot(img, P('Props', 'Andor', 'Andor_south.png'), 90)

andor()

# ---------- A6. 旗幡：武器贴图 128×256，高杆 + 顶端十字 + 方旗 + 流苏 ----------
def estandarte(name, bg, figure):
    c = Canvas(128, 256)
    c.rect((61, 18, 67, 250), OAK[1]); c.rect((61, 18, 63, 250), OAK[2])
    c.rect((58, 4, 70, 30), GOLD[1]); c.rect((50, 12, 78, 18), GOLD[1])        # 十字
    c.rect((30, 36, 98, 40), GOLD[1])                                         # 横杆
    c.rect((32, 40, 96, 132), bg[1]); c.rect((32, 40, 96, 46), bg[2])         # 旗面
    c.rect((32, 126, 96, 132), GOLD[1])
    for x in range(34, 96, 6): c.line([(x, 132), (x, 142)], GOLD[1], 3)       # 流苏
    W = LINEN[2]
    if figure == 'Virgem':   # 圣母：头罩斗篷的三角剪影 + 光环
        c.arc((54, 52, 74, 68), 180, 360, GOLD[2], 3)
        c.ell((58, 56, 70, 70), W)
        c.poly([(64, 62), (80, 120), (48, 120)], W)
        c.line([(60, 82), (68, 82)], bg[1], 3)
    else:                    # 十字架上的基督
        c.rect((62, 50, 66, 122), W); c.rect((44, 64, 84, 68), W)
        c.ell((60, 54, 68, 62), W)
        c.poly([(60, 66), (68, 66), (66, 100), (62, 100)], W)
    c.finish(path=P('Weapons', f'Estandarte_{name}.png'))

estandarte('Virgem', ROYAL, 'Virgem')
estandarte('Cristo', CRIMSON, 'Cristo')

# ---------- A7. 赎罪者尖帽：白麻布尖帽 + 面罩；彩带六色预先合成（不用运行时着色） ----------
FITA = {'Rosa': '#F4A6C0', 'Verde': '#3BA55C', 'Amarelo': '#E8C547', 'Lilas': '#B79FD8', 'Vermelho': '#C0392B', 'Azul': '#6EC1E4'}

def capirote(facing, ribbon):
    c = Canvas(128, 128)
    # 头部在原版帽子贴图里大约位于 (64, 64)，高出头顶约 0.8 格
    if facing == 'south':
        c.poly([(64, 6), (84, 56), (44, 56)], LINEN[1]); c.poly([(64, 6), (64, 56), (44, 56)], LINEN[2])
        c.poly([(42, 52), (86, 52), (90, 104), (38, 104)], LINEN[1])        # 面罩垂到胸前
        c.ell((50, 64, 60, 72), BLACK[0]); c.ell((68, 64, 78, 72), BLACK[0])  # 眼洞
        c.line([(46, 96), (82, 96)], LINEN[0], 2)
        tip = (64, 10); ends = [(50, 40), (78, 44)]
    elif facing == 'north':
        c.poly([(64, 6), (84, 56), (44, 56)], LINEN[1]); c.poly([(64, 6), (84, 56), (64, 56)], LINEN[0])
        c.poly([(42, 52), (86, 52), (88, 92), (40, 92)], LINEN[1])
        tip = (64, 10); ends = [(48, 50), (80, 52)]
    else:  # east
        c.poly([(68, 6), (88, 54), (46, 56)], LINEN[1]); c.poly([(68, 6), (68, 55), (46, 56)], LINEN[2])
        c.poly([(46, 52), (88, 52), (96, 100), (52, 104)], LINEN[1])
        c.ell((80, 64, 90, 72), BLACK[0])
        tip = (68, 10); ends = [(48, 44), (40, 60)]
    if ribbon:
        col = FITA[ribbon]
        for ex, ey in ends:
            c.line([tip, ((tip[0] + ex) / 2 - 4, (tip[1] + ey) / 2), (ex, ey)], col, 5)
    name = 'Capirote_Base' if not ribbon else f'Capirote_{ribbon}'
    c.finish(path=P('Apparel', 'Capirote', f'{name}_{facing}.png'))

for f in ('south', 'north', 'east'):
    capirote(f, None)
    for r in FITA: capirote(f, r)

# ---------- A8. 马车：车厢 2×3 + 辕杆，512 画布；车顶开透明天窗，乘客从上面看得见 ----------
def coche():
    c = Canvas(512, 512)
    cx, cy = 236, 256
    # 辕杆（朝东伸出）
    for y in (cy - 30, cy + 30):
        c.rect((cx + 120, y - 5, 506, y + 5), BLACK[1])
    c.rect((cx + 150, cy - 34, cx + 162, cy + 34), BLACK[1])
    # 四个大轮（后轮大）
    def wheel(x, y, r):
        c.ell((x - r, y - 14, x + r, y + 14), BLACK[1])
        c.ell((x - r + 6, y - 9, x + r - 6, y + 9), BLACK[2])
        for k in range(-3, 4): c.line([(x + k * r / 4, y - 9), (x + k * r / 4, y + 9)], BLACK[0], 2)
        c.ell((x - 8, y - 6, x + 8, y + 6), GOLD[1])
    for y in (cy - 112, cy + 112):
        wheel(cx - 90, y, 58); wheel(cx + 90, y, 44)
    # 车厢（东西 3 格、南北 2 格 → 300×220）
    c.rect((cx - 150, cy - 104, cx + 150, cy + 104), CRIMSON[0], r=18)
    c.rect((cx - 140, cy - 94, cx + 140, cy + 94), CRIMSON[1], r=14)
    c.rect((cx - 140, cy - 94, cx + 140, cy - 82), CRIMSON[2], r=6)
    for box in ((cx - 144, cy - 98, cx + 144, cy - 92), (cx - 144, cy + 92, cx + 144, cy + 98)):
        c.rect(box, GOLD[1])                                                 # 镀金线脚
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = cx + sx * 128, cy + sy * 80
            c.ell((x - 14, y - 14, x + 14, y + 14), GOLD[1]); c.ell((x - 6, y - 8, x + 2, y), GOLD[2])
    # 天窗：约 1×1 格透明，乘客座位在下面；边框镀金
    c.rect((cx - 70, cy - 70, cx + 70, cy + 70), GOLD[1], r=8)
    c.erase_rect((cx - 62, cy - 62, cx + 62, cy + 62))
    img = c.finish()
    img.save(P('Props', 'Coche', 'Coche_east.png'))
    save_rot(img, P('Props', 'Coche', 'Coche_north.png'), 90)
    save_rot(img, P('Props', 'Coche', 'Coche_south.png'), -90)

coche()
print('done')
