"""琥珀球里的意志云（E06）：两层旋涡状的暗雾，反向慢慢转。圆的、边缘化开、没有平底，和瓶子里的旋涡云是一家。"""
import os,sys
import numpy as np
from PIL import Image,ImageFilter
P=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Mod/Textures/MemorialDirector/Props/Passarola/')
N=256
def noise(rs,n=N):
    z=np.zeros((n,n),np.float32); amp=1.
    for o in (4,8,16,32):
        q=Image.fromarray((rs.rand(o,o)*255).astype(np.uint8)).resize((n,n),Image.BICUBIC); z+=amp*(np.asarray(q,np.float32)/255-.5); amp*=.55
    return z
def swirl(seed,arms,twist,core,lit,dark,strength):
    rs=np.random.RandomState(seed); y,x=(np.mgrid[0:N,0:N].astype(np.float32)-N/2+.5)/(N/2)
    nz=noise(rs); r=np.hypot(x,y)*(1+.10*nz); a=np.arctan2(y,x)
    arm=.5+.5*np.cos(arms*a+twist*np.log(r+.12)+1.6*nz)          # 旋臂
    fine=.5+.5*np.cos(2*arms*a+twist*1.9*np.log(r+.1)+3*nz+1)    # 旋臂里的细丝
    edge=np.clip((.93-r)/.45,0,1); edge=edge*edge*(3-2*edge)
    c=np.clip(1-r/core,0,1); c=c*c*(3-2*c)
    al=np.clip((arm**1.3*.95+c*1.1+.25*fine*arm),0,1)*edge*strength
    hl=np.clip(arm*fine*1.25-.35-c*.8,0,1)*edge                    # 丝上的淡紫高光
    d,l=np.array(dark,np.float32),np.array(lit,np.float32); col=d+(l-d)*hl[...,None]
    im=np.zeros((N,N,4),np.uint8); im[...,:3]=np.clip(col,0,255); im[...,3]=(al*255).astype(np.uint8)
    return Image.fromarray(im)
A=swirl(11,3,3.4,.42,(168,146,206),(40,28,62),1.0)
B=swirl(29,2,-2.6,.30,(206,178,214),(66,44,88),.55)
A.save(P+'Esfera_Nuvem.png'); B.save(P+'Esfera_Nuvem_2.png')
if len(sys.argv)>1:   # 预览：两种转角、常亮和发光时，3 种缩放大小
    h=Image.open(P+'Passarola_Casco_Completa.png').convert('RGBA').crop((400,540,880,740)); W=Image.new('RGBA',(980,640),(110,96,76,255))
    for k,(ra,rb,g) in enumerate(((0,0,0),(80,-45,0),(150,-90,1))):
        f=h.resize((960,400),Image.LANCZOS)
        for cx in (112,368):
            for im,ro,s in ((A,ra,.86),(B,rb,.80)):
                w=int(s*256); f.alpha_composite(im.rotate(ro if cx==112 else -ro,Image.BICUBIC).resize((w,w),Image.LANCZOS),(cx*2-w//2,200-w//2))
        f=f.crop((0,60,480,340)); W.alpha_composite(f,((k%2)*490,(k//2)*290)); 
        if k==2: W.alpha_composite(f.resize((120,70),Image.LANCZOS),(520,320))
    W.save(sys.argv[1])
