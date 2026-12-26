# 飞着的海鸥（俯视，头朝上）：身子、左右翅、影子四张。原版画风：粗黑边、平涂两三级明暗。
import os
from PIL import Image, ImageDraw, ImageFilter
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Mod/Textures/MemorialDirector/Props/Gaivota_Voo/'); os.makedirs(OUT,exist_ok=True)
S=4; N=256; INK=(22,22,24,255)
def cv(): i=Image.new('RGBA',(N*S,N*S),(0,0,0,0)); return i,ImageDraw.Draw(i)
def curve(pts,k=14):   # 闭合 Catmull-Rom，轮廓圆滑
    n=len(pts); o=[]
    for i in range(n):
        a,b,c,d=(pts[(i+j-1)%n] for j in range(4))
        for q in range(k):
            t=q/k; o.append(tuple(S*0.5*((2*b[m])+(c[m]-a[m])*t+(2*a[m]-5*b[m]+4*c[m]-d[m])*t*t+(3*b[m]-a[m]-3*c[m]+d[m])*t**3) for m in (0,1)))
    return o
def shape(parts,ink=7):
    """parts=[(点,颜色)]：第一块是轮廓，后面的只画在轮廓里面；外面描一圈黑边。"""
    base,d=cv(); d.polygon(curve(parts[0][0]),fill=parts[0][1]); m=base.getchannel('A')
    for p,c in parts[1:]:
        l,ld=cv(); ld.polygon(curve(p),fill=c); x=Image.new('L',l.size,0); x.paste(l.getchannel('A'),(0,0),m); base.paste(l,(0,0),x)
    out,_=cv(); edge=m
    for _ in range(ink): edge=edge.filter(ImageFilter.MaxFilter(9))
    ink_l=Image.new('RGBA',base.size,INK); out.paste(ink_l,(0,0),edge); out.alpha_composite(base); return out
def save(i,n): i=i.resize((N,N),Image.LANCZOS); i.save(OUT+n+'.png'); return i
W=(242,242,236,255); W2=(214,216,214,255); G=(158,166,176,255); G2=(134,142,154,255); K=(44,46,52,255); Y=(238,170,52,255)
beak=shape([([(128,14),(137,30),(135,50),(121,50),(119,30)],Y)])
body=shape([([(128,34),(148,48),(152,72),(164,110),(160,150),(146,186),(158,226),(128,234),(98,226),(110,186),(96,150),(92,110),(104,72),(108,48)],W),([(150,90),(176,120),(160,170),(142,190),(150,140)],W2),([(128,92),(150,112),(148,152),(128,178),(108,152),(106,112)],G)])
b=beak; b.alpha_composite(body); d=ImageDraw.Draw(b)
for x in (114,142): d.ellipse([S*(x-4),S*54,S*(x+4),S*62],fill=INK)
B=save(b,'Corpo')
# 左翅：肩在右边（x=248），翅尖在左边，往后掠
wing=shape([([(246,92),(196,70),(140,66),(84,96),(22,158),(40,166),(100,146),(150,150),(196,164),(246,166)],W),([(250,84),(196,68),(140,64),(80,96),(14,160),(60,144),(120,120),(180,134),(250,140)],G),([(120,60),(80,94),(10,150),(20,176),(60,162),(78,130)],K)])
L=save(wing,'Asa_L'); R=save(wing.transpose(Image.FLIP_LEFT_RIGHT),'Asa_R')
# 按 def 里的大小和位置拼一张：给影子用，也当预览
def comp(px=256,span=2.0):
    c=Image.new('RGBA',(px,px),(0,0,0,0)); u=px/span; w=int(.9*u)
    for im,x,z in ((L,-.5,.06),(R,.5,.06),(B,0,0)): c.alpha_composite(im.resize((w,w),Image.LANCZOS),(int(px/2+x*u-w/2),int(px/2-z*u-w/2))) if True else None
    return c
full=comp(); sh=Image.new('RGBA',full.size,(0,0,0,255)); sh.putalpha(full.getchannel('A').filter(ImageFilter.GaussianBlur(3))); sh.save(OUT+'Sombra.png')
p=Image.new('RGBA',(620,300),(110,104,90,255)); p.alpha_composite(full,(20,20)); p.alpha_composite(full.resize((64,64),Image.LANCZOS).rotate(-60,expand=True),(360,60)); p.alpha_composite(full.resize((36,36),Image.LANCZOS),(500,80)); p.save('/tmp/gull.png')
