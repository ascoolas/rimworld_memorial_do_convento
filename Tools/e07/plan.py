# -*- coding: utf-8 -*-
"""生成 /mnt/project-files/shoot/E07_拍摄计划.md。文件名、时长、每个镜头从第几秒起都从剧本文件里读；说明在 shots.py。
有变化就重跑整份，不要手改 md，不在文末追加更正。"""
import glob, os, re, sys, datetime
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from shots import *
import lib
OUT='/mnt/project-files/shoot/E07_拍摄计划.md'
F={}
for f in glob.glob(lib.D+'S0*/*.xml'):
    s=open(f,encoding='utf-8').read(); head=s.split('-->')[0]
    sid=re.search(r'-(SH\d+[a-z]?)_',os.path.basename(f))[1]; assert sid not in F,('同一个号两份剧本',sid)
    F[sid]=dict(file=os.path.relpath(f,lib.D),sec=float(re.search(r'<结束 秒="([\d.]+)"',s)[1]),save=re.search(r'存档：([^（\n]+)',head)[1].strip(),cov=re.findall(r'(SH\d+) 从 ([\d.]+) 秒',head))
listed=[sid for *_,rows in BATCHES for sid,_ in rows]
assert len(listed)==len(set(listed)) and set(listed)==set(F),('总表和剧本文件对不上',set(listed)^set(F))
for b,save,_,rows in BATCHES:
    for sid,_ in rows: assert F[sid]['save']==save,(sid,F[sid]['save'],save)
have={re.sub('[a-z]$','',s) for s in F}|{a for v in F.values() for a,_ in v['cov']}|{a for a,_ in POST}
assert set(lib.SH)<=have,('没有剧本的镜头',set(lib.SH)-have)
for _,_,sc,_ in SAVES: assert sc is None or os.path.exists(lib.D+sc+'.xml'),sc
ms=lambda x:f'{int(x)//60}:{x%60:04.1f}'
mm=lambda x:f'{int(round(x))//60}:{int(round(x))%60:02d}'
L=[]; w=L.append
w('# 第七集《木岛 A Ilha da Madeira》拍摄计划\n')
w(f'**最后更新：{datetime.date.today().isoformat()}**（自动生成，每次有变化整份重写，以最新这份为准）\n')
w(f'- 全集 {len(lib.SH)} 个镜头号，要录 **{len(F)} 条**，合计约 {mm(sum(v["sec"] for v in F.values()))}。'+'；'.join(f'{a} 是{t}' for a,t in POST)+'，后期做，不用拍。')
w('- **先拍两条样片**：A 批 SH28、D 批 SH01（表里标 ★）。这两条没问题，其余再按批次拍。')
w('- 开拍前：GitHub Desktop 点 Pull，**重启 RimWorld**（有新代码和新贴图）。每条先按“检查”，没有红字再录。')
w('- “录制”是剧本自己写的时长，跑完再停录。旁白还没配，时长是估算；配音到了剧本会按真实时长重新生成，文件名不变。')
w('- 第七集还没有一条在游戏里跑过，只做过离线检查（站位、走位、时间、道具）。第一次跑出红字或者哪里怪，截图或者发 Player.log 给我。')
w('- “包含镜头”写的是一镜到底的剧本里，每个镜头号从第几秒开始，给剪辑对时间线用。没录好就整条重录。\n')
w('## 一、总览\n'); w('| 批次 | 存档 | 条数 | 录制合计 |'); w('|---|---|---|---|')
for b,save,_,rows in BATCHES: w(f'| {b} | {save} | {len(rows)} | 约 {mm(sum(F[s]["sec"] for s,_ in rows))} |')
w('\n## 二、先把存档做好\n'); w('布景剧本都在 `EP07/` 下面。每个跑完先点“检查”，没有红字再另存。\n'); w('| 顺序 | 另存为 | 从哪来 | 运行哪个布景剧本 | 注意 |'); w('|---|---|---|---|---|')
for i,(n,how,sc,note) in enumerate(SAVES,1): w(f'| {i} | **{n}** | {how} | {"`"+sc+"`" if sc else "不用跑"} | {note} |')
w('\n## 三、各批次镜头\n'); w('表里的顺序就是建议的实拍顺序。剧本在 `EP07/` 下面。')
for b,save,desc,rows in BATCHES:
    w(f'\n### {b} 批：{save}\n'); w(desc+'。\n'); w('| # | 镜头 | 剧本 | 录制 | 看什么 | 包含镜头 |'); w('|---|---|---|---|---|---|')
    for i,(sid,note) in enumerate(rows,1):
        v=F[sid]; w(f'| {i} | {sid} | `{v["file"][:-4]}` | {v["sec"]:.0f} 秒 | {note} | '+'<br>'.join(f'{a} {ms(float(t))}' for a,t in v['cov'])+' |')
w('\n## 四、和编剧剧本不一样的地方\n'); w('这些是为了在游戏里拍得出来改的，不满意告诉我，单条改。\n')
for a,t in DEVI: w(f'- {a}：{t}。')
open(OUT,'w',encoding='utf-8').write('\n'.join(L)+'\n'); print(OUT,len(F),'条')
