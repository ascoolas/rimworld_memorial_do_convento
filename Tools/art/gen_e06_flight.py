"""E06 飞行用的小贴图：帆绳、手、袖子、琥珀光、云（美术出正式云后同名覆盖；已有的云不重画，加 --all 才重画）。"""
import sys,os,random,math
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
T=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Mod/Textures/MemorialDirector/')
P=T+'Props/Passarola/'
def save(im,p): os.makedirs(os.path.dirname(p),exist_ok=True); im.save(p)
# 绳子一小段（竖着接得上）：三股绞
S=4; w,h=32*S,128*S; im=Image.new('RGBA',(w,h)); d=ImageDraw.Draw(im)
d.rectangle([5*S,0,27*S,h],fill=(38,28,20,255)); d.rectangle([7*S,0,25*S,h],fill=(186,150,98,255))
for k in range(-2,10):
    y=k*16*S; d.line([(7*S,y+14*S),(25*S,y)],fill=(112,82,48,255),width=3*S); d.line([(8*S,y+19*S),(24*S,y+7*S)],fill=(214,184,132,255),width=2*S)
save(im.resize((32,128),Image.LANCZOS),P+'Corda.png')
# 手：白底（游戏里乘肤色）握拳，手指压在绳上；朝东
im=Image.new('RGBA',(128*S,128*S)); d=ImageDraw.Draw(im)
def blob(b,f,r): d.rounded_rectangle([x*S for x in b],radius=r*S,fill=f)
blob((14,30,112,100),(40,30,28,255),30); blob((20,36,106,94),(236,236,236,255),25)
for i in range(4):
    y=36+i*14; blob((62,y,114,y+17),(40,30,28,255),8); blob((66,y+3,110,y+14),(255,255,255,255),6)
blob((40,24,84,46),(40,30,28,255),10); blob((44,28,80,42),(255,255,255,255),7)
save(im.resize((128,128),Image.LANCZOS),P+'Mao.png')
im=Image.new('RGBA',(64,64)); d=ImageDraw.Draw(im); d.rectangle([6,0,57,63],fill=(38,30,30,255)); d.rectangle([12,0,51,63],fill=(232,232,232,255)); d.rectangle([12,0,20,63],fill=(196,196,196,255))
save(im,P+'Manga.png')
# 琥珀的光
n=128; y,x=np.mgrid[0:n,0:n]; r=np.hypot(x-63.5,y-63.5)/63.5; a=np.clip(1-r,0,1)**2
g=np.zeros((n,n,4),np.uint8); g[...,0]=255; g[...,1]=(150+80*np.clip(1-r*2.2,0,1)).astype(np.uint8); g[...,2]=(40+130*np.clip(1-r*2.6,0,1)).astype(np.uint8); g[...,3]=(a*255).astype(np.uint8)
save(Image.fromarray(g),P+'Luz_Ambar.png')
# 云
def cloud(seed,N=512):
    rs=np.random.RandomState(seed); yy,xx=np.mgrid[0:N,0:N].astype(np.float32)
    f=np.zeros((N,N),np.float32)
    for _ in range(26):
        cx=N*(.5+rs.normal(0,.13)); cy=N*(.5+rs.normal(0,.085)); rr=N*rs.uniform(.07,.17); f+=np.exp(-((xx-cx)**2+(yy-cy)**2)/(rr*rr))
    nz=np.zeros((N,N),np.float32); amp=1
    for o in (6,12,24,48,96):
        q=Image.fromarray((rs.rand(o,o)*255).astype(np.uint8)).resize((N,N),Image.BICUBIC); nz+=amp*(np.asarray(q,np.float32)/255-.5); amp*=.55
    v=f*(1+.5*nz)+.75*nz; al=np.clip((v-.45)/1.0,0,1); al=al*al*(3-2*al)
    e=np.clip(1-np.maximum(np.abs(xx/N*2-1),np.abs(yy/N*2-1)),0,1); al*=np.clip(e*8,0,1)
    gy=np.asarray(Image.fromarray(np.clip(v*60,0,255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(10)),np.float32)
    lit=np.clip((gy-np.roll(np.roll(gy,14,0),-10,1))/40,-1,1)   # 光从左上来，右下暗
    c=np.zeros((N,N,4),np.float32); base=np.array([240,243,248],np.float32)
    c[...,:3]=np.clip(base+lit[...,None]*np.array([22,20,14]),0,255); c[...,3]=al*245
    sh=np.zeros((N,N,4),np.uint8); sh[...,3]=np.asarray(Image.fromarray((al*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(12)))
    return Image.fromarray(c.astype(np.uint8)),Image.fromarray(sh)
for i in range(1,7):
    p=T+f'Sky/Nuvem_{i}.png'
    if os.path.exists(p) and '--all' not in sys.argv: continue
    a,b=cloud(600+i); save(a,p); save(b,T+f'Sky/Nuvem_{i}_Sombra.png')
