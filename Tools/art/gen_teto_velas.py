# 帆布教堂顶（E04 SH75/78b/79）：一整张、不透明、九张船帆拼成，边缘在桅杆之间往里垂成弧，帆面中间鼓、近桅杆处起褶。
# 取代 2×2 半透明 Igreja_Teto_Tafeta（透出地毯红绿、方方正正）。输出 Textures/MemorialDirector/Overlays/Igreja_Teto_Velas.png
import numpy as np, math
from PIL import Image, ImageDraw, ImageFilter
PX=40; W,H=26,24                    # 画布 26×24 格（四周各留 1 格给影子）
OUT='/home/claude/rimworld/Mod/Textures/MemorialDirector/Overlays/Igreja_Teto_Velas.png'
rng=np.random.default_rng(1717)
def P(x,z): return (x*PX,(H-z)*PX)   # 格坐标（左下原点）→ 像素
xs=[1,9,17,25]; zs=[1,1+22/3,1+44/3,23]   # 桅杆网格（覆盖教堂 24×22）
ochre=np.array([196,150,78]); madder=np.array([158,72,52]); cream=np.array([214,190,140])
# 塔夫绸红黄竖条（一幅布一条，约 1.3 格宽），对比压低，免得花
red=madder*0.75+ochre*0.25; yel=ochre*0.85+cream*0.15
canvas=np.zeros((H*PX,W*PX,4),float)
yy,xx=np.mgrid[0:H*PX,0:W*PX]; gx=xx/PX; gz=H-yy/PX
def sag_edge(a,b,depth,n=40):
    pts=[]
    for i in range(n+1):
        t=i/n; x=a[0]+(b[0]-a[0])*t; z=a[1]+(b[1]-a[1])*t
        s=depth*4*t*(1-t)                 # 抛物线下垂
        # 往面板中心方向垂
        pts.append((x,z,s))
    return pts
masks=[]
for i in range(3):
    for j in range(3):
        x0,x1=xs[i],xs[i+1]; z0,z1=zs[j],zs[j+1]
        cx,cz=(x0+x1)/2,(z0+z1)/2
        ov=0.12
        L,R,B,T=x0-(ov if i>0 else 0),x1+(ov if i<2 else 0),z0-(ov if j>0 else 0),z1+(ov if j<2 else 0)
        dl=0.75 if i==0 else 0.12; dr=0.75 if i==2 else 0.12; db=0.75 if j==0 else 0.12; dt=0.75 if j==2 else 0.12
        poly=[]
        for (x,z,s) in sag_edge((L,B),(R,B),db): poly.append((x,z+s))
        for (x,z,s) in sag_edge((R,B),(R,T),dr): poly.append((x-s,z))
        for (x,z,s) in sag_edge((R,T),(L,T),dt): poly.append((x,z-s))
        for (x,z,s) in sag_edge((L,T),(L,B),dl): poly.append((x+s,z))
        m=Image.new('L',(W*PX,H*PX),0); ImageDraw.Draw(m).polygon([P(x,z) for x,z in poly],fill=255)
        m=np.array(m.filter(ImageFilter.GaussianBlur(0.8)))/255.0
        # 鼓起：中心亮、近桅杆角暗；褶：从四角往中心的放射纹
        u=(gx-cx)/((x1-x0)/2); v=(gz-cz)/((z1-z0)/2)
        r=np.clip(np.sqrt(u*u+v*v)/1.41,0,1)
        belly=1.12-0.38*r**1.4
        folds=np.ones_like(gx)
        for (qx,qz) in ((x0,z0),(x1,z0),(x0,z1),(x1,z1)):     # 每个桅杆角往帆面拉出几道张力褶，离角越远越淡
            dx,dz=gx-qx,gz-qz; dist=np.sqrt(dx*dx+dz*dz)+1e-6; ang=np.arctan2(dz,dx)
            fall=np.clip(1-dist/3.2,0,1)**1.5
            folds*=1-0.16*fall*(np.cos(ang*9)**12)
        weave=1+rng.normal(0,0.018,size=gx.shape)
        stripe=1-0.035*(np.sin((gx+gz*0.15)*PX/6.0)>0.6)           # 帆布拼缝（细）
        band=((np.floor((gx-x0)/1.33)+i+j)%2)[...,None]
        edge=np.abs(((gx-x0)/1.33)%1-0.5)*2              # 布幅接缝处略暗
        c=red*band+yel*(1-band)
        shade=(belly*folds*weave*(1-0.05*(edge>0.92)))[...,None]
        rgb=np.clip(c*shade,0,255)
        a=m[...,None]
        canvas[...,:3]=canvas[...,:3]*(1-a)+rgb*a
        canvas[...,3]=np.maximum(canvas[...,3],m*255)
        masks.append(m)
img=Image.fromarray(canvas.astype(np.uint8),'RGBA')
d=ImageDraw.Draw(img)
# 缝线和绳子：沿内缝画深色细线；桅杆顶：圆木帽 + 绑绳
for i in range(1,3):
    d.line([P(xs[i],zs[0]+0.4),P(xs[i],zs[3]-0.4)],fill=(70,50,35,150),width=2)
for j in range(1,3):
    d.line([P(xs[0]+0.4,zs[j]),P(xs[3]-0.4,zs[j])],fill=(70,50,35,150),width=2)
for x in xs:
    for z in zs:
        px,py=P(x,z); r=PX*0.22
        for k in range(4):   # 四根绑绳往帆面拉
            a=math.radians(45+90*k); d.line([(px,py),(px+math.cos(a)*PX*0.9,py+math.sin(a)*PX*0.9)],fill=(80,60,40,170),width=2)
        d.ellipse([px-r,py-r,px+r,py+r],fill=(92,64,40,255),outline=(40,28,18,255),width=2)
        d.ellipse([px-r*0.45,py-r*0.6,px+r*0.1,py-r*0.1],fill=(140,104,70,255))
# 影子：整片帆往右下投一层柔影（画布外圈）
alpha=np.array(img)[...,3].astype(float)
sh=Image.fromarray((alpha*0.38).astype(np.uint8)).filter(ImageFilter.GaussianBlur(PX*0.35))
shadow=Image.new('RGBA',img.size,(0,0,0,0)); shadow.putalpha(sh)
shadow=shadow.transform(img.size,Image.AFFINE,(1,0,-PX*0.45,0,1,-PX*0.55))
final=Image.alpha_composite(shadow,img)
final.save(OUT); final.resize((W*12,H*12)).save('/tmp/teto_preview.png')
print('ok',final.size)
