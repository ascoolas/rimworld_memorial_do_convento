# E06 SH89 混乱气泡（2027-01-01 Arend：咒骂、祈祷、恐惧……）：恐惧脸 Medo、咒骂符号 Praga、以为撞见魔鬼 Diabo。画法同 gen_bubbles.py
from PIL import Image, ImageDraw, ImageFont
OUT='Mod/Textures/MemorialDirector/Bubbles/'; S=4; INK=(34,30,30,255)
def new(): im=Image.new('RGBA',(128*S,128*S),(0,0,0,0)); return im,ImageDraw.Draw(im)
def E(d,b,**k): d.ellipse([v*S for v in b],**k)
def P(d,pts,fill,w=5):
    q=[(x*S,y*S) for x,y in pts]; d.polygon(q,fill=fill); d.line(q+[q[0],q[1]],fill=INK,width=w*S,joint='curve')
def L(d,pts,w,c=INK): d.line([(x*S,y*S) for x,y in pts],fill=c,width=w*S,joint='curve')
def save(im,n): im.resize((128,128),Image.LANCZOS).save(OUT+n+'.png')
# 恐惧：脸吓得发青，瞪圆的眼、张大的嘴，一滴冷汗
im,d=new(); E(d,(14,10,114,112),fill=(178,212,222,255),outline=INK,width=6*S)
for x in (44,84): E(d,(x-15,34,x+15,66),fill='white',outline=INK,width=4*S); E(d,(x-4,46,x+4,56),fill=INK)
L(d,[(28,30),(46,20)],5); L(d,[(82,20),(100,30)],5); E(d,(50,74,78,106),fill=(96,30,34,255),outline=INK,width=4*S)
P(d,[(108,20),(100,38),(108,46),(116,38)],(105,165,225,255),3); save(im,'Medo')
# 咒骂：漫画里的 # @ ! 符号
im,d=new(); F='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
for t,x,y,s,c,a in (('#',32,40,62,(214,60,44,255),-10),('@',88,38,58,(232,150,40,255),8),('%',36,92,54,(120,70,150,255),8),('!',90,92,70,(214,60,44,255),12)):
    g=Image.new('RGBA',(100*S,100*S),(0,0,0,0)); ImageDraw.Draw(g).text((50*S,50*S),t,font=ImageFont.truetype(F,s*S),fill=c,anchor='mm',stroke_width=5*S,stroke_fill=INK)
    g=g.rotate(a,resample=Image.BICUBIC); im.alpha_composite(g,(max(0,(x-50)*S),max(0,(y-50)*S)),(max(0,(50-x)*S),max(0,(50-y)*S)))
save(im,'Praga')
# 魔鬼：红脸、两只角、恶笑
im,d=new(); HORN=(236,214,170,255); RED=(204,58,46,255)
P(d,[(26,50),(14,8),(52,30)],HORN); P(d,[(102,50),(114,8),(76,30)],HORN); E(d,(18,24,110,118),fill=RED,outline=INK,width=6*S)
P(d,[(34,54),(58,66),(40,72)],(250,214,80,255),3); P(d,[(94,54),(70,66),(88,72)],(250,214,80,255),3)
P(d,[(36,84),(92,84),(78,102),(50,102)],'white',4); [L(d,[(x,84),(x,102)],3) for x in (50,64,78)]; save(im,'Diabo')
