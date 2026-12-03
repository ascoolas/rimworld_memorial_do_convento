"""军医托盘 MD_Bandeja（S05 SH56a/SH57：放断手）。锡镴浅盘，带一圈翻边和几点血。
运行：python3 gen_bandeja.py <Mod/Textures/MemorialDirector 目录>
128px 一格，3px 描边，光从左上，shade=9（与第六批一致）。"""
import sys, os
from artkit import Canvas
OUT = sys.argv[1]
c = Canvas(128, 128)
# 外沿（锡镴，低饱和灰）
c.rect((10, 22, 118, 106), '#6E6E6A', r=14)
c.rect((16, 28, 112, 100), '#9A9A94', r=10)
# 盘底
c.rect((22, 34, 106, 94), '#878781', r=8)
# 左上高光
c.line([(20, 30), (108, 30)], '#C4C4BC', 3)
c.line([(14, 34), (14, 92)], '#B4B4AC', 2)
# 几点血（暗红，柔和）
c.ell((40, 70, 58, 82), '#5E2622')
c.ell((74, 46, 84, 54), '#6A2C26')
c.ell((86, 78, 92, 83), '#5E2622')
path = os.path.join(OUT, 'Props', 'Bandeja.png'); os.makedirs(os.path.dirname(path), exist_ok=True)
c.finish(path=path, shade=9)
print(path)
