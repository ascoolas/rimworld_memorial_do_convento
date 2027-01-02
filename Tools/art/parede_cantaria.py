"""E07 SH22、SH48–53：砌到一半的白石大墙（正面图，15 格宽），前面搭着两层脚手架。底墙 + 多出来的一排石头 + 刚砌上的一块，各一张。"""
from PIL import Image,ImageDraw,ImageFilter
import random,os
S=96; W=15; H=9; OUT=os.path.join(os.path.dirname(__file__),'../../Mod/Textures/MemorialDirector/Props/Parede_Cantaria/'); os.makedirs(OUT,exist_ok=True)
R=random.Random(1724); CH=48   # 一排石头半格高
def stone(d,x0,y0,x1,y1,r,k=1.0):
    b=r.choice([(214,206,188),(205,197,178),(222,215,199),(197,189,171),(210,200,180)]); b=tuple(int(c*k) for c in b)
    d.rectangle([x0,y0,x1,y1],fill=b,outline=(112,102,86),width=3)
    d.line([x0+4,y0+4,x1-4,y0+4],fill=tuple(min(255,c+22) for c in b),width=3); d.line([x0+4,y1-4,x1-4,y1-4],fill=tuple(c-26 for c in b),width=3)
    for _ in range(3):
        a=r.uniform(x0+8,x1-12); e=r.uniform(y0+10,y1-12); d.line([a,e,a+r.uniform(4,14),e+r.uniform(-3,3)],fill=tuple(c-18 for c in b),width=2)
def course(d,row,x0=0,x1=W*S):
    """row 从下往上数；每排错缝"""
    y1=H*S-row*CH; y0=y1-CH; x=x0-(row%2)*52; r=random.Random(900+row); k=0.86+0.14*min(1,row/5)   # 墙根潮、暗一点
    while x<x1:
        w=r.choice([88,104,120,136]); stone(d,max(x0,x),y0,min(x1,x+w),y1,r,k); x+=w
def plank(d,z):
    y=H*S-int(z*S)
    d.rectangle([40,y,W*S-40,y+12],fill=(122,84,52),outline=(40,28,18),width=3)
def poles(d):
    for i in range(6):
        x=60+i*(W*S-120)//5; d.rectangle([x-6,30,x+6,H*S-4],fill=(104,72,46),outline=(40,28,18),width=3)
im=Image.new('RGBA',(W*S,H*S),(0,0,0,0)); d=ImageDraw.Draw(im)
ROWS=14
for r in range(ROWS): course(d,r)
# 最上面没砌齐：左右各伸上去一截
course(d,ROWS,0,5*S); course(d,ROWS,11*S,W*S); course(d,ROWS+1,0,2*S)
sh=Image.new('RGBA',im.size,(0,0,0,0)); s2=ImageDraw.Draw(sh)
for z in (2.5,5.2): y=H*S-int(z*S); s2.rectangle([40,y+12,W*S-40,y+30],fill=(30,22,16,90))
im.alpha_composite(Image.composite(sh.filter(ImageFilter.GaussianBlur(5)),Image.new('RGBA',im.size,(0,0,0,0)),im.split()[3]))
d=ImageDraw.Draw(im); poles(d); plank(d,2.5); plank(d,5.2); im.save(OUT+'Parede.png')
ex=Image.new('RGBA',im.size,(0,0,0,0)); e=ImageDraw.Draw(ex); course(e,ROWS,5*S,11*S); poles_=ImageDraw.Draw(ex); ex.save(OUT+'Fiada_Nova.png')   # 新砌的一排，补上中间的缺口
b=Image.new('RGBA',(120,CH+4),(0,0,0,0)); stone(ImageDraw.Draw(b),2,2,116,CH+1,random.Random(5)); b.save(OUT+'Bloco.png')
v=Image.new('RGBA',(W*S+200,H*S+150),(110,120,80,255)); v.alpha_composite(im,(100,60)); v.resize((820,int((H*S+150)*820/(W*S+200)))).save('/tmp/par.png')
# 一片黑云的影子（SH26）：右边软边，整张盖过画面
g=Image.new('L',(520,8)); 
for x in range(520): 
    for y in range(8): g.putpixel((x,y),int(150*min(1,(519-x)/150)))
n=Image.new('RGBA',(520,8),(14,16,24,0)); n.putalpha(g); n.save(os.path.join(OUT,'../Cortina_Negra.png'))
