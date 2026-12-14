# 气泡图标：放进原版思考气泡（Mote_ThoughtGood）里的图，原版风格：彩色填充 + 深色描边。
# 产物：Mod/Textures/MemorialDirector/Bubbles/*.png（128×128）
import os
from PIL import Image, ImageDraw, ImageFont
SRC='Mod/Textures/MemorialDirector/Flecks/'; OUT='Mod/Textures/MemorialDirector/Bubbles/'
os.makedirs(OUT,exist_ok=True)
def recolor(name,tint,out):
    im=Image.open(SRC+name+'.png').convert('RGBA'); px=im.load()
    for y in range(im.height):
        for x in range(im.width):
            r,g,b,a=px[x,y]
            if a==0: continue
            l=(r+g+b)/765
            if l>0.45:   # 白色填充 → 着色（保留明暗）
                px[x,y]=(int(tint[0]*l),int(tint[1]*l),int(tint[2]*l),a)
    im.save(OUT+out+'.png')
recolor('Prece',(240,208,150),'Prece')
recolor('Lagrima',(105,165,225),'Lagrima')
recolor('Nota_1',(120,85,60),'Nota')
recolor('Ira',(214,60,44),'Ira')
recolor('Cruz_Bencao',(222,184,92),'Cruz')
def fit(out):   # 图太小的裁掉空白放大到 112 px
    im=Image.open(OUT+out+'.png'); bb=im.getbbox(); im=im.crop(bb)
    k=112/max(im.size); im=im.resize((max(1,int(im.width*k)),max(1,int(im.height*k))),Image.LANCZOS)
    c=Image.new('RGBA',(128,128),(0,0,0,0)); c.alpha_composite(im,((128-im.width)//2,(128-im.height)//2)); c.save(OUT+out+'.png')
recolor('Urro',(214,70,52),'Urro'); fit('Urro')

Image.open(SRC+'Vela_Coracao.png').convert('RGBA').save(OUT+'Vela_Coracao.png')
F='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
def glyph(txt,fill,out,size=104,dy=0):
    im=Image.new('RGBA',(128,128),(0,0,0,0)); d=ImageDraw.Draw(im)
    f=ImageFont.truetype(F,size)
    bb=d.textbbox((0,0),txt,font=f)
    x=(128-(bb[2]-bb[0]))/2-bb[0]; y=(128-(bb[3]-bb[1]))/2-bb[1]+dy
    d.text((x,y),txt,font=f,fill=fill,stroke_width=7,stroke_fill=(34,30,30,255))
    im.save(OUT+out+'.png')
glyph('?',(96,150,222,255),'Pergunta')
glyph('!',(226,72,52,255),'Exclama')
glyph('?!',(226,72,52,255),'Interrobang',size=84)
im=Image.new('RGBA',(128,128),(0,0,0,0)); d=ImageDraw.Draw(im)
for cx in (28,64,100): d.ellipse((cx-14,64-14,cx+14,64+14),fill=(96,88,84,255),outline=(34,30,30,255),width=6)
im.save(OUT+'Reticencias.png')
# 哭（2026-12-11 Arend：单个水滴太抽象 → 哭脸：闭眼、八字眉、撇嘴，两道眼泪流下来）
S=4; im=Image.new('RGBA',(128*S,128*S),(0,0,0,0)); d=ImageDraw.Draw(im)
def E(b,**k): d.ellipse([v*S for v in b],**k)
def L(pts,w,c): d.line([(x*S,y*S) for x,y in pts],fill=c,width=w*S,joint='curve')
INK=(34,30,30,255); SKIN=(244,206,150,255); TEAR=(105,165,225,255)
E((14,10,114,110),fill=SKIN,outline=INK,width=6*S)
d.arc([36*S,34*S,58*S,52*S],20,160,fill=INK,width=5*S); d.arc([70*S,34*S,92*S,52*S],20,160,fill=INK,width=5*S)   # 闭着的眼（往下弯）
L([(32,34),(52,28)],5,INK); L([(76,28),(96,34)],5,INK)                                                      # 八字眉
d.arc([46*S,78*S,82*S,104*S],200,340,fill=INK,width=5*S)                                                    # 撇嘴
for x in (44,84):                                                                                            # 两道泪
    d.polygon([((x-6)*S,52*S),((x+6)*S,52*S),((x+9)*S,92*S),(x*S,104*S),((x-9)*S,92*S)],fill=TEAR,outline=INK)
    L([(x-9,92),(x-6,52)],3,INK); L([(x+9,92),(x+6,52)],3,INK)
im.resize((128,128),Image.LANCZOS).save(OUT+'Choro.png')
print(sorted(os.listdir(OUT)))
# 沮丧/叹气（2026-12-14 Arend：SH79 神父泄气要有沮丧气泡）：头顶一朵灰乌云在下雨
S=4; im=Image.new('RGBA',(128*S,128*S),(0,0,0,0)); d=ImageDraw.Draw(im)
INK=(34,30,30,255); CLOUD=(150,152,160,255); RAIN=(105,165,225,255)
for b in ((14,34,58,74),(38,18,86,66),(70,30,114,74),(24,46,104,84)): d.ellipse([v*S for v in b],fill=INK)
for b in ((20,40,52,68),(44,24,80,60),(76,36,108,68),(30,52,98,78)): d.ellipse([v*S for v in b],fill=CLOUD)
for x,y in ((38,88),(64,92),(90,88)):
    d.ellipse([(x-8)*S,(y+6)*S,(x+8)*S,(y+22)*S],fill=RAIN,outline=INK,width=3*S)
    d.polygon([(x*S,(y-6)*S),((x-7)*S,(y+12)*S),((x+7)*S,(y+12)*S)],fill=RAIN)
    d.line([(x*S,(y-6)*S),((x-7.5)*S,(y+12)*S)],fill=INK,width=3*S); d.line([(x*S,(y-6)*S),((x+7.5)*S,(y+12)*S)],fill=INK,width=3*S)
im.resize((128,128),Image.LANCZOS).save(OUT+'Nuvem.png'); fit('Nuvem')
