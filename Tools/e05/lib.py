# E05 镜头剧本生成器公用部分（复制 E04 lib）。配音前读估算时间表 ep05_timeline_v2.json；配音定时版（v2.1 起）到了自动换，放 voiced_v1/words.tsv 后重跑 gen*.py。
import re, json, os, unicodedata
EP='/mnt/project-files/episodes/ep05/'
TLFILE=next(EP+f for f in ('ep05_timeline_v2.3.json','ep05_timeline_v2.2.json','ep05_timeline_v2.1.json','ep05_timeline_v2.json') if os.path.exists(EP+f))
WORDS=EP+'voiced_v1/words.tsv'
D='/home/claude/rimworld/Mod/Scripts/EP05/'
TL=json.load(open(TLFILE))
SH={s['id']:s for s in TL['shots']}
NAR={n['id']:n for s in TL['shots'] for n in s['narration']}
NSHOT={n['id']:s['id'] for s in TL['shots'] for n in s['narration']}
VOICED=not TLFILE.endswith('ep05_timeline_v2.json') and os.path.exists(WORDS)
WT={}
if VOICED:
    for l in open(WORDS,encoding='utf-8').read().split('\n')[1:]:
        if l.strip():
            n,i,w,a,b=l.split('\t'); WT.setdefault(n,[]).append((w,float(a),float(b)))
TAIL=1.5   # 估算版：每条尾巴多留 1.5 秒，拍出来只长不短
def _norm(s): return ''.join(c for c in unicodedata.normalize('NFD',s.lower()) if c.isalnum())
def t(nid, word, k=1, end=False):
    """旁白 nid 里第 k 个含 word 的词开始（end=True 结束）的时刻，相对本镜头开头（秒）。"""
    n=NAR[nid]; s=SH[NSHOT[nid]]; base=n['start']-s['start']
    if VOICED:
        ws=WT[nid]
        hits=[x for x in ws if _norm(x[0]).startswith(_norm(word))]
        w=hits[k-1]; return round(base+(w[2] if end else w[1]),2)
    txt=n['pt']; low=_norm(word); words=txt.split()
    if os.environ.get('T_STRICT'):
        hs=[w for w in words if _norm(w).startswith(low)]
        if len(hs)>1: print(f'  多处 {nid} “{word}” 取第{k}个：{hs}')
    pos=0; hit=0
    for w in words:
        if _norm(w).startswith(low):
            hit+=1
            if _norm(w)!=low and os.environ.get('T_STRICT'): print(f'  注意 {nid} “{word}” 第{hit}个命中的是 “{w}”')
            if hit==k:
                c=pos+(len(w) if end else 0)
                return round(base+n['dur']*c/len(txt),2)
        pos+=len(w)+1
    raise KeyError(f'{nid} 里没有第 {k} 个 “{word}”')
def nstart(nid): return round(NAR[nid]['start']-SH[NSHOT[nid]]['start'],2)
def nend(nid): n=NAR[nid]; return round(n['start']+n['dur']-SH[NSHOT[nid]]['start'],2)
BAL='  <换义肢 秒="0" 角色="巴尔塔萨" 类型="铁钩"/>\n'
def W(sid,title,save,hour,body,notes='',season='夏',weather='晴',idle='',extra_head='',dur=None):
    s=dict(SH[re.sub(r'[a-z]$','',sid)]); scene=s['scene'].split('-')[1]
    d=dur or s['dur']+(0 if VOICED else TAIL)
    nar='；'.join('%s @%.1f'%(n['id'],n['start']-s['start']) for n in s['narration'])
    hh='%d:%02d'%(int(hour),round((hour%1)*60))
    head=f"""E05-{scene}-{sid}  {title}  {d:.2f} 秒（时间线 {s['dur']} 秒{'' if VOICED else '，估算版，尾巴多留 %.1f 秒'%TAIL}）  存档：{save}（{hh}，{season}，{weather}）
  调度：{s['camera']}
  动作：{s['action']}"""
    if notes: head+='\n  '+notes.strip().replace('\n','\n  ')
    head+=f'\n  旁白：{nar or "无"}'
    out=f'''<?xml version="1.0" encoding="utf-8"?>
<!--
{head}
-->
<剧本 名称="E05-{scene}-{sid} {title}" 镜头号="E05_{sid}">
  <时刻 秒="0" 小时="{hour}"/>
  <季节 秒="0" 季节="{season}"/>
  <天气 秒="0" 类型="{weather}"/>
{extra_head}{idle}{body.strip(chr(10))}
  <结束 秒="{d:.2f}"/>
</剧本>
'''
    # 只吸镜头的缩放（<镜头>/<跟随>）；<道具 缩放> 是道具放大倍数，不能吸（2026-12-21 SH23 灵车 1.5 被吸成 2.5 变巨车）
    out=re.sub(r'<(镜头|跟随)\b[^>]*>',lambda t:re.sub(r'缩放="([0-9.]+)"',lambda m:f'缩放="{snapzoom(float(m.group(1)))}"',t.group(0)),out)
    path=f'{D}{scene}/E05-{scene}-{sid}_{title}.xml'; os.makedirs(os.path.dirname(path),exist_ok=True)
    open(path,'w',encoding='utf-8').write(out)
    return path

# 2026-12-19 Arend：同一场相邻镜头景别要么一样、要么差得很大（主机位+特写）。
# 所有缩放吸到固定档位，任意两档至少差 1.8 倍；中间值偏向推近（不需要环境就推上去）。
ZOOM_TIERS=[(3.3,'2.5'),(5.5,'4.5'),(11.5,'8.5'),(22,'16'),(42,'30'),(1e9,'60')]
def snapzoom(z):
    if z>=22: return f'{z:g}'   # 大远景按剧本写的走（要同时框住远处两样东西），和相邻近景本来就差很多
    for lim,v in ZOOM_TIERS:
        if z<=lim: return v

def spd(a, b, secs):
    """从 a 走到 b（"x,z"）在 secs 秒内走完的固定速度（格/秒）：两人并肩走用同一种算法，速度恒定、不忽快忽慢。"""
    ax,az=map(float,a.split(',')); bx,bz=map(float,b.split(','))
    dx,dz=abs(bx-ax),abs(bz-az); d=max(dx,dz)+0.414*min(dx,dz)
    return round(max(0.3,d/max(0.5,secs)),2)

def dist(a,b):
    ax,az=map(float,a.split(',')); bx,bz=map(float,b.split(','))
    dx,dz=abs(bx-ax),abs(bz-az); return max(dx,dz)+0.414*min(dx,dz)

def walkpath(who, pts, t0, speed, face=None):
    """沿几个点连续走，固定速度：每段到点时间按距离/速度算好，下一段在到点那一刻接上（不停顿、不加速）。返回 (xml, 到达时刻)。"""
    out=''; t=t0
    for i,(a,b) in enumerate(zip(pts,pts[1:])):
        f=f' 面向="{face}"' if face and i==len(pts)-2 else ''
        out+=f'  <走 秒="{t:.2f}" 角色="{who}" 到="{b}" 速度="{speed}"{f}/>\n'
        t+=dist(a,b)/speed
    return out,round(t,2)

def pathlen(pts): return sum(dist(a,b) for a,b in zip(pts,pts[1:]))
