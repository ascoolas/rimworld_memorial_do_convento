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
# 大钟（SH62 从外国船上卸下来的）
im=Image.new('RGBA',(256*K,288*K)); d=ImageDraw.Draw(im); import math
def bell(s,col):
    L=[(-0.16,0.16),(-0.30,0.24),(-0.36,0.45),(-0.42,0.68),(-0.56,0.86)]; cx,w,h,y0=128,175,250,18
    pts=[(cx+x*w*s,y0+14+y*h) for x,y in L]+[(cx-x*w*s,y0+14+y*h) for x,y in reversed(L)]
    d.polygon([(a*K,b*K) for a,b in pts],fill=col)
d.rounded_rectangle([104*K,10*K,152*K,64*K],14*K,outline=(28,20,12,255),width=15*K); d.rounded_rectangle([109*K,15*K,147*K,59*K],10*K,outline=(122,96,52,255),width=6*K)
d.ellipse([86*K,48*K,170*K,104*K],fill=(28,20,12,255)); bell(1.13,(28,20,12,255)); d.ellipse([92*K,54*K,164*K,100*K],fill=(150,116,60,255)); d.ellipse([26*K,222*K,230*K,266*K],fill=(28,20,12,255)); bell(1.0,(150,116,60,255)); d.ellipse([34*K,226*K,222*K,258*K],fill=(104,78,40,255)); d.ellipse([112*K,238*K,144*K,268*K],fill=(60,46,28,255),outline=(28,20,12,255),width=3*K)
for y,t in ((92,6),(190,7)):
    hw=(0.30 if y<120 else 0.47)*175; d.line([(128-hw)*K,y*K,(128+hw)*K,y*K],fill=(112,84,42,255),width=t*K)
d.line([(92*K,86*K),(84*K,150*K),(74*K,200*K)],fill=(198,164,96,255),width=9*K)
save(im,256,288,'Sino_Grande.png')
