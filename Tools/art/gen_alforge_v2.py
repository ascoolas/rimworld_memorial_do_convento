"""背袋 v2（2026-12-01 Arend 试拍意见）：小号、素色、斜挎，不要花纹，不要压住身体。
Cheio 鼓、Vazio 瘪。renderUtilityAsPack：正面时包在身后，只从腰侧露出一角；背面时斜带 + 包画在背上；侧面画在近侧胯边。
运行：python3 gen_alforge_v2.py <Textures/MemorialDirector 目录>"""
import sys, os
from artkit import Canvas
OUT = sys.argv[1]
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path
CLOTH = ('#4E3E2A', '#6E5A3E', '#8A7552')

def bag(c, x0, y0, w, h, full):
    if not full: h = int(h * 0.75); y0 += 4
    c.rect((x0, y0, x0 + w, y0 + h), CLOTH[1], r=6 if full else 3)
    c.rect((x0, y0, x0 + w, y0 + 7), CLOTH[0], r=3)                 # 翻盖
    c.line([(x0 + w // 2, y0 + 7), (x0 + w // 2, y0 + 11)], CLOTH[0], 3)   # 扣
    if full: c.line([(x0 + 4, y0 + h - 5), (x0 + w - 4, y0 + h - 5)], CLOTH[0], 1)

def alforge(state, facing):
    full = state == 'Cheio'
    c = Canvas(128, 128)
    if facing == 'south':
        bag(c, 20, 70, 20, 20, full)                                   # 从他左腰（画面左）露出一角
    elif facing == 'north':
        c.line([(46, 34), (84, 76)], CLOTH[0], 5)                       # 斜挎带
        bag(c, 74, 70, 22, 20, full)
    else:
        c.line([(62, 34), (66, 70)], CLOTH[0], 5)
        bag(c, 54, 68, 22, 20, full)
    c.finish(path=P('Apparel', 'Alforge', f'Alforge_{state}_{facing}.png'))

for s in ('Vazio', 'Cheio'):
    for f in ('north', 'south', 'east'):
        alforge(s, f)
print('done')
