# 瘟疫里穷人的薄皮棺材，搁在两根抬杠上（横着抬，朝东西走；四个人在四角）。2.8×1.6 格，每格 128 px，4 倍超采样。
from PIL import Image, ImageDraw
S=4; PX=128*S; W,H=int(2.8*PX),int(1.6*PX)
im=Image.new('RGBA',(W,H)); d=ImageDraw.Draw(im); L=5*S*2
INK=(28,20,16,255)
def box(x0,z0,x1,z1,c,w=L): d.rectangle([x0*PX,z0*PX,x1*PX,z1*PX],fill=c,outline=INK,width=w)
for z in (0.42,1.12):   # 两根抬杠
    box(0.03,z,2.77,z+0.12,(104,74,48,255),L//2)
# 棺身：六边形盖子 + 朝镜头那面侧板
top=[(0.38,0.44),(0.72,0.28),(2.30,0.40),(2.42,0.50),(2.42,0.86),(2.30,0.96),(0.72,1.08),(0.38,0.92)]
side=[(0.38,0.92),(0.72,1.08),(2.30,0.96),(2.42,0.86),(2.42,1.06),(2.30,1.18),(0.72,1.32),(0.38,1.14)]
P=lambda q:[(x*PX,z*PX) for x,z in q]
d.polygon(P(side),fill=(98,68,44,255)); d.line(P(side+side[:1]),fill=INK,width=L,joint='curve')
d.polygon(P(top),fill=(150,110,72,255))
for a,b in (((0.45,0.60),(2.42,0.60)),((0.40,0.77),(2.42,0.75))): d.line(P([a,b]),fill=(112,80,52,255),width=L//3)   # 板缝
d.line(P([(0.80,0.33),(2.26,0.43)]),fill=(182,140,98,255),width=L//2)   # 受光的棱
d.line(P(top+top[:1]),fill=INK,width=L,joint='curve')
d.rectangle([*P([(0.80,0.64)])[0],*P([(1.75,0.71)])[0]],fill=(66,45,30,255)); d.rectangle([*P([(1.00,0.48)])[0],*P([(1.07,0.90)])[0]],fill=(66,45,30,255))   # 炭笔画的十字
for x,z in ((0.62,0.42),(0.62,0.94),(1.5,0.41),(1.5,0.95),(2.3,0.5),(2.3,0.86)): d.ellipse([x*PX-9*S,z*PX-9*S,x*PX+9*S,z*PX+9*S],fill=(52,48,46,255))
im.resize((W//S,H//S),Image.LANCZOS).save('/home/claude/rimworld/Mod/Textures/MemorialDirector/Props/Caixao_Tabuas.png')
