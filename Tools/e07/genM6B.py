# C 批：M6_Ilha_1725。SH01–02 冷开场。
from base import *
TRAB=tpl('木岛工人','挖土工'); PADRE=card('主礼神父','安多尼·特谢依拉神父'); ACOL='咏礼司铎'
NOTE='布景 Scripts/EP07/布景_M6_E07_1725.xml。小教堂 MD_Capela_Movel 100,168（占 x97–103 z166–170，朝南）；绞盘 93,167；人群 x88–112 z150–164。'
def missa(open_='关'):
    """弥撒开场：三百五十人一人一格、神父和助祭在里面、四个绞盘工站四角。"""
    o=f'  <道具 秒="0" 到="{CAPELA}" 复位="是" 状态="开合={open_}"/>\n  <道具 秒="0" 到="{SARILHO}" 复位="是" 状态="轮=停"/>\n  <道具 秒="0" 到="{SARILHO}" 层="轮停" 角度="45"/>\n'
    o+=crowd('前排',TRAB,'94,164,106,164',12,'北',7001)+crowd('工人',TRAB,'88,150,112,164',338,'北',7002,' 空出="94,164,106,164"')
    o+='  <动作 秒="0" 角色="组:工人" 类型="微动"/>\n'
    for i,c in enumerate(('92,166','94,166','92,168','94,168')): o+=crowd(f'绞盘工{i+1}',TRAB,f'{c},{c}',1,'北' if i<2 else '南',7010+i)
    o+=on(PADRE,ALTAR,'南',hide=True)+crowd('助祭',ACOL,'98,167,98,167',1,'南',7020)+crowd('助祭二',ACOL,'102,167,102,167',1,'南',7021)
    o+='  <放置 秒="0" 物品="MD_Luz_Vela" 到="99,168" 临时="是"/>\n  <放置 秒="0" 物品="MD_Luz_Vela" 到="101,168" 临时="是"/>\n'
    return o
def turn(t0,d):
    """墙升 d 秒：四个人推着绞盘走半圈（正好走到对角那一格），墙跟着一格一格上。"""
    o=f'  <道具 秒="{t0:.2f}" 到="{SARILHO}" 状态="轮=转"/>\n'
    o+=''.join(f'  <绕 秒="{t0:.2f}" 角色="组:绞盘工{i}" 目标="{SARILHO}" 半径="1.41" 周期="{2*d:.2f}" 方向="逆"/>\n' for i in (1,2,3,4))
    o+=f'  <道具 秒="{t0+0.15:.2f}" 到="{CAPELA}" 状态="开合=开" 用时="{d-0.15:.2f}" 缓动="棘轮"/>\n'
    o+=''.join(f'  <绕 秒="{t0+d:.2f}" 角色="组:绞盘工{i}" 停="是"/>\n' for i in (1,2,3,4))+f'  <道具 秒="{t0+d:.2f}" 到="{SARILHO}" 状态="轮=停"/>\n'
    return o
def sh01_02():
    s=t('N002','sobe'); ah=t('N003','Ah'); dt=t('N003','dentro')
    o=missa()+cam(0,'100,164',8.5)
    o+=note(f'sobe（{s:.1f}）：绞盘转，正面墙往上收成房檐，两侧墙往外分开；镜头同时开始慢推')+turn(s,5.0)
    o+=cam(s,'100,166.6',4.5,T.len-0.6-s)+note(f'===== SH02（{T.at("SH02"):.1f}）：祭台、神父、两根蜡烛 =====')
    o+=note('Ah：前排一起抬头，头上冒 !')+act(ah-0.15,'组:前排','抬头')+say(ah-0.05,'组:前排',1.6,'!')
    return o

# ---------------------------------------------------------------- 第二批：SH64–68、SH70–87
from genM6A import one, put, prop, mv, WK, MES, JP
FR='弗朗西斯科·马尔克斯'; JR='若阿金·达·罗查'; MM='曼努埃尔·米里奥'; JA='若昂·安内斯'; JM='坏天气儒利安'; DONO='酒馆老板'
SEAT={FR:156,JP:157,JR:158,MM:159,JA:160,JM:161,L:162}; SIX=[FR,JP,JR,MM,JA,JM]
SETB='布景 Scripts/EP04/布景_M6_维拉山_1713.xml 布景 Scripts/EP06/布景_M6_1724_工地.xml 布景 Scripts/EP07/布景_M6_E07_木岛.xml 布景 Scripts/EP07/布景_M6_E07_1725.xml'
PNOTE=SETB+'。弥撒广场同 SH01–02；人群两侧用 MD_Multidao 人海贴图补满。'
TNOTE=SETB+'。酒馆 x152–167 z151–158，门 154,151；长桌 x156–163 z154–155；北侧凳子 z156 从西到东：弗朗西斯科 156、小个子若泽 157、若阿金 158、曼努埃尔 159、若昂 160、儒利安 161、巴尔塔萨 162，163 空着。'
def sip(t_,w,d=1.3): return act(t_,w,'吃',d)
def sh64_65():
    at=T.at('SH65'); pa,me,pr,av=t('N071','paraíso'),t('N071','meio'),t('N071','prejuízo'),t('N071','Atrás')
    o=missa().replace(' 空出="94,164,106,164"',' 空出="94,164,106,164;93,157,107,157;89,150,111,151"').replace('数量="338"','数量="270"')
    o+=crowd('中排',TRAB,'93,157,107,157',15,'北',7030)
    o+=note('人海：真人两侧各铺四列贴图，只在大远景里看得见')+''.join(put('MD_Multidao',f'{x},{z}') for x in (70,74,78,82,117,121,125,129) for z in (147,151,155,159,163))
    o+=note('最后一排：两个躺着睡，一个吃洋葱，其余一脸安详')
    for i,(x,d) in enumerate(((97,'东'),(103,'西'))): o+=one(f'睡{i+1}',TRAB,f'{x},150','南',7040+i)+pose(0,f'组:睡{i+1}','躺',f' 头向="{d}"')+f'  <粒子 秒="0.5" 角色="组:睡{i+1}" 类型="睡" 间隔="1.6" 用时="{T.len+1:.1f}"/>\n'
    o+=one('吃洋葱',TRAB,'100,150','北',7043)+'  <拿 秒="0" 角色="组:吃洋葱" 物品="MD_Cebola"/>\n'+act(av-1.0,'组:吃洋葱','吃',T.len+1-av)
    for i,x in enumerate((91,93,95,105,107,109)): o+=one(f'后排{i+1}',TRAB,f'{x},150','北',7044+i)
    o+=turn(1.0,5.0)+cam(0,'115,160',60)+cam(0.5,'100,162.5',8.5,at+0.6)
    o+=note(f'===== SH65（{at:.1f}）：声音从前往后传，镜头往后退 =====')+say(nstart('N071'),PADRE,pa-nstart('N071')-0.2)+say(pa,'组:前排',2.2,'微笑')
    o+=cam(pa+0.3,'100,157',8.5,me-pa+0.4)+note('中间：听成了“赔光”，互相看')+face(pr-0.5,'组:中排','东')+say(pr-0.2,'组:中排',1.8,'?')+cam(pr+0.5,'100,151.5',8.5,av-pr+0.2)
    o+=''.join(say(av+0.4+0.25*i,f'组:后排{i+1}',2.6,'微笑') for i in (1,4))
    return o
def sh66():
    ou,se=t('N072','outros'),t('N072','sebe'); v=1.5
    o=note('左边的篱笆（黑莓丛一排），右边两个人掷铁圈')+''.join(put('MD_Silva_b',f'{x},{145}') for x in (78,80,82,84,86))+put('MD_Estaca_Malha','97,146')
    for i,c in enumerate(('104,146','104,147')): o+=one(f'掷{i+1}',TRAB,c,'西',7050+i)+f'  <拿 秒="0" 角色="组:掷{i+1}" 物品="MD_Malha"/>\n'
    for i,c in enumerate(('99,149','101,149','98,143','101,142','103,143')): o+=one(f'看{i+1}',TRAB,c,'南' if i<2 else '北',7055+i)
    for i,(k,to) in enumerate(((0.9,'98,146'),(2.6,'97,146'))): o+=act(k,f'组:掷{i+1}','伸手',0.6,'西')+f'  <扔 秒="{k+0.15:.2f}" 角色="组:掷{i+1}" 物品="MD_Malha" 到="{to}" 用时="0.8" 留下="是"/>\n  <收起 秒="{k+0.15:.2f}" 角色="组:掷{i+1}"/>\n'
    o+='  <气泡 秒="3.5" 角色="组:掷2" 类型="笑" 用时="1.6"/>\n'
    o+=crowd('散场',TRAB,'88,152,112,158',26,'南',7060,' 间距="2"')+f'  <走 秒="0" 角色="组:散场" 偏移="0,-22" 速度="1.5"/>\n'
    H='88,148'; k=se-0.9
    o+=cam(0,'99,147',16)+cam(ou-1.0,'83.5,146',8.5,2.6)
    o+=note(f'sebe（{se:.1f}）：篱笆后面飞出一顶草帽，落在旁边，然后没有动静')+put('MD_Chapeu_Solto',H)+mv(0,H,'81,145.4','瞬移="是"')+prop(0,H,'缩放="0.8"')
    o+=mv(k,H,'78.6,148.6','用时="0.55" 缓动="停"')+mv(k+0.55,H,'76.2,145.6','用时="0.6" 缓动="起步"')+prop(k,H,'自转="360" 用时="1.15"')+f'  <粒子 秒="{k+1.15:.2f}" 到="76,145" 类型="尘" 数量="1" 大小="0.6"/>\n'
    o+=note('一个修士走过来，停一下，绕路')+f'  <群演 秒="0" 组="修士" 模板="方济各会修士" 数量="1" 区域="93,143,93,143" 面向="西" 种子="7070"/>\n'
    a=k+1.3; d=dist('93,143','86,143')/v; o+=walk(a-d,'组:修士','86,143',v)+say(a+0.1,'组:修士',1.5,'…')+face(a+0.1,'组:修士','北')+walk(a+1.5,'组:修士','83,138',v)
    return o
def cups(who=(FR,JP,JR,MM,JA,JM)):
    return '  <清场 秒="0" 区域="153,153,164,155" 只清="MD_Pucaro"/>\n'+''.join(f'  <拿 秒="0" 角色="{w}" 物品="MD_Pucaro"/>\n' for w in who)
def taberna(hold=SIX,bal=True,vela=False,owner='165,153'):
    o=''.join(on(w,f'{SEAT[w]},156','南',True) for w in SIX)
    if bal: o+=on(L,'162,156','南',True,hand='无')
    o+=cups(hold)+crowd('酒客西',WK,'153,152,153,156',5,'东',7400)+crowd('酒客南',WK,'157,150,165,150',6,'北',7401)+put('MD_Tonel','160,157')+put('MD_Tigela_Vazia','162,155')+put('MD_Tigela_Vazia','161,155')
    o+=act(0,'组:酒客西','微动')
    if owner: o+=on(DONO,owner,'北')
    if vela: o+=put('MD_Vela_Mesa','156,154')+put('MD_Vela_Mesa','160,154')+put('MD_Vela_Mesa','163,154')
    return o
def sh67_68():
    b=T.at('SH68'); pg,om,po,ho=t('N074','Pega'),t('N074','ombro'),t('N074','pousa'),t('N074','hoje'); v=1.9
    o=taberna(bal=False,owner='161,153').replace(put('MD_Tigela_Vazia','162,155'),'').replace(put('MD_Tigela_Vazia','161,155'),'')+put('MD_Pucaro','162,155')+on(L,'154,150','北',hand='无')
    w,a=walkpath(L,['154,150','154,152','163,152','164,153','164,157','162,157','162,156'],0.3,v); o+='  <门 秒="0" 到="154,151" 状态="开"/>\n'+w+pose(a+0.2,L,'坐',' 面向="南"')
    o+=''.join(act(1.5+1.1*i,x,'点一下头') for i,x in enumerate((JP,MM,JM)))+''.join(sip(k,x) for k,x in ((0.8,FR),(3.2,JR),(5.6,JA),(8.0,FR)))
    o+=cam(0,'157,153.5',16)+cam(1.2,'160,154.5',8.5,a-1.4)+note('老板给他倒酒')+act(a-0.6,DONO,'伸手',1.4,'北')
    o+=note(f'===== SH68（{b:.1f}）：端起来，停住，又放下 =====')+cam(max(a+0.2,b-1.0),'162,155.8',2.5,2.0)
    o+=act(pg-0.2,L,'拿起',0.8,'南')+f'  <拿 秒="{pg+0.2:.2f}" 角色="{L}" 物品="MD_Pucaro" 从="162,155"/>\n'+act(pg+0.9,L,'抬头')+face(om,L,'东')+act(om+0.1,L,'低头')+face(po-0.2,L,'南')+act(po-0.1,L,'放',0.7,'南')+f'  <放下 秒="{po+0.3:.2f}" 角色="{L}" 到="162,155"/>\n'
    k=ho-0.4; o+=note('儒利安看见了，把他的陶罐默默挪到自己面前')+act(po+0.5,JM,'停止')+face(po+0.6,JM,'东')+act(k,JM,'伸手',0.7,'东')+f'  <收起 秒="{k-0.1:.2f}" 角色="{JM}"/>\n'+f'  <拿 秒="{k+0.3:.2f}" 角色="{JM}" 物品="MD_Pucaro" 从="162,155"/>\n'+face(k+0.9,JM,'南')+act(k+1.0,JM,'放',0.6,'南')+f'  <放下 秒="{k+1.3:.2f}" 角色="{JM}" 到="161,155"/>\n'
    return o
def sh70_77():
    o=taberna([JP,JR,MM,JA],owner='157,152')
    c=t('N076','conta'); s=[T.at(f'SH{i}') for i in range(71,78)]
    o+=cam(0,'159.5,155.3',8.5)+note('七个人各喝各的；conta quem é 处一起抬头')+''.join(sip(k,w) for k,w in ((0.5,JP),(1.4,MM),(1.7,JA),(0.2,JR)))+act(1.0,FR,'低头')+act(0.5,JM,'刮',2.2,'南')+act(0.6,L,'低头')
    for w in SIX+[L]: o+=act(c,w,'抬头')+act(c+1.9,w,'停止')
    N=['N077','N078','N079','N080','N081','N082','N083']; ws=SIX+[L]
    for w,n,k in zip(ws,N,s):
        o+=note(f'===== {"SH%d"%(71+ws.index(w))}（{k:.1f}）：{w.split("-")[0]} =====')+cam(k-0.9,f'{SEAT[w]},155.7',2.5,1.5)+cam(k+4,f'{SEAT[w]}.25,155.8',2.5,nend(n)-k-5.2)
        e=nend(n)
        if w==JP: e=t('N078','Gosto')-0.3
        o+=say(nstart(n),w,e-nstart(n))
    # 弗朗西斯科：铜钱一枚一枚推给老板，只剩一枚
    g=t('N077','Ganho'); ov=t('N077','Os'); ps=[(155.75,155.25),(156.0,155.35),(156.25,155.25),(155.85,155.0),(156.15,155.05),(156.0,154.8)]
    for i,(x,z) in enumerate(ps):
        h=f'{155+i},153'; o+=put('MD_Moeda_Solta',h)+mv(0,h,f'{x},{z}','瞬移="是"')
        if i<5: k=g+0.2+i*(ov+1.2-g)/5; o+=mv(k,h,f'{156.9+0.16*(i%3):.2f},{154.2+0.14*(i//3):.2f}','用时="0.45" 缓动="停"')+(act(k-0.15,FR,'伸手',0.5,'南') if i%2==0 else '')
    o+=act(t('N077','grávida')+0.1,FR,'耸肩',0.9)+act(t('N077','bebi')+0.2,FR,'低头')+act(s[1]+0.8,FR,'停止')
    # 小个子若泽
    o+=act(t('N078','pai')-0.2,JP,'摇头',2.0)+act(t('N078','corcunda')-0.3,JP,'驼背',1.2)+say(t('N078','Gosto'),JP,nend('N078')-t('N078','Gosto')+0.4,'微笑')
    # 若阿金：四个小酒杯排成一排，再一个一个倒扣
    q,ne=t('N079','quatro'),t('N079','Nenhum')
    for i in range(4):
        h=f'{157+i},154'; x=157.4+0.4*i; o+=put('MD_Copinho',h)+mv(0,h,f'{158.0+0.02*i:.2f},{155.45-0.03*i:.2f}','瞬移="是"')+mv(q-0.9+0.42*i,h,f'{x:.2f},154.75','用时="0.35" 缓动="停"')+prop(ne+0.1+0.62*i,h,'倾斜="180" 用时="0.3"')
    o+=act(q-1.0,JR,'摆弄',1.9,'南')+act(ne,JR,'摆弄',2.5,'南')+act(t('N079','Se',3)+0.1 if 0 else nend('N079')-1.6,JR,'低头')+sip(nend('N079')+0.2,JR,1.3)
    # 曼努埃尔：说到“拳头”往桌上一砸，杯子一跳
    m=t('N080','murros'); o+=put('MD_Copinho','162,153')+mv(0,'162,153','159.35,155.1','瞬移="是"')+act(m-0.25,MM,'锤',0.5,'南')+prop(m,'162,153','抖="0.08" 用时="0.3"')+act(t('N080','cara')-0.3,MM,'低头')+act(nend('N080')+0.3,MM,'停止')
    # 若昂：拍拍身后的桶；最后转过身去
    d=t('N081','Deus'); ca=t('N081','cara'); o+=face(d-1.3,JA,'北')+act(d-0.8,JA,'伸手',0.5,'北')+act(d+0.2,JA,'伸手',0.5,'北')+face(d+1.6,JA,'南')+act(t('N081','Sonho'),JA,'叹气',1.5)+face(ca-1.0,JA,'北')+face(s[5]+2.5,JA,'南')
    # 儒利安：边说边刮空碗
    j=s[5]; o+=''.join(act(k,JM,'刮',1.6,'南') for k in (j+1.0,j+4.0,j+7.2))+act(t('N082','ainda')-0.1,JM,'耸肩',0.9)
    # 巴尔塔萨：对着空碗；说到太阳抬头，立刻低下
    so=t('N083','sol'); o+=act(s[6]+0.5,L,'低头')+act(t('N083','mão')-0.5,L,'停止')+face(t('N083','mão')-0.3,L,'东')+face(t('N083','uma',3)-0.3,L,'南')+act(so-0.1,L,'抬头')+act(so+1.05,L,'低头')
    for k,w in ((s[1]+3,MM),(s[1]+7,JR),(s[2]+4,JP),(s[2]+11,MM),(s[3]+3,JA),(s[3]+9,JR),(s[4]+4,MM),(s[5]+10.5,JP)): o+=sip(k,w)
    return o
def sh78():
    o=taberna(SIX,owner='157,152')+crowd('邻桌',WK,'154,153,154,154',2,'西',7410)+cam(0,'159.5,155.3',8.5)
    o+=act(0,L,'低头')+''.join(act(0,w,'吃',0.5) for w in SIX)+note('六个人一起停住，转头看他')
    for i,w in enumerate(SIX): o+=act(0.5+0.06*i,w,'停止')+face(0.6+0.08*i,w,'东')
    return o+face(1.2,'组:邻桌','东')+act(2.4,L,'停止')
def sh79_82():
    b,c,d=T.at('SH80'),T.at('SH81'),T.at('SH82'); o=taberna(SIX,owner=None)+put('MD_Luz_Janela','163,156')+''.join(face(0,w,'东') for w in SIX)
    su,qu,ja=t('N085','Subi'),t('N085','Que'),t('N085','Já')
    o+=cam(0,'160.3,155.7',4.5)+say(nstart('N085'),MM,su-nstart('N085')-0.2)+cam(su-0.5,'162,155.7',4.5,1.6)+say(su,L,qu-su-0.2)+cam(qu-0.3,'161,155.7',4.5,1.2)+say(qu,JM,ja-qu-0.2)+cam(ja-0.1,'162,155.7',4.5,1.4)+say(ja,L,nend('N085')-ja)+act(ja+1.0,L,'低头')
    ou,eu,pa,de=t('N086','Ou'),t('N086','Eu'),t('N086','para'),t('N086','Deus')
    o+=note(f'===== SH80（{b:.1f}） =====')+cam(b-0.2,'160,155.7',4.5,2.0)+say(nstart('N086'),MM,ou-nstart('N086')-0.2)+cam(ou-0.3,'159.3,155.7',4.5,1.5)+say(ou,JP,eu-ou-0.2)+act(ou-0.6,L,'停止')
    o+=cam(eu-0.5,'162,155.7',4.5,1.8)+act(eu-0.1,L,'摇头',1.2)+say(eu,L,pa-eu-0.5)+note('回头看一眼邻桌，再坐直')+face(pa-0.3,L,'西')+face(pa+0.9,L,'南')+cam(pa+0.9,'162,155.8',2.5,max(0.8,de-pa-0.9))+act(pa+1.3,L,'抬头')+act(de+1.6,L,'停止')
    e1=t('N087','esquerda'); o+=note(f'===== SH81（{c:.1f}） =====')+say(nstart('N087'),L,nend('N087')-nstart('N087'))+cam(c+0.2,'161.3,155.7',4.5,c and (d-c-1.2))+face(e1+0.3,L,'东')+act(e1+0.5,L,'低头')+act(e1+2.6,L,'停止')+face(e1+2.9,L,'南')
    o+=note(f'===== SH82（{d:.1f}）：镜头从他身上往左手边移，停在空凳子上 =====')+say(nstart('N088'),L,nend('N088')-nstart('N088')-1.2)+cam(d-0.2,'162,155.9',2.5,1.8)+cam(t('N088','minha')-0.2,'165.2,156.2',2.5,nend('N088')-t('N088','minha')+0.2)+act(nend('N088')-1.0,L,'低头')
    for w in SIX: o+=face(d-0.5+0.1*SIX.index(w),w,'南')
    return o
def sh83():
    ds,so,ca=t('N089','Deus',2),t('N089','Só'),t('N089','calado'); o=taberna([JP,JR,MM],owner=None)+put('MD_Luz_Janela','163,156')+cam(0,'159.5,155.3',8.5)+cam(ds+1.0,'159.8,155.3',8.5,6)
    nd=t('N089','Não'); o+=say(nstart('N089'),MM,nd-nstart('N089')-0.2)+''.join(act(0.1,w,'低头') for w in (FR,JP,JR,JM,L))
    return o+note('若昂从桶里抬起头，看看大家，又低下去')+face(0,JA,'北')+act(0.1,JA,'低头')+act(so-0.2,JA,'停止')+face(so,JA,'南')+act(so+0.3,JA,'环顾',1.6)+face(ca+0.2,JA,'北')+act(ca+0.4,JA,'低头')
def sh84():
    d=SH['SH84']['dur']; import random; R=random.Random(7500); o=''
    spots=[(x,z) for z in (128,114) for x in range(142,196,6)]+[(x,137) for x in range(170,196,6)]+[(138,z) for z in range(104,156,7)]+[(x,120+0) for x in ()]+[(154,150),(160,150),(166,150)]
    for i,(x,z) in enumerate(spots):
        n=2+i%2; cs=[(x,z,'东'),(x+1,z,'西'),(x,z+1,'南')][:n]
        for j,(a,b,f) in enumerate(cs): o+=one(f'堆{i+1}_{j+1}',WK,f'{a},{b}',f,7500+i*3+j)
        o+=say(0.3+R.random()*3,f'组:堆{i+1}_1',5+R.random()*3)+say(9.5+R.random()*2,f'组:堆{i+1}_2',5+R.random()*2)
    o+=crowd('广场',TRAB,'90,150,110,158',40,'北',7600,' 间距="2"')+'  <气泡 秒="4" 角色="组:广场" 类型="祈祷" 用时="5"/>\n'
    lamps=[(x,z) for z in (130,116) for x in range(146,194,12)]+[(139,110),(139,126),(139,142),(172,136),(184,136),(152,150),(168,150)]
    o+=note('灯火一处处亮起来')
    for i,(x,z) in enumerate(lamps): o+=put('TorchLamp',f'{x},{z}')+f'  <灯 秒="0" 到="{x},{z}" 状态="关"/>\n  <灯 秒="{4+i*0.55:.2f}" 到="{x},{z}" 状态="开" 渐变="1"/>\n'
    o+=f'  <时刻 秒="0.5" 小时="19" 用时="{d-3:.1f}"/>\n'
    return o+cam(0,'160,155',8.5)+cam(0.6,'135,138',60,d-3)
def sh85_87():
    b,c=T.at('SH86'),T.at('SH87'); e=t('N091','É',3); q=t('N091','Querem'); du=t('N092','Duzentas'); v=1.7
    o=taberna([JP,JR,MM,JA],vela=True,owner='165,153')+on(MES,'150,150','东')+f'  <拿 秒="0" 角色="{MES}" 物品="MD_Papel"/>\n  <门 秒="0" 到="154,151" 状态="开"/>\n'
    w,a=walkpath(MES,['150,150','154,150','154,152'],0.3,2.2); o+=cam(0,'157,153.5',16)+w+cam(1.0,'157,154',8.5,e-0.2)
    o+=face(a+0.1,MES,'东')+''.join(act(a+0.05*i,x,'停止')+face(a+0.2+0.08*i,x,'西') for i,x in enumerate(SIX+[L]))+''.join(sip(k,x) for k,x in ((0.4,JR),(0.7,JA)))
    o+=say(max(a+0.3,e),MES,nend('N091')-max(a+0.3,e))+note(f'===== SH86（{b:.1f}）：两百对牛 =====')+cam(b-1.0,'157,155.8',2.5,1.4)+act(b-0.2,JP,'抬头')+say(b+0.1,JP,du-b-0.2,'微笑')+say(du,JP,nend('N092')-du+0.2)
    po,en=t('N093','Por',2),t('N093','Então'); o+=note(f'===== SH87（{c:.1f}） =====')+act(c-0.5,JP,'停止')+cam(c-0.6,'156,155.8',2.5,1.2)+say(nstart('N093'),FR,po-nstart('N093')-0.2)+say(po,MES,en-po-0.2)+say(en,FR,nend('N093')-en-0.9)
    h='157,153'; k=nend('N093')-0.7; o+=put('MD_Moeda','156,155')+say(nend('N093')-0.7,FR,4.2,'微笑')+face(k,FR,'南')+act(k+0.1,FR,'拿起',0.7,'南')+f'  <拿 秒="{k+0.5:.2f}" 角色="{FR}" 物品="MD_Moeda" 从="156,155"/>\n  <收起 秒="{k+1.3:.2f}" 角色="{FR}"/>\n'
    return o
if __name__=='__main__':
    with take('SH01','SH02') as T:
        print(W('SH01','墙升起来',M6B,10,sh01_02(),notes=NOTE,season='春',idle=FREEZE))
    K=dict(season='春',idle=FREEZE)
    with take('SH64','SH65') as T: print(W('SH64','两万人听布道',M6B,10,sh64_65(),notes=PNOTE,**K))
    print(W('SH66','弥撒之后',M6B,12,sh66(),notes=PNOTE,**K))
    with take('SH67','SH68') as T: print(W('SH67','端起来又放下',M6B,15,sh67_68(),notes=TNOTE,**K))
    with take(*[f'SH{i}' for i in range(70,78)]) as T: print(W('SH70','七个人',M6B,15.5,sh70_77(),notes=TNOTE,**K))
    print(W('SH78','都停住了',M6B,15.5,sh78(),notes=TNOTE,**K))
    with take('SH79','SH80','SH81','SH82') as T: print(W('SH79','上帝没有左手',M6B,16,sh79_82(),notes=TNOTE,**K))
    print(W('SH83','另一个上帝',M6B,16,sh83(),notes=TNOTE,**K))
    print(W('SH84','两万人的低语',M6B,17,sh84(),notes=SETB+'。'+NOTE,**K))
    with take('SH85','SH86','SH87') as T: print(W('SH85','去搬一块石头',M6B,19.3,sh85_87(),notes=TNOTE,**K))
