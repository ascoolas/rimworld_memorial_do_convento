import re,sys
F={'M3':'/mnt/project-files/art/sets/M3/布景_M3_里斯本_v3.xml','M1':'/mnt/project-files/art/sets/M1/布景_M1_王宫与里贝拉_v3.xml','M4':'/mnt/project-files/art/sets/M4/布景_M4_阿威罗庄园_v3.xml'}
def load(m):
    s=open(F[m],encoding='utf-8').read()
    walls=set(); doors=set(); things={}
    for a in re.findall(r'<墙 ([^>]*)/>',s):
        r=re.search(r'区域="([\d,]+)"',a).group(1); x1,z1,x2,z2=map(int,r.split(','))
        ds=re.search(r'门="([^"]*)"',a); ds=set(tuple(map(int,d.split(','))) for d in ds.group(1).split(';')) if ds else set()
        cells=set()
        if x1==x2 or z1==z2:
            for x in range(min(x1,x2),max(x1,x2)+1):
                for z in range(min(z1,z2),max(z1,z2)+1): cells.add((x,z))
        else:
            for x in range(x1,x2+1): cells.add((x,z1)); cells.add((x,z2))
            for z in range(z1,z2+1): cells.add((x1,z)); cells.add((x2,z))
        for c in cells:
            if c in ds: doors.add(c)
            else: walls.add(c)
    for a in re.findall(r'<放置 ([^>]*)/>',s):
        m2=re.search(r'物品="([^"]*)".*?到="(\d+),(\d+)"',a)
        if m2: things[(int(m2.group(2)),int(m2.group(3)))]=m2.group(1)
    return walls,doors,things
W,D,T=load(sys.argv[1])
for q in sys.argv[2:]:
    if ':' in q:  # map print region x1,z1:x2,z2
        a,b=q.split(':'); x1,z1=map(int,a.split(',')); x2,z2=map(int,b.split(','))
        for z in range(z2,z1-1,-1):
            row=''.join('#' if (x,z) in W else 'D' if (x,z) in D else ('o' if (x,z) in T else '.') for x in range(x1,x2+1))
            print('%3d %s'%(z,row))
        print('    '+''.join(str(x%10) for x in range(x1,x2+1)))
    else:
        x,z=map(int,q.split(',')); print(q,'wall' if (x,z) in W else 'door' if (x,z) in D else '', T.get((x,z),''))
