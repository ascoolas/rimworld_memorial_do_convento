# 灵车上的黑天鹅绒棺罩 + 王子的深红天鹅绒小棺材（黑底才衬得出深红棺材）（E04 SH23）。俯视，盖在矮车 MD_Carroca_Baixa 的车板上（车板 2.1×1.56 格），
# 四边垂下、金流苏镶边，小棺材顺着车身横放在正中。输出 Textures/MemorialDirector/Props/Esquife.png（2.5×2 格，128 px/格）。
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
PX=128; W,H=2.5,2.0
OUT='/home/claude/rimworld/Mod/Textures/MemorialDirector/Props/Esquife.png'
COFFIN='/home/claude/rimworld/Mod/Textures/MemorialDirector/Props/Caixao_Pequeno.png'
w,h=int(W*PX),int(H*PX)
rng=np.random.default_rng(1708)
cx,cy=w/2,h/2
pw,ph=2.3*PX,1.76*PX                     # 罩布外沿（比车板大一圈，垂在车边）
L,R,T,B=cx-pw/2,cx+pw/2,cy-ph/2,cy+ph/2

def hem(n_sc=9):
    """罩布轮廓：四边是一串往外垂的小弧（布垂下来的褶）。"""
    pts=[]
    def side(a,b,out,n):
        for i in range(n*6+1):
            t=i/(n*6); x=a[0]+(b[0]-a[0])*t; y=a[1]+(b[1]-a[1])*t
            s=abs(np.sin(np.pi*t*n))*5.0      # 每个褶往外鼓 5 px
            pts.append((x+out[0]*s,y+out[1]*s))
    side((L,T),(R,T),(0,-1),n_sc); side((R,T),(R,B),(1,0),7); side((R,B),(L,B),(0,1),n_sc); side((L,B),(L,T),(-1,0),7)
    return pts
poly=hem()
mask=Image.new('L',(w,h),0); ImageDraw.Draw(mask).polygon(poly,fill=255)
m=np.array(mask.filter(ImageFilter.GaussianBlur(0.7)))/255.0

yy,xx=np.mgrid[0:h,0:w].astype(float)
# 天鹅绒：车板顶面平、亮；越往边越暗（垂下去的部分），再加竖向细褶
du=np.abs(xx-cx)/(pw/2); dv=np.abs(yy-cy)/(ph/2)
edge=np.clip((np.maximum(du,dv)-0.72)/0.28,0,1)
base=np.array([38,30,38]); dark=np.array([14,11,15]); hi=np.array([82,70,84])
fold=0.5+0.5*np.sin(xx/9.0+np.sin(yy/23.0)*1.4)*np.sin(yy/13.0+xx/41.0)
col=base[None,None,:]*(1-edge[...,None])+dark[None,None,:]*edge[...,None]
col=col+(hi-base)[None,None,:]*(0.22*fold*(1-edge))[...,None]
col=col*(0.94+0.06*rng.random((h,w)))[...,None]
# 金镶边（离外沿 9–15 px 一圈）+ 流苏
inner=Image.new('L',(w,h),0)
ImageDraw.Draw(inner).rounded_rectangle((L+11,T+11,R-11,B-11),radius=8,fill=255)
inn=np.array(inner)/255.0
inner2=Image.new('L',(w,h),0)
ImageDraw.Draw(inner2).rounded_rectangle((L+17,T+17,R-17,B-17),radius=6,fill=255)
inn2=np.array(inner2)/255.0
band=np.clip(inn-inn2,0,1)
gold=np.array([201,160,64])
col=col*(1-band[...,None])+gold[None,None,:]*band[...,None]*(0.85+0.15*fold[...,None])
img=np.zeros((h,w,4)); img[...,:3]=col; img[...,3]=m*255
out=Image.fromarray(img.clip(0,255).astype(np.uint8),'RGBA')
d=ImageDraw.Draw(out)
# 外沿深色描边（和矮车、棺材一样的粗黑线）
d.line(poly+[poly[0]],fill=(19,17,19,255),width=3)
# 流苏：沿外沿一圈金点
for i in range(0,len(poly),3):
    x,y=poly[i]; d.ellipse((x-2.2,y-2.2,x+2.2,y+2.2),fill=(214,176,78,255))
# 小棺材顺车身横放（贴图本来竖着，转 90°），底下一圈软影子
cof=Image.open(COFFIN).convert('RGBA').rotate(90,expand=True,resample=Image.BICUBIC)
cof=cof.resize((int(cof.width*1.15),int(cof.height*1.15)),Image.LANCZOS)
sh=Image.new('RGBA',out.size,(0,0,0,0))
a=cof.split()[3].point(lambda v:int(v*0.55))
blk=Image.new('RGBA',cof.size,(10,0,4,255)); blk.putalpha(a)
sh.alpha_composite(blk,(int(cx-cof.width/2+5),int(cy-cof.height/2+7)))
sh=sh.filter(ImageFilter.GaussianBlur(4))
out.alpha_composite(sh)
out.alpha_composite(cof,(int(cx-cof.width/2),int(cy-cof.height/2)))
out.save(OUT)
# 预览：叠在矮车上（车头朝东），罩布中心在车中心往后 0.31 格
cart=Image.open('/home/claude/rimworld/Mod/Textures/MemorialDirector/Props/Carroca_east.png').convert('RGBA')
pv=Image.new('RGBA',(384,384),(120,118,110,255)); pv.alpha_composite(cart)
pv.alpha_composite(out,(int(192-0.31*PX-w/2),int(192-h/2)))
pv.resize((768,768),Image.LANCZOS).save('/tmp/esquife_preview.png')
print('ok',out.size)
