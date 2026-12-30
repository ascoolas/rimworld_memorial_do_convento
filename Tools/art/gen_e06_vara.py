"""抬杠（E06 SH05/06）：一根长木杠，肩上那两处磨得发亮，吊绳的两处缠着绳圈。竖着画，1 格宽的贴图按 0.16 格宽、约 4.8 格长拉。"""
import os,numpy as np
from PIL import Image,ImageDraw
P=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Mod/Textures/MemorialDirector/Props/Vara_Carga.png')
W,H=32,1024; rs=np.random.RandomState(5)
im=Image.new('RGBA',(W,H),(0,0,0,0)); d=ImageDraw.Draw(im)
d.rounded_rectangle((3,2,28,H-3),10,fill=(24,18,14,255)); 
for x in range(8,25):
    k=1-abs(x-13)/17; d.line((x,9,x,H-10),fill=tuple(int(v*(.55+.55*k)) for v in (150,104,62))+(255,))
for _ in range(60):
    x,y,l=rs.randint(9,23),rs.randint(12,H-90),rs.randint(25,80); d.line((x,y,x,y+l),fill=(92,62,36,255))
for c in (.5-.68/4.74,.5+.68/4.74):
    y=int(c*H)
    for k in range(-3,4): d.rectangle((3,y+k*6-2,28,y+k*6+3),fill=(196,168,118,255),outline=(70,52,32,255))
im.save(P)
