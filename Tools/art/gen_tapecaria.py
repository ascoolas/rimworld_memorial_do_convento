"""挂毯 MD_Tapecaria（3×1，贴墙）：深红底、金边缠枝纹、中间褪色狩猎图、下沿金流苏。
道具朝向 = 背对墙（面向北 = 墙在南边），挂毯画在靠墙那一侧，约 0.4 格厚。
运行：python3 gen_tapecaria.py <Mod/Textures/MemorialDirector 目录> [预览目录]
128px 一格，3px 描边，光从左上，shade=9。"""
import sys, os
from PIL import Image
from artkit import Canvas

OUT = sys.argv[1]; REVIEW = sys.argv[2] if len(sys.argv) > 2 else None
G = 128; SHADE = 9
RED = ('#4E1216', '#7A1E22', '#9A3036'); GOLD = ('#8A6A22', '#C9A23A', '#E8CC70')
SCENE = ('#3E5A3A', '#A8823E', '#D6A884', '#6A4A2E')

def north():
    """面向北：墙在南边 → 挂毯贴着画布下沿。画布 3×1 格。"""
    W, H = 3 * G, G
    c = Canvas(W, H)
    y0, y1 = H - 66, H - 4                      # 布面（靠墙）
    c.rect((10, y0, W - 10, y1), RED[1], 4)
    c.rect((10, y0, W - 10, y0 + 7), GOLD[1])   # 上缘金边（略鼓，受光）
    c.rect((10, y1 - 6, W - 10, y1), GOLD[0])
    for x in range(22, W - 20, 22):              # 缠枝纹：金色小卷
        c.ell((x - 5, y0 + 11, x + 5, y0 + 19), GOLD[1]); c.ell((x - 5, y1 - 18, x + 5, y1 - 10), GOLD[1])
    # 中间褪色的狩猎图：绿地、赭色鹿、人
    sx0, sx1 = 70, W - 70
    c.rect((sx0, y0 + 21, sx1, y1 - 21), SCENE[0], 3)
    c.ell((sx0 + 40, y0 + 25, sx0 + 92, y1 - 25), SCENE[1])
    c.ell((sx0 + 120, y0 + 24, sx0 + 140, y1 - 24), SCENE[2]); c.rect((sx0 + 142, y0 + 26, sx0 + 170, y1 - 26), SCENE[3])
    c.ell((sx1 - 80, y0 + 25, sx1 - 30, y1 - 25), SCENE[1])
    # 房间一侧的金流苏（挂毯下沿垂向房间）
    for x in range(16, W - 12, 9):
        c.rect((x, y0 - 12, x + 4, y0 + 1), GOLD[2] if (x // 9) % 2 else GOLD[1])
    return c

def turned(src, angle):
    c = Canvas(src.w if angle in (0, 180) else src.h, src.h if angle in (0, 180) else src.w)
    c.img = src.img.rotate(angle, expand=True)
    return c

def P(name):
    path = os.path.join(OUT, 'Props', 'Tapecaria', name); os.makedirs(os.path.dirname(path), exist_ok=True); return path

imgs = {}
for rot, ang in (('north', 0), ('south', 180), ('east', -90), ('west', 90)):
    # east：面向东、墙在西 → 下沿转到左边（顺时针 90°）
    imgs[rot] = turned(north(), ang).finish(shade=SHADE, path=P(f'Tapecaria_{rot}.png'))
if REVIEW:
    sheet = Image.new('RGBA', (3 * G + G + 40, 3 * G + 40), (90, 70, 50, 255))
    sheet.alpha_composite(imgs['north'], (10, 10)); sheet.alpha_composite(imgs['south'], (10, 10 + G + 10))
    sheet.alpha_composite(imgs['east'], (3 * G + 30, 10))
    sheet.save(os.path.join(REVIEW, 'MD_Tapecaria_预览.png'))
