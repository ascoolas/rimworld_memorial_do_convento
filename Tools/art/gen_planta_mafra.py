"""修道院蓝图 MD_PlantaMafra（E01 SH31 国王之梦；以后马弗拉工地各集可复用）。
原版蓝图那种半透明蓝：40×30 格，正门在南边正中。三层分开画，镜头剧本一波一波显出来：
  Planta_Muros（外墙、回廊、两翼）、Planta_Torres（正立面两座钟楼）、Planta_Cupula（中央教堂十字 + 穹顶）。
运行：python3 gen_planta_mafra.py <Mod/Textures/MemorialDirector 目录>
32px 一格（远景用）；不描黑边，和游戏蓝图一样只有浅色边。"""
import sys, os, math
from PIL import Image, ImageDraw
OUT = sys.argv[1]; C = 32; W, H = 40, 30
FILL = (90, 150, 230, 120); EDGE = (170, 210, 255, 220)
def canvas(): return Image.new('RGBA', (W * C, H * C), (0, 0, 0, 0))
def cell_rect(d, x0, z0, x1, z1):
    """格子坐标（左下原点，含两端）画一块实心蓝图墙。"""
    X0, X1 = x0 * C, (x1 + 1) * C; Y0, Y1 = (H - 1 - z1) * C, (H - z0) * C
    d.rectangle((X0, Y0, X1 - 1, Y1 - 1), fill=FILL, outline=EDGE, width=2)
def ring(d, x0, z0, x1, z1, gaps=()):
    for x in range(x0, x1 + 1):
        for z in (z0, z1):
            if (x, z) not in gaps: cell_rect(d, x, z, x, z)
    for z in range(z0 + 1, z1):
        for x in (x0, x1):
            if (x, z) not in gaps: cell_rect(d, x, z, x, z)
def save(img, name):
    p = os.path.join(OUT, 'Props', 'PlantaMafra', name); os.makedirs(os.path.dirname(p), exist_ok=True); img.save(p)

# 外墙 + 回廊 + 两翼
im = canvas(); d = ImageDraw.Draw(im)
ring(d, 0, 0, 39, 29, gaps={(19, 0), (20, 0)})            # 外墙，正门两格在南边正中
ring(d, 3, 3, 14, 14); ring(d, 25, 3, 36, 14)            # 两个回廊院
ring(d, 3, 18, 14, 26); ring(d, 25, 18, 36, 26)          # 北边两翼
for x in range(5, 14, 3): cell_rect(d, x, 8, x, 8)        # 回廊柱
for x in range(27, 36, 3): cell_rect(d, x, 8, x, 8)
save(im, 'Planta_Muros.png')
# 钟楼：正立面两角
im = canvas(); d = ImageDraw.Draw(im)
for x0 in (14, 22):
    ring(d, x0, 0, x0 + 3, 3); cell_rect(d, x0 + 1, 1, x0 + 2, 2)
save(im, 'Planta_Torres.png')
# 教堂：十字形中殿 + 穹顶
im = canvas(); d = ImageDraw.Draw(im)
ring(d, 17, 4, 22, 25); ring(d, 12, 15, 27, 20)
cx, cy, r = 20 * C, (H - 17.5) * C, 4.2 * C
d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=FILL, outline=EDGE, width=4)
for a in range(0, 360, 30):
    t = math.radians(a); d.line((cx, cy, cx + r * math.cos(t), cy + r * math.sin(t)), fill=EDGE, width=3)
d.ellipse((cx - r * .35, cy - r * .35, cx + r * .35, cy + r * .35), outline=EDGE, width=3)
save(im, 'Planta_Cupula.png')
