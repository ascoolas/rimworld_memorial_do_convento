# -*- coding: utf-8 -*-
"""生成 /mnt/project-files/shoot/E05_拍摄计划.md。
所有镜头、存档、文件名、依赖都从 shots.py 和时间线读，状态（剧本写没写、还缺什么）每次运行自动刷新。
改计划只改 shots.py / 本文件，再跑一次；不要手改 md。"""
import json, os, sys, datetime
sys.path.insert(0, os.path.dirname(__file__))
from shots import *
import lib

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SCRIPTS = os.path.join(ROOT, 'Mod', 'Scripts', 'EP05')
OUT = '/mnt/project-files/shoot/E05_拍摄计划.md'
TAIL = 1.5
PARTS = {'SH21': 'abc'}
SH55_PARTS = {'D': '①②③', 'E': '④'}

tl = json.load(open(lib.TLFILE, encoding='utf-8'))
shot = {s['id']: s for s in tl['shots']}
scene_code = lambda sid: shot[sid]['scene'].split('-')[1]   # S01

def files(sid, title, batch):
    sc = scene_code(sid)
    if sid == 'SH55':
        ids = ['SH55' + {'①':'a','②':'b','③':'c','④':'d'}[c] for c in SH55_PARTS[batch]]
    elif sid in PARTS:
        ids = [sid + c for c in PARTS[sid]]
    else:
        ids = [sid]
    if sid in TAKES: title += '（一镜到底）'
    return [f'{sc}/E05-{sc}-{i}_{title}.xml' for i in ids]

import re, glob
def rec_len(f):
    """剧本里写的录制时长（<结束 秒>），没写剧本返回 None。"""
    p = os.path.join(SCRIPTS, f)
    if not os.path.exists(p): return None
    m = re.search(r'<结束 秒="([0-9.]+)"', open(p, encoding='utf-8').read())
    return float(m.group(1)) if m else None
def covers(sid, fs):
    """一镜到底的剧本里每个镜头号从第几秒开始（读剧本头注，和生成器一致）。"""
    if sid not in TAKES: return ''
    p = os.path.join(SCRIPTS, fs[0])
    if not os.path.exists(p): return '、'.join(TAKES[sid])
    got = re.findall(r'(SH\d+) 从 ([0-9.]+) 秒', open(p, encoding='utf-8').read().split('-->')[0])
    assert [g[0] for g in got][:len(TAKES[sid])] == TAKES[sid], (sid, got)
    return '<br>'.join(f'{a}：{int(float(b)) // 60}:{float(b) % 60:04.1f} 起' for a, b in got)
def check_all():
    """时间线上每个镜头号都要有着落；剧本文件和总表一一对应。"""
    have = {m for x in SHOTS for m in TAKES.get(x[0], [x[0]])} | {a for a, _ in POST}
    miss = [i for i in shot if i not in have]; assert not miss, ('没有剧本覆盖', miss)
    want = {f for x in SHOTS for f in files(x[0], x[2], x[1])}
    disk = {os.path.relpath(f, SCRIPTS) for f in glob.glob(os.path.join(SCRIPTS, 'S0*', '*.xml'))}
    assert disk <= want, ('多出来的旧剧本', sorted(disk - want))
def shot_len(sid, b, fs):
    ls = [rec_len(f) for f in fs]
    if all(x is not None for x in ls): return sum(ls), ls
    d = shot[sid]['dur'] + TAIL
    if sid == 'SH55': d = d / 4 * len(SH55_PARTS[b]) + TAIL
    return d, None
ART = '/mnt/project-files/art/sets/'
_defs = None
def mod_defs():
    global _defs
    if _defs is None:
        _defs = set()
        for f in glob.glob(os.path.join(ROOT, 'Mod', '**', '*.xml'), recursive=True):
            if '/Scripts/' in f: continue
            _defs |= set(re.findall(r'<defName>([^<]+)</defName>', open(f, encoding='utf-8', errors='ignore').read()))
    return _defs

PARENT = {S_1720: S_GONG}
import shutil
def sync_sets():
    """美术的布景文件同步进 Mod/Scripts/EP05（Arend 从 Mod 里跑）。"""
    for sv in SAVES:
        if not sv[2] or not os.path.exists(ART + sv[2]): continue
        dst = os.path.join(SCRIPTS, os.path.basename(sv[2]))
        if not os.path.exists(dst) or open(dst, 'rb').read() != open(ART + sv[2], 'rb').read():
            shutil.copyfile(ART + sv[2], dst); print('同步布景', dst)

def set_defs(save):
    sv = [x for x in SAVES if x[0] == save][0]
    txt = re.sub(r'<!--.*?-->', '', open(ART + sv[2], encoding='utf-8').read(), flags=re.S)
    hard = sorted({d for d in re.findall(r'\b(MD_[A-Za-z0-9_]+)(?![A-Za-z0-9_|])', txt) if d not in mod_defs()})
    soft = sorted({d for d in re.findall(r'\b(MD_[A-Za-z0-9_]+)\|', txt) if d not in mod_defs()})
    return hard, soft

def save_state(save):
    """(能不能建档, 说明)"""
    sv = [x for x in SAVES if x[0] == save][0]
    if sv[2] is None: return True, '已有'
    if not os.path.exists(ART + sv[2]): return False, '布景文件美术还没交'
    hard, soft = set_defs(save)
    if save in PARENT and not save_state(PARENT[save])[0]: return False, f'要先建好 {PARENT[save]}'
    if hard: return False, f'布景文件已交，但其中 {len(hard)} 件新道具 Mod 里还没有（{"、".join(hard)}），等美术贴图到了、导演接上 def 才能建档'
    if soft: return True, f'**可以先建档试拍**，但有 {len(soft)} 件新道具暂时用原版东西代替（{"、".join(soft)}）。贴图到了以后要重跑布景、重新另存'
    return True, '布景文件已交，道具齐全，可以建档'

sync_sets(); check_all()
SET_KEYS = {'M4工坊': S_GONG, 'M4_1720': S_1720, 'M1圣体节': S_M1, 'M2地牢': S_M2}
for k, sv in SET_KEYS.items():
    ok_, why_ = save_state(sv)
    n_ = why_.count('、') + 1 if '件新道具' in why_ else 0
    FEATURES[k] = (FEATURES[k][0] + '（存档 ' + sv + '）', ('布景文件美术已交；缺 %d 件新道具的贴图（美术）和 def（导演）' % n_) if n_ else FEATURES[k][1], '有' if ok_ else '缺')

def ranges(ids):
    nums = sorted(dict.fromkeys(int(i[2:]) for i in ids)); out = []; i = 0
    while i < len(nums):
        j = i
        while j + 1 < len(nums) and nums[j + 1] == nums[j] + 1: j += 1
        out.append(f'SH{nums[i]:02d}' + (f'–{nums[j]:02d}' if j > i else '')); i = j + 1
    return '、'.join(out)

def missing(deps):
    return [FEATURES[k][0] for k in deps if FEATURES[k][2] != '有' and k not in SET_KEYS]

def mmss(sec):
    sec = int(round(sec)); return f'{sec // 60}:{sec % 60:02d}'

today = datetime.date.today().isoformat()
L = []
w = L.append
w(f'# 第五集《圣体与大键琴》拍摄计划')
w('')
w(f'**最后更新：{today}**（这份文件由 `Tools/e05/plan.py` 自动生成，每次有变化都整份重写，不在文末追加更正。）')
w('')
w(f'- 剧本：`episodes/ep05/ep05_调度剧本_v2.txt`。时间表：`{os.path.basename(lib.TLFILE)}`（{"正式配音" if lib.VOICED else "估算，还没配音"}）。')
w('- 正式配音要等 ElevenLabs 额度重置。配音到了以后，镜头剧本会按真实时长全部重新生成，文件名不变，到时这份计划也会一起更新。')
w('- “录制”一栏是剧本自己写的时长（剧本里的 <结束>，已含 1.5 秒尾巴，有几条为了让人走完出画多留了几秒），按剧本跑完再停录就行。拆成几条的写成“4 + 9 秒”，依次录。')
_covered = {m for x in SHOTS for m in TAKES.get(x[0], [x[0]])}
_files = {f for x in SHOTS for f in files(x[0], x[2], x[1])}
w(f'- **能一条录完的都合成了一镜到底**：同一场、同一地点、时间连着的镜头不再分开录。{len(_covered)} 个镜头号，现在只要录 {len(_files)} 条。剧本名字带“（一镜到底）”的就是合并的，文件用第一个镜头号命名。')
w('- “包含镜头”一栏写明这一条里每个镜头号从第几秒开始，剪辑按这个对时间线，中间不用剪。一条没录好就整条重录，不要接。')
w('- 第五集新的 9 张演员卡（斯卡拉蒂、公主-8岁、圣乔治、小侍从、房东寡妇、宗教裁判所囚犯、狱卒、发烧的男人、巴尔塔萨-34）和 9 个群演模板是美术初稿：第一次在镜头里出现时看一眼外貌，满意就“存为演员卡”锁定，不满意告诉我或美术。')
w('')
w('## 一、总览')
w('')
w('| 批次 | 存档 | 镜头数 | 录制合计 | 现在能拍吗 |')
w('|---|---|---|---|---|')
rows_by_batch = {}
for b, save, desc in BATCHES:
    rows = [x for x in SHOTS if x[1] == b]
    rows_by_batch[b] = rows
    total = 0.0; nfiles = 0; written = 0; miss = set()
    for sid, _, title, note, deps in rows:
        fs = files(sid, title, b); nfiles += len(fs)
        written += sum(os.path.exists(os.path.join(SCRIPTS, f)) for f in fs)
        d, _ = shot_len(sid, b, fs)
        total += d
        miss |= set(missing(deps))
    okS, why = save_state(save)
    if not okS: ready = '不能：存档还建不了（见第二节）'
    elif written < nfiles: ready = f'不能：镜头剧本还没写（{written}/{nfiles}）'
    elif miss: ready = f'能拍，但有 {len(miss)} 样东西还没做，会用剧本里的后备方案'
    else: ready = '**能拍**'
    w(f'| {b} | {save} | {nfiles} 条 | 约 {mmss(total)} | {ready} |')
w('')
w('后期（不用拍）：' + '；'.join(f'{a} {t}' for a, t in POST) + '；以及各处年份字卡。')
w('')
w('## 二、开拍前要准备的存档（按顺序做）')
w('')
w('每个布景剧本跑完先点“检查”，零报错再另存。开拍前照旧：OBS 应用音频对准 RimWorld.exe，再加桌面音频备份，先录 3 秒试听。')
w('')
w('| 顺序 | 存档名 | 怎么做 | 现在的状态 | 备注 |')
w('|---|---|---|---|---|')
for i, (name, how, st, note) in enumerate(SAVES, 1):
    w(f'| {i} | **{name}** | {how} | {save_state(name)[1]} | {note} |')
w('')
w('## 三、各批次镜头（表里的顺序就是建议的实拍顺序）')
w('')
w('剧本文件都在 `Mod/Scripts/EP05/` 下面。“剧本”一栏：✓ 已写好，空着就是还没写。“还缺”一栏列出这一条要用、但还没做好的东西。')
for b, save, desc in BATCHES:
    w('')
    w(f'### {b} 批：{save}')
    w('')
    w(desc + '。')
    w('')
    w('| # | 镜头 | 剧本文件 | 剧本 | 录制 | 包含镜头 | 说明 | 还缺 |')
    w('|---|---|---|---|---|---|---|---|')
    for i, (sid, _, title, note, deps) in enumerate(rows_by_batch[b], 1):
        fs = files(sid, title, b)
        ok = all(os.path.exists(os.path.join(SCRIPTS, f)) for f in fs)
        d, ls = shot_len(sid, b, fs)
        if ls and len(fs) > 1: dtxt = ' + '.join(f'{x:.0f}' for x in ls) + ' 秒'
        elif ls: dtxt = f'{d:.0f} 秒'
        elif sid == 'SH55': dtxt = f'每段约 {shot[sid]["dur"] / 4 + TAIL:.0f} 秒'
        elif len(fs) > 1: dtxt = f'共约 {d:.0f} 秒，分 {len(fs)} 条'
        else: dtxt = f'约 {d:.0f} 秒'
        m = missing(deps)
        w(f'| {i} | {sid} | ' + '<br>'.join(f'`{f}`' for f in fs) + f' | {"✓" if ok else ""} | {dtxt} | {covers(sid, fs)} | {note} | {"；".join(m)} |')
w('')
w('没有合并的镜头，原因都是下面几种：换了存档或地点；时间跳了（SH08 → SH09、SH85 → SH86）；本来就是蒙太奇，要的就是切（SH21 四季、SH55 夜蒙太奇）；圣体节前一天到黎明每条都在城里不同的地方（SH24–29）；或者前后都是别的场，自己单独一条（SH06、SH18、SH41、SH54、SH56–58、SH80、SH97）。')
w('')
w('## 四、还没做好的东西')
w('')
todo = [(k, v) for k, v in FEATURES.items() if v[2] != '有']
if not todo:
    w('没有：所有镜头要用的道具、演员卡、群演模板、动作和布景都已经进 Mod。')
else:
    w('| 东西 | 谁做 | 用在哪些镜头 |')
    w('|---|---|---|')
    for k, (desc, who, st) in todo:
        used = [x[0] for x in SHOTS if k in x[4]]
        w(f'| {desc} | {who} | {ranges(used)} |')
w('')
w('已经做好的：' + '；'.join(v[0] for v in FEATURES.values() if v[2] == '有') + '。')
w('')
open(OUT, 'w', encoding='utf-8').write('\n'.join(L))
print('写入', OUT, len(L), '行')
