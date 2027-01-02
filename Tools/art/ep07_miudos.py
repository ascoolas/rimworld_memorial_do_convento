# E07 小道具贴图：掷铁圈（malha）的铁环和木桩、窗口落在地上的光。
from PIL import Image, ImageDraw, ImageFilter
import os
P=os.path.join(os.path.dirname(__file__),'../../Mod/Textures/MemorialDirector/Props/')
K=4
def save(im,w,h,n): im.resize((w,h),Image.LANCZOS).save(P+n); return im
im=Image.new('RGBA',(128*K,128*K)); d=ImageDraw.Draw(im)
d.ellipse([18*K,18*K,110*K,110*K],outline=(20,18,16,255),width=27*K); d.ellipse([22*K,22*K,106*K,106*K],outline=(92,88,84,255),width=19*K); d.arc([25*K,25*K,103*K,103*K],200,300,fill=(150,146,140,255),width=6*K)
save(im,128,128,'Malha.png')
im=Image.new('RGBA',(128*K,128*K)); d=ImageDraw.Draw(im)
d.rectangle([52*K,14*K,76*K,112*K],fill=(112,80,48,255),outline=(24,16,10,255),width=4*K); d.rectangle([56*K,20*K,61*K,106*K],fill=(142,106,66,255)); d.ellipse([52*K,8*K,76*K,22*K],fill=(176,138,92,255),outline=(24,16,10,255),width=4*K)
save(im,128,128,'Estaca_Malha.png')
im=Image.new('RGBA',(192*K,256*K)); d=ImageDraw.Draw(im)
for i in range(2):
    for j in range(2):
        x0,y0=40+i*48,24+j*100; s=26
        d.polygon([((x0+s*(1-y/232))*K if 0 else (x0+(232-y)*0.12)*K,y*K) for y in (y0,)]+[((x0+44+(232-y0)*0.12)*K,y0*K),((x0+44+(232-y0-92)*0.12)*K,(y0+92)*K),((x0+(232-y0-92)*0.12)*K,(y0+92)*K)],fill=(255,232,170,120))
save(im.filter(ImageFilter.GaussianBlur(3*K)),192,256,'Luz_Janela.png')
