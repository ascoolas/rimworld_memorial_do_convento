"""看布景里哪些格子占着：python3 Tools/e07/mapview.py x0 z0 x1 z1 布景1 布景2 …（名字不带 布景_ 和 .xml，集数自动找）。#墙 D门 T树 其它=物件首字母"""
import sys,glob,os
a=sys.argv[1:]; sys.argv=sys.argv[:1]; sys.path.insert(0,os.path.join(os.path.dirname(__file__),'../e03'))
import contextlib,io
with contextlib.redirect_stdout(io.StringIO()):
    s=open(os.path.join(sys.path[0],"lint.py"),encoding="utf-8").read().replace("sys.exit(1 if bad else 0)",""); lint=type(sys)("lint"); lint.__file__=os.path.join(sys.path[0],"lint.py"); exec(compile(s,lint.__file__,"exec"),lint.__dict__)
x0,z0,x1,z1=map(int,a[:4]); R=os.path.join(os.path.dirname(__file__),'../../Mod/')
sets=[os.path.relpath(glob.glob(f'{R}Scripts/EP0*/布景_{n}.xml')[0],R) for n in a[4:]]
F=lint.furniture(tuple(sets)); B,D=lint.walls(sets)
print('     '+''.join(str(x//10%10) if x%10==0 else '.' if x%5 else '5' for x in range(x0,x1+1)))
for z in range(z1,z0-1,-1): print(f'{z:4d} '+''.join('D' if (x,z) in D else '#' if (x,z) in B else ('T' if 'Tree' in F[(x,z)][0] else F[(x,z)][0].replace('MD_','')[0]) if (x,z) in F else ' ' for x in range(x0,x1+1)))
