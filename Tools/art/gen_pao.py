"""第五批第 2 项：面包与面包布包（全剧母题，E02 起每集）。规格：/mnt/project-files/art/贴图规格_第五批_马夫拉工地与布里蒙达之眼.md §2
运行：python3 gen_pao.py <Textures/MemorialDirector 目录>"""
import sys, os
from artkit import Canvas

OUT = sys.argv[1]
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

CRUST = ('#7E4E22', '#B07838', '#CC9550'); CRUMB = ('#C8B080', '#E8D4A8')
LINEN = ('#B8B4A8', '#E0DCD0', '#F6F4EC'); WICKER = ('#7A6040', '#A88A5A', '#C9AC7A')

def loaf(c, x, y, w, h):
    """扁圆乡村面包，顶上一道裂口露出浅色面心。"""
    c.ell((x - w / 2, y - h / 2 + 4, x + w / 2, y + h / 2 + 4), CRUST[0])      # 底边暗部
    c.ell((x - w / 2, y - h / 2, x + w / 2, y + h / 2), CRUST[1])
    c.ell((x - w / 2 + 6, y - h / 2 + 3, x + w / 6, y - h / 8), CRUST[2])        # 左上受光
    c.poly([(x - w * 0.30, y - 2), (x - w * 0.05, y - h * 0.16), (x + w * 0.30, y - 4), (x + w * 0.05, y + h * 0.10)], CRUMB[1])
    c.line([(x - w * 0.30, y - 2), (x + w * 0.30, y - 4)], CRUMB[0], 2)

def pao(letter, loaves, basket=False):
    c = Canvas(128, 128)
    if basket:
        c.ell((10, 40, 118, 112), WICKER[0]); c.ell((14, 42, 114, 104), WICKER[1])
        for k in range(6): c.line([(20 + k * 17, 50), (24 + k * 17, 100)], WICKER[0], 2)
    for (x, y, w, h) in loaves: loaf(c, x, y, w, h)
    if basket: c.arc((14, 70, 114, 116), 10, 170, WICKER[2], 4)
    c.finish(path=P('Props', 'Food', 'Pao', f'Pao_{letter}.png'), shade=6)

def naco():
    """掰下来的一块：一边圆的表皮，一边毛糙的断面。"""
    c = Canvas(128, 128)
    c.poly([(30, 60), (44, 40), (72, 34), (96, 46), (100, 66), (90, 84), (60, 92), (36, 84)], CRUST[1])
    c.poly([(44, 40), (72, 34), (96, 46), (84, 52), (60, 48)], CRUST[2])
    # 断面：锯齿边、浅色面心、几个气孔
    c.poly([(30, 60), (36, 84), (60, 92), (64, 80), (56, 74), (60, 66), (50, 62), (46, 54)], CRUMB[1])
    for (x, y) in ((44, 70), (52, 80), (40, 76)): c.ell((x, y, x + 5, y + 4), CRUMB[0])
    c.finish(path=P('Props', 'Food', 'Pao_Naco.png'), shade=6)

def pano():
    """折好的白麻布包着面包，布角露出一点面包。"""
    c = Canvas(128, 128)
    c.ell((50, 30, 98, 62), CRUST[1]); c.ell((56, 32, 80, 46), CRUST[2])        # 露出的面包
    c.poly([(16, 56), (60, 40), (112, 52), (108, 96), (60, 108), (20, 94)], LINEN[1])
    c.poly([(16, 56), (60, 40), (64, 70), (20, 80)], LINEN[2])                    # 翻起的布角
    c.line([(60, 40), (64, 70), (60, 108)], LINEN[0], 2)
    c.line([(64, 70), (112, 52)], LINEN[0], 2)
    c.finish(path=P('Props', 'Food', 'Pano_Pao.png'), shade=6)

pao('a', [(64, 66, 70, 46)])
pao('b', [(46, 58, 60, 40), (82, 74, 62, 42)])
pao('c', [(40, 64, 46, 32), (74, 58, 46, 32), (58, 82, 48, 34), (90, 80, 42, 30)], basket=True)
naco(); pano()
print('ok')
