# -*- coding: utf-8 -*-
"""离线走位检查：按直线近似推演每个有名字的演员每一刻在哪里，查长镜头里容易“瞬移/穿帮”的地方。
用法：python3 Tools/e05/check_walk.py Mod/Scripts/EP05/S0*/*.xml
查：递东西/拿/放下/抱住距离、走路没走完就做动作、坐在没有椅子的格子、同一人气泡和动作重叠、说话的人不在画面里、
    0 秒以后在画面里登场/退场/放置、两人站同一格、镜头运动互相打断。游行、骑乘、上道具的人位置不推演（跳过）。"""
import sys, re, os, math, xml.etree.ElementTree as ET
ROOT=os.path.abspath(os.path.join(os.path.dirname(__file__),'..','..'))
SEATS=re.compile(r'Stool|Chair|Armchair|Banco|Cadeira|Poltrona|Bed|Cama|Couch|Throne|Sofa|Pew|Assento|Tapete_Sit|Pedra_Banco',re.I)
def xz(s):
    m=re.fullmatch(r'\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*',s or ''); return (float(m[1]),float(m[2])) if m else None
def octi(a,b):
    dx,dz=abs(a[0]-b[0]),abs(a[1]-b[1]); return max(dx,dz)+0.414*min(dx,dz)
def cheb(a,b): return max(abs(a[0]-b[0]),abs(a[1]-b[1]))
def seatcells(txt):
    head=txt.split('-->')[0]; out=set()
    srcs=[txt]+[open(os.path.join(ROOT,'Mod',p),encoding='utf-8').read() for p in re.findall(r'Scripts/[^\s，。]+?\.xml',head) if os.path.exists(os.path.join(ROOT,'Mod',p))]
    for s in srcs:
        for e in re.findall(r'<(?:放置|建|家具|道具|地铺|物件)\b[^>]*>',s):
            n=re.search(r'物品="([^"]+)"',e) or re.search(r'(?:物|类型|def)="([^"]+)"',e); c=re.search(r'到="([\d.]+),([\d.]+)"',e)
            if n and c and SEATS.search(n[1]): out.add((int(float(c[1])),int(float(c[2]))))
            if n and c and n[1].startswith('MD_Banco|') or n and c and n[1]=='MD_Banco':   # 长凳占两格
                d=re.search(r'面向="(.)',e); dx,dz={'东':(0,-1),'西':(0,1),'北':(1,0),'南':(-1,0)}[d[1] if d else '北']; out.add((int(float(c[1]))+dx,int(float(c[2]))+dz))
    return out
def check(f):
    txt=open(f,encoding='utf-8').read(); evs=[e for e in ET.fromstring(txt)]
    T=lambda e: float(e.get('秒','0')); evs=sorted(enumerate(evs),key=lambda p:(T(p[1]),p[0])); evs=[e for _,e in evs]
    end=max(T(e) for e in evs if e.tag=='结束'); seats=seatcells(txt); msgs=[]
    say=lambda t,m: msgs.append((t,m))
    tr={}      # 演员 -> [(t0,p0,t1,p1)]
    skip={}    # 演员 -> 从何时起位置不可推
    def pos(a,t):
        if a in skip and t>=skip[a]: return None
        r=None
        for t0,p0,t1,p1 in tr.get(a,[]):
            if t+1e-6>=t0: r=p1 if t>=t1 else (p0[0]+(p1[0]-p0[0])*(t-t0)/(t1-t0),p0[1]+(p1[1]-p0[1])*(t-t0)/(t1-t0))
        return r
    def walking(a,t):
        s=[x for x in tr.get(a,[]) if x[0]<=t+1e-6]; return bool(s) and s[-1][2]>t+0.35
    cams=[]    # (t0,t1,(x,z,zoom) or 跟随)
    for e in evs:
        if e.tag in('镜头','跟随'): cams.append(e)
    # 牲口（一个组只有一头的）和骑着它的人：位置跟着算
    solo={}; ride={}
    for e in evs:
        if e.tag=='群演' and e.get('动物'): solo.setdefault(e.get('组'),[]).append(e)
    solo={'组:'+g:es[0] for g,es in solo.items() if len(es)==1 and es[0].get('数量','1')=='1'}
    for g,e in solo.items():
        z=[float(v) for v in e.get('区域').split(',')]; tr[g]=[(T(e),(z[0],z[1]),T(e),(z[0],z[1]))]
    def at(a,t):   # 骑着的人 = 坐骑的位置
        m=[r for r in ride.get(a,[]) if r[0]<=t+1e-6]
        return pos(m[-1][1],t) if m and m[-1][1] else pos(a,t)
    # 先建走位
    for e in evs:
        a=e.get('角色','') or ''; t=T(e)
        if a.startswith('组:') and a not in solo: continue
        if e.tag=='登场': tr.setdefault(a,[]).append((t,xz(e.get('到')),t,xz(e.get('到')))); skip.pop(a,None)
        elif e.tag=='走':
            p,q=pos(a,t),xz(e.get('到'))
            if p and q:
                if e.get('速度') : tr[a].append((t,p,t+octi(p,q)/float(e.get('速度')),q))
        elif e.tag in('骑','上道具','登上','绕'):
            skip[a]=t
            if e.tag=='骑' and e.get('坐骑') in solo: ride.setdefault(a,[]).append((t,e.get('坐骑')))
        elif e.tag=='搬运' and e.get('人'): skip[e.get('人')]=t
        elif e.tag=='下马':
            m=at(a,t); q=xz(e.get('到'))
            mt=[r[1] for r in ride.get(a,[]) if r[0]<=t+1e-6]
            if m and q and math.hypot(m[0]-q[0],m[1]+0.3-q[1])>2.8: say(t,f'下马 {a}：坐骑在 {m}，落脚格 {q} 太远，会平移飘过去')
            if mt and mt[-1] in tr and walking(mt[-1],t-0.35): say(t,f'下马 {a}：坐骑还没停')
            ride.setdefault(a,[]).append((t,None))
            skip.pop(a,None); tr.setdefault(a,[]).append((t,xz(e.get('到')),t,xz(e.get('到'))))
        elif e.tag=='游行':
            for n in re.split(r'[;，,、 ]+',e.get('队列','')): 
                if n in tr: skip[n]=t
    def cam(t):
        cur=None
        for e in cams:
            t0=T(e)
            if t0>t+1e-6: break
            d=float(e.get('用时') or 0)
            if e.tag=='镜头':
                q=xz(e.get('对准')); 
                if not q: cur=None; continue
                g=(q[0],q[1],float(e.get('缩放')))
            else:
                p=at(e.get('角色'),t); o=xz(e.get('偏移') or '0,0')
                if not p: cur=None; continue
                g=(p[0]+o[0],p[1]+o[1],float(e.get('缩放')))
            if d and t<t0+d and cur:
                k=(t-t0)/d; k=k*k*(3-2*k); cur=tuple(c+(x-c)*k for c,x in zip(cur,g))
            else: cur=g
        return cur
    def seen(p,t,m=0.3):
        c=cam(t)
        return None if not c or not p else abs(p[0]-c[0])<=c[2]*1.78-m and abs(p[1]-c[1])<=c[2]-m
    cm=[(T(e),T(e)+float(e.get('用时') or 0)) for e in cams]
    for (a0,a1),(b0,b1) in zip(cm,cm[1:]):
        if a1>b0+0.05: say(b0,f'镜头运动还没停（到 {a1:.1f}）就开始下一个')
    if cm and cm[-1][1]>end+0.05: say(cm[-1][0],f'最后一个镜头运动到 {cm[-1][1]:.1f}，超过结束 {end:.1f}')
    bub={};act={}
    for e in evs:
        a=e.get('角色','') or ''; t=T(e); tag=e.tag; p=pos(a,t) if a in tr else None
        if t>end+0.01: say(t,f'{tag} {a} 在结束之后')
        if t>0 and tag in('登场','放置','退场','群演'):
            q=xz(e.get('到')) or p
            if tag=='群演':
                z=[float(v) for v in e.get('区域').split(',')]; q=((z[0]+z[2])/2,(z[1]+z[3])/2)
            if a.startswith('组:'): say(t,f'（看一眼）{tag} {a}：确认已在画外')
            elif seen(q,t,-0.6): say(t,f'{tag} {a or e.get("物品") or e.get("组")} 在画面里（{q}）')
        if tag in('拿',) and e.get('从') and p and cheb(p,xz(e.get('从')))>2.05: say(t,f'拿 {a} 离东西 {cheb(p,xz(e.get("从"))):.1f} 格')
        if tag=='放下' and p and cheb(p,xz(e.get('到')))>2.05: say(t,f'放下 {a} 离落点 {cheb(p,xz(e.get("到"))):.1f} 格')
        if tag in('给','抱住','搬运'):
            q=pos(e.get('对象') or e.get('目标') or e.get('人'),t-0.01)
            if p and q and cheb(p,q)>(2.3 if tag=='给' else 1.6): say(t,f'{tag} {a} 两人相距 {cheb(p,q):.1f} 格')
        if tag in('动作','姿势','给','拿','放下','抱住') and p and walking(a,t):
            w=[x for x in tr[a] if x[0]<=t+1e-6][-1]; say(t,f'{tag} {e.get("类型","")} {a} 还在走（约 {w[2]:.1f} 才到 {w[3]}）')
        if tag=='姿势' and e.get('类型')=='坐' and p:
            w=tr[a][-1] if not [x for x in tr[a] if x[0]<=t+1e-6] else [x for x in tr[a] if x[0]<=t+1e-6][-1]
            c=(int(w[3][0]),int(w[3][1]))
            if c not in seats: say(t,f'{a} 坐在 {c}，没找到椅子')
        if tag=='气泡':
            d=float(e.get('用时') or 2)
            if a in bub and bub[a][0]>t+0.15: say(t,f'{a} 气泡重叠：{bub[a][1]} 到 {bub[a][0]:.1f}，{e.get("类型")} 从 {t:.1f}')
            bub[a]=(t+d,e.get('类型'))
            if d<=0.4: say(t,f'{a} 气泡只有 {d} 秒')
            if t+d>end+0.6: say(t,f'（看一眼）{a} 气泡 {e.get("类型")} 到 {t+d:.1f}，超过结束 {end:.1f}')
            if p and seen(p,t+0.3) is False: say(t,f'{a} 出气泡时不在画面里')
        if tag=='动作':
            d=float(e.get('用时') or 0.8)
            if d<=0.3: say(t,f'{a} 动作 {e.get("类型")} 只有 {d} 秒')
            if a in act and act[a][0]>t+0.3 and not a.startswith('组:'): say(t,f'{a} 动作重叠：{act[a][1]} 到 {act[a][0]:.1f}，{e.get("类型")} 从 {t:.1f}')
            act[a]=(t+d,e.get('类型'))
            if p and seen(p,t+0.2,0) is False: say(t,f'（看一眼）{a} 动作 {e.get("类型")} 不在画面里')
        if tag=='走' and p and t>0:
            if walking(a,t-0.01) and [x for x in tr[a] if x[0]<t-0.01]:
                w=[x for x in tr[a] if x[0]<t-0.01][-1]
                if w[2]>t+0.35: say(t,f'{a} 上一段路没走完（约 {w[2]:.1f} 到）就改道')
            busy=act.get(a)
            if busy and busy[0]>t+0.3: say(t,f'{a} 边做 {busy[1]}（到 {busy[0]:.1f}）边走')
    ms=list(solo); near=set()
    for k in range(int(end*5)):
        for i,a in enumerate(ms):
            for b in ms[i+1:]:
                p,q=pos(a,k*0.2),pos(b,k*0.2)
                if (a,b) not in near and p and q and math.hypot(p[0]-q[0],p[1]-q[1])<1.2: near.add((a,b)); say(k*0.2,f'{a} 和 {b} 叠在一起（{p}），会穿模')
    names=[a for a in tr if a not in solo]; hit=set(); k=0
    while k*0.5<=end:
        t=k*0.5; k+=1
        for i,a in enumerate(names):
            for b in names[i+1:]:
                if (a,b) in hit: continue
                p,q=pos(a,t),pos(b,t)
                if p and q and not walking(a,t) and not walking(b,t) and cheb(p,q)<0.5: say(t,f'{a} 和 {b} 站在同一格 {p}'); hit.add((a,b))
    for a in names:
        if a in skip: continue
        w=tr[a][-1]
        if w[2]>end+0.3 and seen(pos(a,end),end): say(w[0],f'（看一眼）{a} 到结束时还在画面里走（约 {w[2]:.1f} 才到）')
    if msgs:
        print('##',os.path.basename(f))
        for t,m in sorted(msgs): print(f'   {t:6.2f}  {m}')
    return len([1 for _,m in msgs if not m.startswith('（看一眼）')])
n=sum(check(f) for f in sys.argv[1:]); print('走位问题',n)
