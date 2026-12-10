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
print(sorted(os.listdir(OUT)))
