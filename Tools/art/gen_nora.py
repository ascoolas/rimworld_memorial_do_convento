"""水车 MD_Nora（3×3，M4 阿威罗庄园 E02–E06）：驴拉的畜力水车，俯视。
三层：Nora_Base（井、石台、木架、竖轮和一串陶斗、出水槽，3×3）
      Nora_Roda（横着的齿轮 + 长拉杆，6×6，状态 转 时自转）
运行：python3 gen_nora.py <Mod/Textures/MemorialDirector 目录> [预览目录]
128px 一格，3px 描边，光从左上，shade=9（与第六批一致）。"""
import sys, os, math
from PIL import Image
from artkit import Canvas, hexc

OUT = sys.argv[1]; REVIEW = sys.argv[2] if len(sys.argv) > 2 else None
G = 128; SHADE = 9
WOOD = ('#3E2A1C', '#5A3E28', '#7A5A3A'); STONE = ('#7E776C', '#A09888', '#C2BAA8')
WATER = ('#2E5A7A', '#4A80A0', '#9CC8DC'); CLAY = ('#7A3A22', '#B8643C', '#D88A5A')
IRON = ('#26262A', '#3E3E44', '#62626A')
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

def base():
    c = Canvas(3 * G, 3 * G); cx, cy = 1.5 * G, 1.5 * G
    # 圆形石台
    c.ell((cx - 176, cy - 172, cx + 176, cy + 180), STONE[0]); c.ell((cx - 168, cy - 166, cx + 168, cy + 170), STONE[1])
    for a in range(0, 360, 30):   # 石块缝
        r0, r1 = 120, 166; t = math.radians(a)
        c.line([(cx + r0 * math.cos(t), cy + r0 * math.sin(t)), (cx + r1 * math.cos(t), cy + r1 * math.sin(t))], STONE[0], 2)
    c.arc((cx - 168, cy - 166, cx + 168, cy + 170), 190, 290, STONE[2], 5)
    # 井口（偏下，竖轮跨在上面）
    wx, wy = cx, cy + 104
    c.rect((wx - 62, wy - 36, wx + 62, wy + 36), STONE[0], 10); c.rect((wx - 50, wy - 26, wx + 50, wy + 26), '#14202A', 6)
    c.line([(wx - 50, wy + 8), (wx + 50, wy + 8)], WATER[0], 3)
    # 竖轮：俯视是一条木框，两边一串陶斗
    c.rect((wx - 46, wy - 6, wx + 46, wy + 6), WOOD[1], 3)
    for i, y in enumerate(range(int(wx - 40), int(wx + 42), 14)):
        side = -1 if i % 2 else 1
        c.ell((y - 7, wy + side * 13 - 9, y + 7, wy + side * 13 + 9), CLAY[1]); c.ell((y - 3, wy + side * 13 - 4, y + 3, wy + side * 13 + 4), '#2A1610')
    # 竖轮轴连到中心
    c.rect((wx - 5, cy - 6, wx + 5, wy - 6), WOOD[2])
    # 出水槽（往东）
    c.rect((wx + 56, wy - 12, cx + 190, wy + 12), WOOD[0]); c.rect((wx + 58, wy - 6, cx + 190, wy + 6), WATER[1])
    c.line([(wx + 60, wy - 4), (cx + 188, wy - 4)], WATER[2], 2)
    # 四根木柱撑中轴
    for dx, dy in ((-84, -40), (84, -40)):
        c.rect((cx + dx - 10, cy + dy - 10, cx + dx + 10, cy + dy + 10), WOOD[0], 3)
    c.line([(cx - 84, cy - 40), (cx + 84, cy - 40)], WOOD[1], 8)
    # 驴走的圈：踩实的土
    return c

def roda():
    """横齿轮 + 拉杆。画布 6×6，中心 = 水车中心；拉杆朝东伸到约 2.6 格。"""
    c = Canvas(6 * G, 6 * G); cx = cy = 3 * G
    R = 66
    c.ell((cx - R, cy - R, cx + R, cy + R), WOOD[1]); c.ell((cx - R + 14, cy - R + 14, cx + R - 14, cy + R - 14), WOOD[0])
    for a in range(0, 180, 45):   # 辐条
        t = math.radians(a)
        c.line([(cx - (R - 10) * math.cos(t), cy - (R - 10) * math.sin(t)), (cx + (R - 10) * math.cos(t), cy + (R - 10) * math.sin(t))], WOOD[2], 9)
    for a in range(0, 360, 20):   # 齿（木销）
        t = math.radians(a)
        x, y = cx + (R - 6) * math.cos(t), cy + (R - 6) * math.sin(t)
        c.ell((x - 6, y - 6, x + 6, y + 6), WOOD[2])
    c.arc((cx - R, cy - R, cx + R, cy + R), 190, 280, WOOD[2], 4)
    c.ell((cx - 20, cy - 20, cx + 20, cy + 20), IRON[1]); c.ell((cx - 9, cy - 9, cx + 9, cy + 9), IRON[2])
    # 拉杆（almanjarra）：一根长木杆朝东，末端是驴轭
    L = 2.6 * G
    c.rect((cx + 10, cy - 9, cx + L, cy + 9), WOOD[1], 5); c.line([(cx + 14, cy - 6), (cx + L - 4, cy - 6)], WOOD[2], 3)
    c.rect((cx + L - 14, cy - 34, cx + L + 4, cy + 34), WOOD[0], 6)       # 轭
    c.line([(cx + L - 6, cy - 30), (cx + L - 6, cy + 30)], WOOD[2], 2)
    c.line([(cx + L - 30, cy - 9), (cx + L - 10, cy - 28)], '#8A6A42', 3)  # 绳
    c.line([(cx + L - 30, cy + 9), (cx + L - 10, cy + 28)], '#8A6A42', 3)
    return c

base().finish(shade=SHADE, path=P('Props/Nora/Nora_Base.png'))
roda().finish(shade=SHADE, path=P('Props/Nora/Nora_Roda.png'))
# 影子：整体压暗的椭圆，略往右下偏
sh = Image.new('RGBA', (3 * G, 3 * G), (0, 0, 0, 0))
from PIL import ImageDraw, ImageFilter
ImageDraw.Draw(sh).ellipse((30, 40, 3 * G - 10, 3 * G - 6), fill=(0, 0, 0, 255))
sh = sh.filter(ImageFilter.GaussianBlur(10)); sh.save(P('Props/Nora/Nora_Sombra.png'))
if REVIEW:
    os.makedirs(REVIEW, exist_ok=True)
    bg = Image.new('RGBA', (6 * G, 6 * G), hexc('#8A8460'))
    s = Image.open(P('Props/Nora/Nora_Sombra.png')); s.putalpha(s.getchannel('A').point(lambda v: v * 35 // 100))
    bg.alpha_composite(s, (int(1.5 * G + 16), int(1.5 * G + 16)))
    bg.alpha_composite(Image.open(P('Props/Nora/Nora_Base.png')), (int(1.5 * G), int(1.5 * G)))
    r = Image.open(P('Props/Nora/Nora_Roda.png'))
    bg.alpha_composite(r, (0, 0))
    bg.save(os.path.join(REVIEW, 'nora.png'))
