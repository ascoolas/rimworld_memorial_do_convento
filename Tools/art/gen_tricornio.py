"""士兵三角帽 Tricórnio（美术顾问 2026-11-30 临时方案）：照王家蓝帽改，去金边，帽檐更宽更塌。
Tricornio：浅灰底，由服装颜色着色（模板里写 颜色="#1F1F21" 得到黑毡帽）。
Tricornio_Borda：直接画成黑帽 + 白色窄边（葡军），服装颜色用白色。
运行：python3 gen_tricornio.py <Textures/MemorialDirector 目录>"""
import sys, os
from artkit import Canvas
OUT = sys.argv[1]
def P(*p):
    path = os.path.join(OUT, *p); os.makedirs(os.path.dirname(path), exist_ok=True); return path

def hat(facing, base, top, edge, name):
    c = Canvas(128, 128)
    if facing == 'south':
        c.poly([(22, 56), (106, 56), (98, 38), (64, 28), (30, 38)], base)        # 宽檐，前角压低
        c.poly([(40, 42), (64, 30), (88, 42), (64, 48)], top)
        c.poly([(22, 56), (30, 50), (36, 56)], top); c.poly([(106, 56), (98, 50), (92, 56)], top)   # 两侧翻起但塌
        if edge: c.line([(22, 56), (106, 56)], edge, 2)
    elif facing == 'north':
        c.poly([(22, 52), (64, 34), (106, 52), (64, 60)], base)
        c.poly([(44, 48), (64, 40), (84, 48), (64, 52)], top)
        if edge: c.line([(22, 52), (64, 34), (106, 52)], edge, 2)
    else:
        c.poly([(28, 56), (104, 52), (94, 34), (62, 28), (36, 36)], base)
        c.poly([(86, 52), (108, 44), (98, 34)], top)
        if edge: c.line([(28, 56), (104, 52)], edge, 2)
    c.finish(path=P('Apparel', name, f'{name}_{facing}.png'))

for f in ('south', 'north', 'east'):
    hat(f, '#C8C8CC', '#E4E4E8', None, 'Tricornio')
    hat(f, '#1F1F21', '#2E2E32', '#E8E6E0', 'Tricornio_Borda')
print('done')
