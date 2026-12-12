import re,sys,glob
exec(open('occ.py').read().split('W,D,T=load')[0])
W,D,T=load('M3')
for f in sorted(glob.glob('/home/claude/rimworld/Mod/Scripts/EP03/S0*/*.xml')):
    s=open(f,encoding='utf-8').read()
    for tag,a in re.findall(r'<(登场|走|放置|放下) ([^>]*)/>',s):
        m=re.search(r'到="(\d+),(\d+)"',a)
        if not m: continue
        c=(int(m.group(1)),int(m.group(2)))
        if c in W or (c in T and tag!='放置'): print(f.split('/')[-1],tag,c,'WALL' if c in W else T[c])
