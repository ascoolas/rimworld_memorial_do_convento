# F 批：M1_王宫_E06（直接读）。SH58–63：账本和码头。
from base import *
from genM6A import put, prop, mv, one, animal
K_='若昂五世'; G='簿记官'
SETS='布景 Scripts/EP01/布景_M1_王宫.xml 布景 Scripts/EP02/布景_M1_v3.2_增量.xml 布景 Scripts/EP05/布景_M1_E05_圣体节.xml 布景 Scripts/EP06/布景_M1_E06.xml'
NOTE=SETS+'。直接读第六集的 M1_王宫_E06。'
def hold(w,item,t_=0): return f'  <拿 秒="{t_:.2f}" 角色="{w}" 物品="{item}"/>\n'
def sh58():
    de=t('N064','Demora'); d=SH['SH58']['dur']
    o=on(K_,'117,165','南',True)+on(G,'117,161','北')+hold(G,'MD_Livro_Razao')+act(0.3,G,'读',d+1)+cam(0,'117,161',16)+cam(0.6,'117,162',8.5,d)
    o+=note('账本多得过分：王座两边各堆两排')+''.join(put('MD_Livro_Razao_Pilha',f'{x},{z}') for x in (112,113,121,122) for z in range(159,166))+''.join(put('MD_Livro_Razao_Pilha',f'{x},{z}') for x in (111,123) for z in (159,160,161,163))
    for i,(a,b) in enumerate((('115,153','114,158'),('116,151','113,158'),('118,151','121,158'),('119,153','120,158'))): g=f'侍从{i+1}'; o+=one(g,'宫廷侍从',a,'北',8000+i)+hold('组:'+g,'MD_Livro_Razao')+walk(0.3+0.1*i,'组:'+g,b,1.5,' 面向="北"')+act(0.5+dist(a,b)/1.5+0.1*i,'组:'+g,'放',0.8,'北')
    return o+note('国王打哈欠')+say(nstart('N064'),G,nend('N064')-nstart('N064'))+act(de-0.2,K_,'后仰',0.9)+act(de+0.8,K_,'叹气',1.3)
V=1.6; Z=31
def sh59_60():
    b=T.at('SH60'); ge=t('N065','gente'); ou=t('N066','ouro'); di=t('N066','distração'); E=T.len+4
    o='  <清场 秒="0" 区域="15,31,96,31" 保留植物="是" 保留屋顶="是"/>\n'+put('MD_Navio','91,20',' 面向="东"')
    o+=note('一条队伍，同一步速、同一间距：货物、人、货物。镜头不加快、不停留')
    A=['Cloth','MD_Caixa_Cha','Cloth','MD_Caixa_Joias','MD_Saco_Especiaria','MD_Saco_Especiaria','Gold','Gold','ElephantTusk','ElephantTusk']
    B_=['MD_Barril_Acucar','MD_Saco_Fechado','Jade','MD_Caixa_Ouro','MD_Caixa_Ouro','MD_Caixa_Ouro','MD_Caixa_Ouro','MD_Caixa_Ouro','MD_Caixa_Ouro']
    x=int(round(75-V*ge))+2*len(A); box=[]
    for i,it in enumerate(A): g=f'搬{i+1}'; o+=one(g,'搬运工',f'{x},{Z}','东',8010+i)+hold('组:'+g,it)+f'  <走 秒="0" 角色="组:{g}" 偏移="{int(V*E)+2},0" 速度="{V}"/>\n'; x-=2
    for i in range(8): g=f'被贩{i+1}'; o+=one(g,'被贩运的非洲人',f'{x},{Z}','东',8030+i)+f'  <走 秒="0" 角色="组:{g}" 偏移="{int(V*E)+2},0" 速度="{V}"/>\n'; x-=2
    o+='  <锁链 秒="0" 角色="'+'|'.join(f'组:被贩{i}' for i in range(1,9))+'"/>\n'
    for i,it in enumerate(B_):
        g=f'搬{i+11}'; o+=one(g,'搬运工',f'{x},{Z}','东',8040+i)+hold('组:'+g,it)+f'  <走 秒="0" 角色="组:{g}" 偏移="{int(V*E)+2},0" 速度="{V}"/>\n'
        if it=='MD_Caixa_Ouro': box.append((75-x)/V)
        x-=2
    o+=on(G,'66,33','南')+hold(G,'MD_Livro_Razao')+note('簿记官站在画边，头也不抬，一样一个勾')+act(0.1,G,'写字',E)
    o+=cam(0,'75,31.5',8.5)+cam(b-0.5,'77,31.5',8.5,7)
    o+=note('收税官坐在水边桌子后，每过一箱金子伸一次手')+put('Table1x2c','75,33',' 面向="东" 材料="WoodLog"')+put('Stool','75,34',' 材料="WoodLog"')+one('收税官','宫廷贵族','75,34','南',8060)+pose(0,'组:收税官','坐',' 面向="南"')
    for i,k in enumerate(box):
        if k<T.len+1 and abs(k-di)>1.0: o+=act(k-0.3,'组:收税官','伸手',0.8,'南')
        if k<T.len+1: h=f'{77+i},34'; o+=put('MD_Moeda_Solta',h)+mv(0,h,f'{74.9+0.14*i:.2f},31.6','瞬移="是"')+prop(0,h,'透明="0"')+prop(k,h,'透明="1"')+mv(k,h,f'{74.8+0.2*(i%3):.2f},{33.0+0.12*(i//3):.2f}','用时="0.35" 缓动="停"')
    return o+note(f'distração（{di:.1f}）：他朝河水也伸了一次手')+act(di-0.1,'组:收税官','伸手',1.0,'南')+say(di+0.1,'组:收税官',1.2,'…')
def sh61():
    ho,ch,di,de=t('N067','hoje'),t('N067','chega'),t('N067','dinheiro'),t('N067','dele')
    o=on(K_,'117,165','南',True)+on(G,'118,163','西')+hold(G,'MD_Livro_Razao')+cam(0,'117,164.8',2.5)+act(0.1,K_,'低头')+say(0.4,K_,ho-0.5,'…')+note('换一个姿势再想')+face(ho-0.1,K_,'西')+act(ho+0.1,K_,'驼背',ch-ho-0.2)
    return o+note('突然坐直')+face(ch+0.3,K_,'南')+act(ch+0.4,K_,'抬头')+say(ch+0.4,K_,1.2,'!')+say(di-0.6,K_,nend('N067')-di+0.6)+face(de,G,'北')+say(de+0.2,G,1.8,'十字')
def sh62_63():
    b=T.at('SH63'); pe,re_=t('N068','pedra'),t('N068','rendas'); cp=t('N069','copo'); E=T.len+3; v=1.4
    o='  <清场 秒="0" 区域="58,31,112,33" 保留植物="是" 保留屋顶="是"/>\n'+put('MD_Navio','104,20',' 面向="东"')+cam(0,'84,34',16)
    o+=note('方向反过来：外国船往岸上卸货，从右往左')+put('MD_Sino_Grande','82,32')+put('MD_Santo_A','79,32')
    for i,(x,it) in enumerate(((93,'MD_Santo_B'),(97,'MD_Candeeiro_Prata'),(99,'Cloth'),(103,'MD_Santo_C'),(105,'MD_Candeeiro_Prata'),(107,'Cloth'),(109,'MD_Canastra'))): g=f'卸{i+1}'; o+=one(g,'搬运工',f'{x},31','西',8070+i)+hold('组:'+g,it if it!='MD_Canastra' else 'Cloth')+f'  <走 秒="0" 角色="组:{g}" 偏移="-{min(x-60,int(1.5*E))},0" 速度="1.5"/>\n'
    S_='100,32'; o+=put('MD_Sino_Grande',S_)+crowd('抬钟','搬运工','100,35,101,35',2,'西',8080)+mv(0,S_,'95,32','瞬移="是" 朝向="西"')+f'  <上道具 秒="0" 角色="组:抬钟" 到="{S_}" 座位="0,1.3;0,-1.3" 面向="西"/>\n  <抬杠 秒="0" 到="{S_}" 状态="抬"/>\n'+mv(0.3,S_,'72,32','速度="1.3" 缓动="匀"')
    o+=one('商甲','外国商人','93,30','北',8085)+put('Stool','93,30',' 材料="WoodLog"')+pose(0,'组:商甲','坐',' 面向="北"')+animal('奶牛','Cow','93,32,93,32',1,'东',8086)+put('MD_Bacia','94,30')+act(0.2,'组:商甲','摆弄',E,'北')
    o+=one('商乙','外国商人','86,33','东',8087)+one('商丙','外国商人','88,34','南',8088)+act(0.6,'组:商乙','抬臂',1.4,'东')+say(1.0,'组:商乙',2.4)+act(re_-0.3,'组:商丙','抬臂',1.2,'西')+say(re_,'组:商丙',1.6)
    P_='70,37'; x0=78; o+=note(f'pedra（{pe:.1f}）：三个光脚的葡萄牙人扛着一块石头走过')+put('MD_Bloco_Pedra',P_)+crowd('抬石','挖土工_E07','66,38,67,38',2,'东',8090)+mv(0,P_,f'{x0-8},36','瞬移="是" 朝向="东"')+f'  <上道具 秒="0" 角色="组:抬石" 到="{P_}" 座位="0,1.4;0,-1.4" 面向="东"/>\n  <抬杠 秒="0" 到="{P_}" 状态="抬"/>\n'
    k0=max(0.3,pe-4.5); d=92-(x0-8); a=k0+d/v; o+=mv(k0,P_,'92,36',f'速度="{v}" 缓动="匀"')+one('扛石三','挖土工_E07',f'{x0-8},35','东',8092)+walk(k0,'组:扛石三','92,35',v)
    o+=note(f'===== SH63（{b:.1f}） =====')+cam(b-0.8,'92.5,33',4.5,2.6)
    o+=walk(b-4.2,'组:商乙','95,33',1.6,' 面向="西"')+walk(b-4.0,'组:商丙','95,31',1.6,' 面向="西"')
    for g,k in (('商乙',b+1.0),('商丙',b+1.2)): o+=f'  <拿 秒="{k:.2f}" 角色="组:{g}" 物品="MD_Tigela_Vazia"/>\n'+act(k+0.5,'组:'+g,'吃',1.3)+act(k+2.8,'组:'+g,'吃',1.3)
    q=max(a+0.2,b+cp-1.6-b); o+=f'  <抬杠 秒="{a+0.1:.2f}" 到="{P_}" 状态="放" 用时="0.5"/>\n'+walk(a+0.2,'组:扛石三','94,34',v,' 面向="南"')
    g=max(cp-0.4,a+0.2+dist('92,35','94,34')/v+0.3); o+=note('倒一小碗递给扛石头的人，同时记账')+face(g-0.4,'组:商乙','北')+f'  <给 秒="{g:.2f}" 角色="组:商乙" 对象="组:扛石三"/>\n'+hold('组:商乙','MD_Livro_Razao',g+0.9)+act(g+1.0,'组:商乙','写字',3)+act(g+1.2,'组:扛石三','吃',1.3)
    return o+note('牛回头看了一眼')+face(g+0.8,'组:奶牛','西')
if __name__=='__main__':
    K=dict(notes=NOTE,season='冬',idle=FREEZE)
    print(W('SH58','国王听账',M1,10,sh58(),**K))
    with take('SH59','SH60') as T: print(W('SH59','都写在同一栏',M1,10.5,sh59_60(),**K))
    print(W('SH61','钱应该归灵魂',M1,11,sh61(),**K))
    with take('SH62','SH63') as T: print(W('SH62','温顺的奶牛',M1,14,sh62_63(),**K))
