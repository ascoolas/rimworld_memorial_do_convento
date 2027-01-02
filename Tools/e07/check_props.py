"""同一个存档里，哪条剧本挪过/缩放过的道具，别的用到它的剧本开场都要先 复位（或重新放置）。用法：python3 Tools/e07/check_props.py"""
import re,glob,collections
F={}; 
for f in sorted(glob.glob('Mod/Scripts/EP07/S*/*.xml')):
    s=open(f).read()
    save=re.search(r'存档：(\S+?)（',s).group(1); body=s[s.index('<剧本'):]; F[f]=(save,body)
moved=collections.defaultdict(set)
for f,(sv,b) in F.items():
    for t,a in re.findall(r'<(移动道具|道具) ([^>]*)/>',b):
        d=dict(re.findall(r'(\S+?)="([^"]*)"',a))
        if re.search(rf'<放置 [^>]*到="{d["到"]}"',b): continue   # 这条自己放的，下一条开场 Mod 会收走
        if t=='移动道具' or ('层' not in d and any(k in d for k in('缩放','透明','倾斜','自转','高度'))): moved[sv,d['到']].add(f)
bad=0
for f,(sv,b) in F.items():
    for (s2,c) in moved:
        if s2!=sv or f'"{c}"' not in b: continue
        if re.search(rf'<道具 秒="0" 到="{c}" 复位="是"',b) or re.search(rf'<放置 秒="0" [^>]*到="{c}"',b): continue
        bad+=1; print('没复位',c,f.split('/')[-1],'（挪过它的：',', '.join(sorted(x.split('/')[-1][:14] for x in moved[s2,c])),'）')
print('问题',bad)
