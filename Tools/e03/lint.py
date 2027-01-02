"""镜头剧本离线检查：标签/属性名 + 常见数值错误 + 以前审片反复出过的问题（见备忘 feedback-recurring）。
用法：python3 Tools/e03/lint.py Mod/Scripts/EP03/*/*.xml"""
import re,sys,os,xml.etree.ElementTree as ET
SRC=os.path.join(os.path.dirname(__file__),'../../Mod/Source/Director/')
def rd(n): return open(SRC+n,encoding='utf-8').read()
cmd=rd('Commands.cs'); perf=rd('Performance.cs')
tags=dict(re.findall(r'\{ "([^"]+)", CommandKind\.(\w+) \}',cmd))
attrs={k:re.findall(r'"([^"]+)"',v) for k,v in re.findall(r'\{ CommandKind\.(\w+), new(?:\[\]| string\[0\])\s*\{?([^}]*)\}',cmd)}
def dictkeys(name):
    m=re.search(name+r' = new Dictionary<string, string>\s*\{(.*?)\n\s*\};',perf,re.S)
    return set(re.findall(r'\{ "([^"]+)",',m.group(1))) if m else set()
anims=dictkeys('animNames'); poses=dictkeys('poseNames'); bubbles=dictkeys('bubbleDefs')|dictkeys('iconBubbles')
# 多层道具（能 上道具 / 移动道具 的）：从 Defs 里按 ParentName 链找
DEFS=os.path.join(os.path.dirname(__file__),'../../Mod/Defs/')
# 必填属性（照 Mod/Source/Director 里各指令的检查写）
_w=('角色',)
REQ={'拿':('角色','物品|动物'),'拿着':('角色','物品|动物'),'给':('角色','对象'),'收起':_w,'放下':_w,'吃':_w,'震动':('强度',),'攻击':('角色','目标'),'痊愈':_w,'射击':('角色','目标|对准'),
 '伤害':_w,'致死':_w,'持械':_w,'换装':_w,'门':('到','状态'),'灯':('到','状态|亮度'),'拖':('角色','尸体'),'松手':_w,'道具':('到',),'移动道具':('到',),'上道具':('角色|道具','到'),'下道具':_w,
 '抬高':_w,'骑':('角色','坐骑'),'绕':_w,'破碎':('到',),'洒水':_w,'眼睛':_w,'昏倒':_w,'铺板':_w,'抱住':_w,'举起':_w,'抬杠':('到',),'拉绳':('到',),'走':('角色','到|偏移'),'面向':('角色','目标'),
 '天气':('类型',),'登场':('角色','到'),'退场':_w,'扔':('角色','物品'),'脚印':_w,'跳舞':_w,'绑':_w,'锚点':('名',),'群演':('组',),'解散':('组',),'闲逛':_w,'姿势':_w,'气泡':_w,'动作':_w,
 '放置':('物品','到'),'火光':('目标',),'环境光':('亮度',),'效果':('类型','角色|到'),'粒子':('类型','角色|到'),'着火':('角色|道具|到',),'扑火':('角色','到'),'罩头':('角色','同')}
_par={}; _cls={}; THINGS=set()   # THINGS：能放、能拿、能穿的（ThingDef）；义肢 MD_IronHook 是 HediffDef，不算
for fn in os.listdir(DEFS):
    if not fn.endswith('.xml'): continue
    try: r=ET.parse(DEFS+fn).getroot()
    except Exception: continue
    for d in r:
        n=d.findtext('defName') or d.get('Name')
        if d.tag=='ThingDef' and d.findtext('defName'): THINGS.add(d.findtext('defName'))
        if not n: continue
        _par[n]=d.get('ParentName'); _cls[n]=d.findtext('thingClass') or ''
def weapon(n,depth=0):   # MD_ 武器必须一路继承到原版 BaseWeapon，否则 <持械> 会报错
    return n is not None and depth<10 and (n=='BaseWeapon' or weapon(_par.get(n),depth+1))
def layered(n,depth=0):
    if n is None or depth>10: return False
    if 'Building_MDProp' in _cls.get(n,'') or n=='MD_LayeredPropBase': return True
    if _cls.get(n): return False
    return layered(_par.get(n),depth+1)
ZOOMW={'特写','近景','中景','全景','大全景','鸟瞰'}
def num(s):
    try: return float(s)
    except: return None
# 布景里的墙、2×2 桌子：剧本头注写了“布景 Scripts/…xml”的，离线查 登场/走 的格子站不站得了人
_blockcache={}; _doorcache={}
def blocked(setpath):
    if setpath in _blockcache: return _blockcache[setpath]
    B=set(); DOORS=_doorcache.setdefault(setpath,set())
    try: txt=open(os.path.join(os.path.dirname(__file__),'../../Mod/',setpath),encoding='utf-8').read()
    except Exception: _blockcache[setpath]=B; return B
    for m in re.finditer(r'<墙 ([^>]*)/>',txt):
        a=dict(re.findall(r'(\S+?)="([^"]*)"',m.group(1)))
        try: x0,z0,x1,z1=map(int,a['区域'].split(','))
        except Exception: continue
        doors={tuple(map(int,d.split(','))) for d in a.get('门','').split(';') if d.count(',')==1}
        DOORS.update(doors)
        for x in range(x0,x1+1):
            for z in range(z0,z1+1):
                if (x in (x0,x1) or z in (z0,z1)) and (x,z) not in doors: B.add((x,z))
    for m in re.finditer(r'<放置 ([^>]*)/>',txt):
        a=dict(re.findall(r'(\S+?)="([^"]*)"',m.group(1)))
        if a.get('物品','').split('|')[0].startswith('Chunk') and '到' in a:
            B.add(tuple(map(int,a['到'].split(',')[:2])))
        if a.get('物品','').split('|')[0].startswith('Table2x2') and '到' in a:
            x,z=map(int,a['到'].split(',')[:2]); B|={(x,z),(x+1,z),(x,z+1),(x+1,z+1)}
    # 后面的 <清场>/<墙> 改动不细算：只当提醒
    _blockcache[setpath]=B; return B
def walls(sets):
    """几个布景按顺序跑完以后还剩的墙和门（后面的 <清场> 会拆掉前面的，2027-01-02 木岛）"""
    BL=set(); DO=set()
    for p in sets:
        b=blocked(p); d=_doorcache.get(p,set())
        try: cl=re.findall(r'<清场 (?![^>]*只清)[^>]*区域="(\d+),(\d+),(\d+),(\d+)"',open(os.path.join(os.path.dirname(__file__),'../../Mod/',p),encoding='utf-8').read())
        except Exception: cl=[]
        for m in cl:
            m=list(map(int,m)); keep=lambda c: not(m[0]<=c[0]<=m[2] and m[1]<=c[1]<=m[3])
            BL={c for c in BL if keep(c)}; DO={c for c in DO if keep(c)}
        BL|=b; DO|=d
    return BL,DO
def reach(a,b,wall,shut):
    """从 a 走到 b（四邻格）：返回 None=能到，否则说明卡在哪。"""
    if b in shut: return '目标格是关着的门'
    seen={a}; q=[a]
    while q:
        nq=[]
        for x,z in q:
            for n in ((x+1,z),(x-1,z),(x,z+1),(x,z-1)):
                if n in seen or n in wall or n in shut or not(0<=n[0]<250 and 0<=n[1]<250): continue
                if n==b: return None
                seen.add(n); nq.append(n)
        q=nq
    return None if a==b else '中间隔着墙或关着的门'
# 布景家具占格（2026-12-25 SH36：国王登场在火盆格上，游戏里“检查”才报出来）。自制道具的占格和能不能站从 Defs 读；原版的列在这里
_vsize={"Bed":(1,2),"DoubleBed":(2,2),"Bedroll":(1,2),"Table1x2c":(1,2),"Table2x2c":(2,2),"Table2x4c":(2,4),"Table3x3c":(3,3),
 "Dresser":(2,1),"Shelf":(2,1),"Bookcase":(2,1),"FueledStove":(3,1),"FueledSmithy":(3,1),"HandTailoringBench":(3,1),"TableButcher":(3,1),
 "Brewery":(3,1),"TableSculpting":(3,1),"Altar_Small":(2,1),"Altar_Medium":(3,2),"Harpsichord":(2,2),"Piano":(3,2),"SculptureLarge":(2,2),"SculptureGrand":(3,3)}
_vsolid=set(_vsize)-{"Bed","DoubleBed","Bedroll"}|{"Brazier","TorchLamp","Campfire","EndTable","ShelfSmall","Column","SculptureSmall","PlantPot","FermentingBarrel","Lectern"}
_md={}
for _fn in os.listdir(DEFS):
    if _fn.endswith('.xml'):
        for _d in ET.parse(DEFS+_fn).getroot():
            _n=_d.findtext('defName') or _d.get('Name')
            if _n: _md[_n]=_d
def mdget(n,key,depth=0):
    d=_md.get(n)
    if d is None or depth>10: return None
    return d.findtext(key) or mdget(d.get('ParentName'),key,depth+1)
def footprint(n):
    """(宽,深) 或 None（能站人/不占地）"""
    if n.startswith('MD_'):
        if mdget(n,'category')=='Item' or (mdget(n,'passability') or 'Standable')=='Standable' : return None
        m=re.findall(r'\d+',mdget(n,'size') or '1,1'); return int(m[0]),int(m[1])
    return _vsize.get(n,(1,1)) if n in _vsolid else None
def occ(x,z,size,rot):   # 同 GenAdj.OccupiedRect
    sx,sz=size
    if (sx,sz)==(1,1): return x,z,x,z
    if rot in ('东','西'): sx,sz=sz,sx
    if rot in ('东','南') and sz%2==0: z-=1
    if rot in ('南','西') and sx%2==0: x-=1
    x1,z1=x-(sx-1)//2,z-(sz-1)//2; return x1,z1,x1+sx-1,z1+sz-1
class NetRandom:
    """.NET 的 System.Random(种子)：和 Mod 里 <种植 种子=> 用的是同一串随机数，所以树长在哪一格能离线算出来。"""
    def __init__(s,seed):
        M=2147483647; A=[0]*56; mj=161803398-abs(seed); mj+=M*(mj<0); A[55]=mj; mk=1
        for i in range(1,55):
            ii=21*i%55; A[ii]=mk; mk=mj-mk; mk+=M*(mk<0); mj=A[ii]
        for _ in range(4):
            for i in range(1,56):
                A[i]-=A[1+(i+30)%55]; A[i]+=M*(A[i]<0)
        s.A=A; s.a=0; s.b=21
    def next(s):
        s.a=s.a%55+1; s.b=s.b%55+1; r=s.A[s.a]-s.A[s.b]
        if r==2147483647: r-=1
        if r<0: r+=2147483647
        s.A[s.a]=r; return r/2147483647
_furn={}
def furniture(sets):
    """按顺序跑一遍布景（后面的 <清场> 会拿掉前面的东西），返回 {格子: 物件名}"""
    if sets in _furn: return _furn[sets]
    F={}; PL={}   # PL：{格子: 植物}，照 SetDressing.Plant 的顺序种；树占着的格子站不了人（2027-01-01 SH105）
    for p in sets:
        try: root=ET.parse(os.path.join(os.path.dirname(__file__),'../../Mod/',p)).getroot()
        except Exception: continue
        for e in root:
            if e.tag=='清场' and '只清' not in e.attrib:
                m=[int(v) for v in re.findall(r'\d+',e.get('区域',''))]
                if len(m)==4:
                    if e.get('保留植物')!='是': PL={c:v for c,v in PL.items() if not(m[0]<=c[0]<=m[2] and m[1]<=c[1]<=m[3])}
                    gone={F[c][1] for c in F if m[0]<=c[0]<=m[2] and m[1]<=c[1]<=m[3]}
                    F={c:v for c,v in F.items() if v[1] not in gone}
            if e.tag=='种植':
                m=[int(v) for v in re.findall(r'\d+',e.get('区域',''))]
                if len(m)==4 and e.get('种子'):
                    R=NetRandom(int(e.get('种子'))); d=float(e.get('密度','0.3')); n=e.get('植物','').split('|')[0]
                    for z in range(min(m[1],m[3]),max(m[1],m[3])+1):
                        for x in range(min(m[0],m[2]),max(m[0],m[2])+1):
                            roll=R.next(); R.next()
                            if roll<d and (x,z) not in PL and (x,z) not in F: PL[(x,z)]=n
            if e.tag=='放置' and re.fullmatch(r'\d+,\d+',e.get('到','')):
                n=next((o for o in e.get('物品','').split('|') if not o.startswith('MD_') or o in _md),''); fp=footprint(n)
                if fp:
                    x,z=map(int,e.get('到').split(',')); r=occ(x,z,fp,e.get('面向','北')); k=(n,x,z)
                    for a in range(r[0],r[2]+1):
                        for b in range(r[1],r[3]+1): F[(a,b)]=(n,k)
    for c,n in PL.items():
        if n.startswith('Plant_Tree'): F.setdefault(c,(n,(n,)+c))
    _furn[sets]=F; return F
bad=0
shots=[]   # (排序键, 文件, 第一个镜头缩放, 最后一个镜头缩放)
def P(f,msg):
    global bad; bad+=1; print(os.path.basename(f),msg)
for f in sys.argv[1:]:
    try: root=ET.parse(f).getroot()
    except Exception as e: P(f,'XML 解析失败 '+str(e)); continue
    end=None; placed=set(); held={}; bub={}; cellDef={}
    # 头注可以写好几个“布景 Scripts/…xml”（底图 + 增量）：墙和门都并起来查；门只算这几个布景自己的
    _sets=re.findall(r'布景 (Scripts/\S+?\.xml)',open(f,encoding='utf-8').read())
    BL,DOORS=walls(_sets)
    zs=[num(e.get('缩放')) for e in root if e.tag=='镜头' and num(e.get('缩放')) is not None]
    m=re.search(r'SH(\d+)([a-z]?)',os.path.basename(f))
    if m and zs: shots.append(((int(m.group(1)),m.group(2)),f,zs[0],zs[-1],root.get('存档') or os.path.dirname(f)))
    for el in root:
        if el.tag=='结束': end=num(el.get('秒'))
    F=furniture(tuple(_sets)) if _sets else {}
    for _m in re.findall(r'<清场 秒="0" (?![^>]*只清)[^>]*区域="(\d+),(\d+),(\d+),(\d+)"',open(f,encoding='utf-8').read()):   # 剧本自己开场清掉的地方
        _m=list(map(int,_m)); F={c:v for c,v in F.items() if not(_m[0]<=c[0]<=_m[2] and _m[1]<=c[1]<=_m[3])}
    for el in root:
        c=el.get('到','')
        if el.tag in ('登场','走') and re.fullmatch(r'\d+,\d+',c): c=tuple(map(int,c.split(',')))
        elif el.tag=='群演':
            m=[int(v) for v in re.findall(r'\d+',el.get('区域',''))]
            if len(m)!=4: continue
            if m[:2]!=m[2:]:
                C=[(x,z) for x in range(m[0],m[2]+1) for z in range(m[1],m[3]+1)]; free=[q for q in C if q not in BL and q not in F and q not in DOORS]
                if len(free)<(num(el.get('数量')) or 1): P(f,f'群演 {el.get("组")} 区域={el.get("区域")}：要 {el.get("数量")} 人，能站的只有 {len(free)} 格（其余是墙、门、家具），人会少或卡在门里')
                continue
            c=(m[0],m[1])
        else: continue
        if c in F: P(f,f'{el.tag} {el.get("角色") or el.get("组")} 到={c[0]},{c[1]}：被布景里的 {F[c][0]}（{F[c][1][1]},{F[c][1][2]}）占着，站不了人')
    # 牲口（和骑着它的人）自己开不了门：剧本里没先写 <门 状态=开> 就过不去，会原地站住、后面的骡子穿过前面的人（2026-12-24 SH63）
    herd={}; opened=set()
    for el in sorted(root,key=lambda e:num(e.get('秒','0')) or 0):
        c=tuple(map(int,el.get('到').split(','))) if re.fullmatch(r'\d+,\d+',el.get('到') or '') else None
        if el.tag=='门' and c: (opened.add if el.get('状态')=='开' else opened.discard)(c)
        if el.tag=='群演' and el.get('动物'):
            r=re.findall(r'\d+',el.get('区域') or '')
            if len(r)==4: herd['组:'+el.get('组','')]=(int(r[0]),int(r[1]))
        if el.tag=='走' and el.get('角色') in herd and c:
            why=reach(herd[el.get('角色')],c,BL,DOORS-opened) if BL else None
            if c in DOORS: P(f,f'走 {el.get("角色")} 到={el.get("到")}：折点别放在门格上')
            if why: P(f,f'走 {el.get("角色")} 到={el.get("到")}（{el.get("秒")} 秒）：牲口走不过去，{why}；先写 <门 状态="开">')
            herd[el.get('角色')]=c
    for el in root:
        a=el.attrib; t=num(a.get('秒','0')) or 0
        if el.tag not in tags: P(f,'未知标签 '+el.tag); continue
        k=tags[el.tag]; ok=set(attrs.get(k,[]))|{'秒'}
        for x in a:
            if x not in ok: P(f,f'{el.tag} 不认识的属性 {x}')
        if end is not None and t>end+0.01: P(f,f'{el.tag} 秒={t} 在 结束 {end} 之后')
        if BL and el.tag in ('登场','走') and re.fullmatch(r'\d+,\d+',a.get('到','')) and tuple(map(int,a['到'].split(','))) in BL:
            P(f,f'{el.tag} 到={a["到"]}：布景里这格是墙、桌子或石块，站不了人')
        if BL and el.tag=='登场' and re.fullmatch(r'\d+,\d+',a.get('到','')) and tuple(map(int,a['到'].split(','))) in DOORS:
            P(f,f'登场 到={a["到"]}：这格是门，开场门还关着/正在开，人会被门压住；站门里或门外一格')
        if num(a.get('秒','0')) is None or (num(a.get('秒','0')) or 0)<0: P(f,f'{el.tag} 秒={a.get("秒")}：不能是负数')
        if el.tag=='粒子' and '用时' in a and '间隔' not in a: P(f,'粒子 写了 用时 就是持续粒子，要同时写 间隔；只冒一次就别写 用时')
        if el.tag=='换装' and '颜色' in a and not re.fullmatch(r'#[0-9A-Fa-f]{6}|[\d.]+,[\d.]+,[\d.]+',a['颜色']): P(f,f'换装 颜色={a["颜色"]}：写 #RRGGBB 或 0.1,0.1,0.1')
        for o in a.get('武器','').split('|'):
            if o.strip().startswith('MD_') and not weapon(o.strip()): P(f,f'{el.tag} 武器={o}：不是武器 def（没继承 BaseWeapon），一持械就报错')
        for key in ('物品','穿','脱','道具'):
            opts=[o.strip() for o in re.split(r'[|;，,]',a.get(key,''))]
            if opts[0].startswith('MD_') and not any(o in THINGS or not o.startswith('MD_') for o in opts):
                P(f,f'{el.tag} {key}={a[key]}：Mod 里没有这个物品（义肢要用物品版，例如 MD_Item_Gancho）')
        if '缩放' in a and el.tag=='镜头':
            z=a['缩放']
            if z not in ZOOMW and (num(z) is None or not 2.5<=num(z)<=80): P(f,f'镜头 缩放={z}：只能写 特写…鸟瞰 或 2.5–80')
        if el.tag=='镜头' and '天空' not in {e.tag for e in root}:   # 拍到地图外面 = 大片黑边（2027-01-01 SH110）：画面高 = 缩放×2，宽按 16:9 稍放宽；地图 250×250
            z=num(a.get('缩放','')); m=re.fullmatch(r'([\d.]+),([\d.]+)',a.get('对准',''))
            if z and m:
                x,y=float(m[1]),float(m[2]); w=z*1.85
                if x-w<0 or x+w>250 or y-z<0 or y+z>250: P(f,f'镜头 {t} 秒 对准={a["对准"]} 缩放={z:g}：拍到地图外面了（x {x-w:.0f}–{x+w:.0f}，z {y-z:.0f}–{y+z:.0f}），会有黑边；缩小或挪开')
        if el.tag=='动作' and a.get('类型') not in anims and a.get('类型')!='让路': P(f,f'动作 类型={a.get("类型")} 不认识')
        if '步态' in a and a['步态'] not in ('漫步','慢走','正常','跑'): P(f,f'{el.tag} 步态={a["步态"]}：只能是 漫步、慢走、正常、跑')
        if el.tag=='姿势' and a.get('类型') not in poses: P(f,f'姿势 类型={a.get("类型")} 不认识')
        if el.tag=='气泡':
            ty=a.get('类型'); who=a.get('角色'); d=num(a.get('用时','0')) or 0
            if ty and ty not in bubbles:
                if re.fullmatch(r'\w+',ty,re.A): print(os.path.basename(f),f'（提醒）气泡 类型={ty} 不在常用表里，需是 InteractionDef')
                else: P(f,f'气泡 类型={ty}：游戏里没有这种气泡，开不了拍（睡着的 Zzz 用 <粒子 类型="睡">）')
            bub[who]=(ty,t+d)
        if el.tag=='放置' and a.get('物品'):
            placed.add(a['物品']); cellDef[a.get('到')]=a['物品'].split('|')[0]
        if el.tag in ('种植','群演','云') and '密度' in a and not re.fullmatch(r'0?\.\d+|0|1|[01]\.0+',a['密度'].strip()):
            P(f,f'{el.tag} 密度={a["密度"]}：要写 0 到 1')
        if el.tag=='粒子' and a.get('类型')=='海鸥' and a.get('间隔')!='0.5':
            P(f,'粒子 海鸥 是桅顶站着的那只，间隔必须 0.5，不然会一闪一闪；天上飞的用道具 MD_Gaivota_Voo')
        if el.tag in ('上道具','移动道具') and a.get('到') in cellDef and cellDef[a['到']].startswith('MD_') and not layered(cellDef[a['到']]):
            P(f,f'{el.tag} 到={a["到"]}：那里放的 {cellDef[a["到"]]} 不是多层道具，挂不上人、也拉不动')
        for need in REQ.get(el.tag,()):   # 和游戏里“检查”同一张必填表：缺一样就开不了拍
            if not any(k in a for k in need.split('|')): P(f,f'{el.tag}（{t} 秒）缺少 {need}')
        if el.tag=='拿':
            it=a.get('物品')
            if a.get('从') in cellDef and it and cellDef[a['从']] not in it.split('|'):
                P(f,f'拿 {it} 从={a["从"]}：那一格放的是 {cellDef[a["从"]]}，拿不到那一件')
            if t>0.3 and it in placed and '从' not in a:
                print(os.path.basename(f),f'（提醒）拿 {it}（{t} 秒）：场上放着这件东西——人要先走到两格内（或写 从=格子），拿起的才是那一件')
            held[a.get('角色')]=it
# 2026-12-19 Arend：相邻镜头景别要么同一机位，要么拉开很大（主机位+特写）；差一点又不一样最跳
shots.sort()
for (k0,f0,_,z0,s0),(k1,f1,z1,_,s1) in zip(shots,shots[1:]):
    if k1[0]-k0[0]>1 or s0!=s1: continue   # 只比同一场（同一存档/同一场次）里接着的两镜
    r=max(z0,z1)/min(z0,z1)
    if 1.05<r<1.8: print(os.path.basename(f1),f'（提醒）和上一镜 {os.path.basename(f0)[:16]} 景别太近（缩放 {z0:g}→{z1:g}）：同机位就写一样，换机位至少差 1.8 倍（不需要环境就推近）')
print('问题',bad)
sys.exit(1 if bad else 0)
