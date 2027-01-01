#!/usr/bin/env python3
"""大鸟的伪装（2026-12 重画，2027-01-01 Arend 审 E06 SH109/110：旧版盖不住、靠透明度渐显太草率）。
一根根砍下来的橡树枝堆在船上：先画一套树枝，再按“一抱一抱”的区域铺到盖严。
产物：枝A1…枝E4（SH109 一块块盖上去）、Passarola_Camuflagem_Verde（全盖好，=各块叠在一起）、_Seca（同样形状，叶子枯了）、
Props/Ramos_Verdes（手里抱的、地上堆的一抱绿枝）。同时改写 Props_Batch4.xml 里的图层。
运行：python3 Tools/art/gen_camuflagem.py"""
import os,math,random,re,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageChops
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Mod/')
PD=ROOT+'Textures/MemorialDirector/Props/Passarola/'
PX=128; CELLS=13.0; N=int(PX*CELLS)      # 画布：13×13 格，每格 128 像素
SS=3                                      # 画树枝时放大几倍
GREEN=[(78,90,40),(88,97,38),(70,84,44),(97,104,42),(62,78,42),(84,88,36)]
DRY=[(112,86,48),(126,98,54),(98,76,44),(136,108,62),(104,88,52),(118,80,42)]
def mul(c,k): return tuple(max(0,min(255,int(v*k))) for v in c)
def leaf(d,x,y,a,L,c):
    """橡树叶：中间宽、边上三四个圆裂片。"""
    pts=[]; W=L*0.33; n=18
    for side in (1,-1):
        r=range(n+1) if side==1 else range(n,-1,-1)
        for i in r:
            t=i/n; w=W*math.sin(math.pi*min(1,t**0.8*1.02))*(0.80+0.24*math.cos(t*math.pi*6.5))
            px,py=t*L,side*max(0,w); pts.append((x+px*math.cos(a)-py*math.sin(a),y+px*math.sin(a)+py*math.cos(a)))
    d.polygon(pts,fill=c+(255,))
    d.line(pts+[pts[0]],fill=mul(c,0.52)+(255,),width=max(1,int(SS*1.1)),joint='curve')
    hx,hy=x+L*.86*math.cos(a),y+L*.86*math.sin(a); d.line([(x,y),(hx,hy)],fill=mul(c,0.72)+(255,),width=max(1,SS))
def bough(rng,pal,size=2.5,dens=1.0):
    """一根砍下来的枝：弯弯的褐色主枝，两边小杈，叶子一簇簇。返回 (图, 中心在图心)。"""
    S=int(size*1.5*PX*SS); im=Image.new('RGBA',(S,S)); d=ImageDraw.Draw(im); c0=S/2
    L=size*0.80*PX*SS; bend=rng.uniform(-.5,.5); wood=rng.choice([(92,66,40),(84,60,38),(100,74,46)])
    def at(t): 
        a=bend*(t-.5); return (c0+(t-.5)*L, c0+math.sin(t*math.pi)*bend*L*0.22)
    main=[at(t/14) for t in range(15)]; twigs=[]
    for i in range(7):
        t=.24+.11*i; x,y=at(t); s=1 if i%2 else -1; a=s*rng.uniform(.55,1.0); l=L*rng.uniform(.17,.27)*(1.15-.5*t)
        twigs.append(((x,y),(x+l*math.cos(a),y+l*math.sin(a)),a))
    w=int(.075*PX*SS)
    for o,k in ((SS*2,.42),(0,1)):
        d.line(main,fill=mul(wood,k)+(255,),width=w+o,joint='curve')
        for p,q,_ in twigs: d.line([p,q],fill=mul(wood,k)+(255,),width=int(w*.6)+o)
    spots=[]
    for p,q,a in twigs:
        for k in (.35,.7,1.0): spots.append((p[0]+(q[0]-p[0])*k,p[1]+(q[1]-p[1])*k,a))
    for t in (.3,.42,.54,.66,.78,.9,1.0): x,y=at(t); spots.append((x,y,0))
    leaves=[]
    for x,y,a in spots:
        for _ in range(int(round(3*dens))): leaves.append((x+rng.gauss(0,.05*PX*SS),y+rng.gauss(0,.05*PX*SS),a+rng.uniform(-1.25,1.25)))
    rng.shuffle(leaves); m=len(leaves); tone=rng.uniform(.88,1.1)
    for i,(x,y,a) in enumerate(leaves):   # 底下的暗，上面的亮
        leaf(d,x,y,a,rng.uniform(.27,.38)*PX*SS,mul(rng.choice(pal),tone*(.78+.46*i/m)))
    im=im.resize((S//SS,S//SS),Image.LANCZOS)
    al=im.split()[3]; out=al.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(.6))   # 外面一圈深描边，和原版植物一样
    base=Image.new('RGBA',im.size,(30,34,18,0)); base.putalpha(out); base.alpha_composite(im); return base
def library(pal,seed,dens=1.0): r=random.Random(seed); return [bough(r,pal,r.uniform(1.6,2.2),dens) for _ in range(16)]
# ---- 鸟的轮廓（道具自己的坐标：中心 0,0，头朝上），用来铺枝和算盖住多少 ----
def place(canvas,path,w,h,ox=0,oz=0,ang=0,pv=(0,0)):
    im=Image.open(PD+path+'.png').convert('RGBA').resize((int(w*PX),int(h*PX)),Image.LANCZOS)
    full=Image.new('RGBA',(N,N)); full.paste(im,(int(N/2+ox*PX-im.width/2),int(N/2-oz*PX-im.height/2)))
    if ang: full=full.rotate(-ang,Image.BICUBIC,center=(N/2+(ox+pv[0])*PX,N/2-(oz+pv[1])*PX))
    canvas.alpha_composite(full)
def bird():
    c=Image.new('RGBA',(N,N)); place(c,'Passarola_Asa_L',2,4,-2.25,0,-12,(.85,0)); place(c,'Passarola_Asa_R',2,4,2.25,0)
    place(c,'Passarola_Casco_Completa',10,10); place(c,'Passarola_Cabeca',2,2,0,3.75); return c
def region(poly):
    m=Image.new('L',(N,N)); ImageDraw.Draw(m).polygon([(N/2+x*PX,N/2-z*PX) for x,z in poly],fill=255); return np.array(m)>0
# 一抱盖一块（A 右翼、B 左翼、C 船头和鸟头、D 船尾、E 中间补满）
LOADS={'A':[(.2,2.0),(4.6,2.4),(4.6,-2.6),(.2,-2.2)],'B':[(-.2,2.0),(-4.6,2.4),(-4.6,-2.6),(-.2,-2.2)],
       'C':[(-2.6,5.6),(2.6,5.6),(2.6,1.6),(-2.6,1.6)],'D':[(-2.8,-1.6),(2.8,-1.6),(2.2,-5.9),(-2.2,-5.9)],'E':[(-3.4,4.6),(3.4,4.6),(3.4,-4.8),(-3.4,-4.8)]}
# 补在凹处的枝（翅膀和船身之间、脖子两边、鸟头上），盖完看不出鸟形
EXTRA={'C':[(.35,4.05),(-1.0,3.6),(1.2,3.4)],'D':[(-1.5,-4.4),(1.6,-4.6)],'E':[(1.0,.1),(-1.0,.1),(.15,3.3),(-2.3,2.7),(2.4,2.8),(-2.2,-2.9),(2.3,-3.0),(-3.4,-1.7),(3.6,1.6),(3.5,-1.2),(-3.5,1.7)]}
GOAL={'A':.84,'B':.84,'C':.86,'D':.88,'E':.985}; PARTS=4
def build(libs,seed):
    """返回 {块名:图}（各套配色同一种铺法）和盖住的比例。"""
    rng=random.Random(seed); sil=np.array(bird())[:,:,3]>90; pieces=[{} for _ in libs]; cov=np.zeros((N,N),bool); log=[]
    for key,poly in LOADS.items():
        need=sil&region(poly); puts=[]; extra=list(EXTRA.get(key,[])); tries=0; prev=cov.copy()
        while ((cov&need).sum()<GOAL[key]*need.sum() or len(puts)<8 or extra) and tries<90:
            tries+=1; ys,xs=np.nonzero(need&~cov if (need&~cov).any() else need); i=rng.randrange(len(xs)); k=rng.randrange(16); a=rng.uniform(0,360); s=rng.uniform(.85,1.12)
            x,y=int(xs[i]),int(ys[i])
            if extra and len(puts)%2: ex_,ez_=extra.pop(0); x,y=int(N/2+ex_*PX),int(N/2-ez_*PX)
            im=libs[0][k]; im=im.resize((int(im.width*s),)*2,Image.LANCZOS).rotate(a,Image.BICUBIC)
            x0,y0=x-im.width//2,y-im.height//2; A=np.array(im)[:,:,3]>128
            sx,sy=max(0,-x0),max(0,-y0); ex,ey=min(im.width,N-x0),min(im.height,N-y0); cov[y0+sy:y0+ey,x0+sx:x0+ex]|=A[sy:ey,sx:ex]; puts.append((k,a,s,x0,y0))
        log.append((key,len(puts),round((cov&sil).sum()/sil.sum(),3)))
        for p in range(PARTS):
            part=puts[p*len(puts)//PARTS:(p+1)*len(puts)//PARTS]
            for lib,out in zip(libs,pieces):
                c=Image.new('RGBA',(N,N))
                for k,a,s,x0,y0 in part:
                    im=lib[k]; im=im.resize((int(im.width*s),)*2,Image.LANCZOS).rotate(a,Image.BICUBIC)
                    sh=Image.new('RGBA',im.size,(14,16,8,0)); sh.putalpha(im.split()[3].filter(ImageFilter.GaussianBlur(5)).point(lambda v:int(v*.62)))
                    c.alpha_composite(sh,(max(0,x0-5),max(0,y0+9))); c.alpha_composite(im,(max(0,x0),max(0,y0)))
                out[key+str(p+1)]=c
    return pieces,log
def main():
    (G,D),log=build([library(GREEN,7),library(DRY,7,.62)],20); print(log)
    layers=[]
    full=Image.new('RGBA',(N,N)); dry=Image.new('RGBA',(N,N))
    for i,(k,im) in enumerate(G.items()):
        full.alpha_composite(im); dry.alpha_composite(D[k]); b=im.getbbox(); b=(b[0]//4*4,b[1]//4*4,-(-b[2]//4)*4,-(-b[3]//4)*4); cr=im.crop(b); cr.save(PD+f'Passarola_Ramos_{k}.png',optimize=True)
        layers.append(f'          <li><name>枝{k}</name><texPath>MemorialDirector/Props/Passarola/Passarola_Ramos_{k}</texPath><altitude>MoteOverhead</altitude><order>{i+1}</order><drawSize>({cr.width/PX:.5g},{cr.height/PX:.5g})</drawSize><offset>({((b[0]+b[2])/2-N/2)/PX:.5g},0,{(N/2-(b[1]+b[3])/2)/PX:.5g})</offset><startHidden>true</startHidden><rotateWithThing>true</rotateWithThing></li>')
    full.save(PD+'Passarola_Camuflagem_Verde.png',optimize=True); dry.save(PD+'Passarola_Camuflagem_Seca.png',optimize=True)
    old=Image.open(PD+'Passarola_Camuflagem_Ninho.png').convert('RGBA')
    if old.width==1280: pad=Image.new('RGBA',(N,N)); pad.paste(old,((N-1280)//2,)*2); pad.save(PD+'Passarola_Camuflagem_Ninho.png',optimize=True)   # 鸟窝只加大画布，画面大小不变
    r=random.Random(3); lib=library(GREEN,11); h=Image.new('RGBA',(640,640))   # 一抱绿枝
    for i in range(7):
        im=lib[i].resize((430,430),Image.LANCZOS).rotate(90+r.uniform(-32,32),Image.BICUBIC); h.alpha_composite(im,(105+int(r.uniform(-52,52)),105+int(r.uniform(-34,34))))
    b=h.getbbox(); m=max(b[2]-b[0],b[3]-b[1])+8; o=Image.new('RGBA',(m,m)); o.paste(h.crop(b),((m-b[2]+b[0])//2,(m-b[3]+b[1])//2)); o.resize((192,192),Image.LANCZOS).save(ROOT+'Textures/MemorialDirector/Props/Ramos_Verdes.png',optimize=True)
    f=ROOT+'Defs/Props_Batch4.xml'; t=open(f,encoding='utf-8').read()
    t=re.sub(r' *<li><name>枝[A-E]\d</name>.*?</li>\n','',t)
    t=re.sub(r'( *<li><name>伪装</name><texPath>MemorialDirector/Props/Passarola/Passarola_Camuflagem_\{伪装\}.*?<drawSize>)\([\d.,]+\)(.*?</li>\n)',lambda m:m.group(1)+f'({CELLS:g},{CELLS:g})'+m.group(2)+'          <!-- 一抱一抱盖上去的绿枝（E06 SH109）：枝A 右翼、枝B 左翼、枝C 船头和鸟头、枝D 船尾、枝E 补满；全部打开 = 伪装=绿枝。由 Tools/art/gen_camuflagem.py 写 -->\n'*('一抱一抱盖上去' not in t)+'',t)
    i=t.index('一抱一抱盖上去'); j=t.index('\n',i)+1; t=t[:j]+'\n'.join(layers)+'\n'+t[j:]
    open(f,'w',encoding='utf-8').write(t)
if __name__=='__main__': main()
