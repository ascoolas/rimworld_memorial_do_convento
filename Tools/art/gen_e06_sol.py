# E06 SH92：半个太阳搁在海面上（正面画，像一枚橙子搁在手心）＋一道波光。Sol_Metade 1024×1024（日盘+光晕，加法光不用：普通透明）。
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import math,random
random.seed(92); N=1024; T='/home/claude/rimworld/Mod/Textures/MemorialDirector/Sky/'
im=Image.new('RGBA',(N,N)); hor=560; R=200; cx=N//2
# 光晕（四分之一尺寸糊）
g=Image.new('L',(256,256)); d=ImageDraw.Draw(g); d.ellipse([128-78,140-78,128+78,140+78],fill=150); g=g.filter(ImageFilter.GaussianBlur(24)).resize((N,N))
im=Image.new('RGBA',(N,N),(255,178,96,255)); im.putalpha(g)
disc=Image.new('RGBA',(N*2,N*2)); d=ImageDraw.Draw(disc)
for k,(r,c) in enumerate([(R+9,(70,30,20,255)),(R,(238,112,44,255)),(R-18,(247,142,56,255)),(R-52,(252,172,78,255))]):
    oy=-k*5; d.ellipse([2*(cx-r),2*(hor-r+oy),2*(cx+r),2*(hor+r+oy)],fill=c)
disc=disc.resize((N,N),Image.LANCZOS); a=disc.getchannel('A'); ImageDraw.Draw(a).rectangle([0,hor,N,N],fill=0); disc.putalpha(a); im.alpha_composite(disc)
ref=Image.new('RGBA',(N*2,N*2)); d=ImageDraw.Draw(ref)   # 波光：往下越碎越窄
for i in range(26):
    y=hor+8+i*16; w=(R*1.05)*(1-i/30)*random.uniform(.55,1.0); x=cx+random.uniform(-26,26); h=5.5*(1-i/40); al=int(235*(1-i/28))
    d.ellipse([2*(x-w),2*(y-h),2*(x+w),2*(y+h)],fill=(252,176+random.randint(-20,20),92,al))
im.alpha_composite(ref.resize((N,N),Image.LANCZOS)); im.save(T+'Sol_Metade.png')

# 烧荒的烟柱：美术的 Fumo.png 右边和上边被切齐了，把边缘化开，另存 Fumo_Coluna.png
f=Image.open(T+'Fumo.png').convert('RGBA'); w,h=f.size
def ramp(v,a): return max(0.0,min(1.0,v/a))
xs=Image.new('L',(w,1)); xs.putdata([int(255*min(ramp(x,60),ramp(w-1-x,150))) for x in range(w)])
ys=Image.new('L',(1,h)); ys.putdata([int(255*ramp(y,260)) for y in range(h)])
f.putalpha(ImageChops.multiply(f.getchannel('A'),ImageChops.multiply(xs.resize((w,h)),ys.resize((w,h))))); f.save(T+'Fumo_Coluna.png')
