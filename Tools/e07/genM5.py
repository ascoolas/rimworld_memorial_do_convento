# A 批：M5_Mafra_E07（读 M5_Mafra，跑 布景_M5_E07_半路）。SH05–10、28–29、42–47、54–57、69。SH71b 按 E08 剧本要求放到 M7 谢莱鲁什那所房子拍，不在这里。
from base import *
SET='布景 Scripts/EP04/布景_M5_马夫拉镇.xml 布景 Scripts/EP07/布景_M5_E07_半路.xml。'
SS=SET+'七个太阳家 SS：前门 86,79，厨房 x81–87 z80–91（灶 82,90；桌 x84–85 z83–84；西长凳 83,83/83,84；东长凳 86,83/86,84；地铺 82,86、82,87），东间 x89–92（床 90,89）。'
PAI='父亲'; IRMA='妹妹'; CUNH='妹夫'; GAB=card('加布里埃尔-12岁','加布里埃尔'); S='斯卡拉蒂'; VC='子爵'; VCA=card('子爵夫人','奥地利伯爵夫人')
CLEAN='  <清场 秒="0" 区域="81,80,87,91" 只清="MD_Pao|MD_Pao_Naco|MD_Tigela_Sopa|MealSimple|MD_Moeda"/>  <!-- 桌上先收干净，这一条要的重新摆 -->\n'
def lamp(c,on_=True): return f'  <灯 秒="0" 到="{c}" 状态="{"开" if on_ else "关"}"/>\n'
def put(item,c): return f'  <放置 秒="0" 物品="{item}" 到="{c}" 临时="是"/>\n'
def stool(*cs): return ''.join(put('Stool" 材料="WoodLog',c) for c in cs)
def zzz(t,who,d): return f'  <粒子 秒="{t:.2f}" 角色="{who}" 类型="睡" 间隔="1.1" 用时="{d:.2f}"/>\n'
def bow(t,who): return act(t,who,'低头')

def sh05_09():
    a6,a7,a8,a9=(T.at(f'SH0{i}') for i in (6,7,8,9)); E=T.len+TAIL+3
    o=CLEAN+lamp('82,90')+lamp('87,90')+put('MD_Vela_Mesa','85,83')
    o+=put('MD_Tigela_Sopa','84,83')+put('MD_Tigela_Sopa','84,84')+put('MD_Tigela_Sopa','85,84')
    o+=stool('84,89','84,82')+note('84,82 是母亲的空位子')
    for w,c,f in ((L,'83,83','东'),(B,'83,84','东'),(IRMA,'86,84','西'),(PAI,'84,89','西')): o+=on(w,c,f,True).replace('类型="坐"/>',f'类型="坐" 面向="{f}"/>')
    o+=on(CUNH,'83,89','北')+pose(0,CUNH,'跪')+on(GAB,'82,86','南')+pose(0,GAB,'躺',' 面向="东"')
    o+=bow(0,PAI)+zzz(0.5,PAI,a8-1)+zzz(0.9,GAB,E)
    # SH05：从炉火移到饭桌
    m=t('N005','milagre'); o+=cam(0,'83.5,88.5',8.5)+cam(0.8,'84.5,84.5',8.5,6.5)+act(m-0.2,IRMA,'俯身',1.6,'西')
    # SH06：妹妹讲奇迹；妹夫拨火
    al=t('N006','Álvaro'); pas=t('N006','Passou',2); vila=t('N006','vila'); ho=t('N006','homem',1,True)
    o+=note(f'===== SH06（{a6:.1f}）：妹妹讲圣灵，妹夫背对大家拨火 =====')+cam(a6-1.2,'85.6,84.3',4.5,1.8)+say(nstart('N006')+0.05,IRMA,ho-nstart('N006'))+act(vila-0.1,IRMA,'抬头')+act(vila+1.6,IRMA,'停止')
    o+=face(ho-1.2,IRMA,CUNH)+cam(al-0.9,'83.6,88.6',4.5,1.6)+act(al,CUNH,'俯身',1.3,'北')+f'  <效果 秒="{al+0.2:.2f}" 类型="火星" 到="82,90" 用时="1.4"/>\n'+say(pas,CUNH,nend('N006')-pas)
    # SH07：两人对视一眼，同时推碗
    dz=t('N007','Há'); se=t('N007','Se'); pe=t('N008','pedem')
    o+=note(f'===== SH07（{a7:.1f}）：巴尔塔萨和布里蒙达对视一眼 =====')+cam(a7-1.0,'83.3,83.5',2.5,1.8)
    o+=face(nstart('N007')+0.1,L,B)+face(nstart('N007')+0.3,B,L)+say(nstart('N007')+0.7,L,1.2,'…')+say(nstart('N007')+0.8,B,0.9,'…')+say(nstart('N007')+1.9,B,1.9,'微笑')
    o+=say(dz,L,se-dz-0.15)+say(se,B,nend('N007')-se)
    o+=face(pe-0.9,L,'东')+face(pe-0.8,B,'东')+note('pedem：两人同时把碗往前一推')+act(pe,L,'伸手',0.7,'东')+act(pe,B,'伸手',0.7,'东')
    p1,t1=walkpath(IRMA,['86,84','86,85','84,85'],pe+0.9,1.7); o+=pose(pe+0.6,IRMA,'站')+p1
    o+=act(t1+0.1,IRMA,'拿起',0.5,'南')+f'  <拿 秒="{t1+0.3:.2f}" 角色="{IRMA}" 物品="MD_Tigela_Sopa" 从="84,83" 用时="0.5"/>\n'
    o+=walk(t1+1.0,IRMA,'84,88',1.5)+face(t1+3.2,IRMA,'西')
    # SH08：老人开口，又睡着
    de=t('N009','repente'); no=t('N009','No'); re_=t('N010','resto'); ad=t('N010','adormeceu')
    o+=note(f'===== SH08（{a8:.1f}）：老人开口；全桌人等着 =====')+cam(a8-1.6,'84.2,88.7',4.5,2.2)
    o+=act(de-0.1,PAI,'抬头')+say(no,PAI,nend('N009')-no)
    for i,w in enumerate((CUNH,IRMA,B,L)): o+=face(no+0.5+0.25*i,w,PAI)
    o+=act(nend('N009')+0.6,PAI,'低头')+zzz(nend('N009')+1.4,PAI,E-nend('N009'))
    o+=cam(re_-0.5,'84.3,86',8.5,1.8)+note('等满两秒，再一个一个转回去')+face(ad+1.7,L,'东')+face(ad+2.1,B,'东')
    # SH09：两枚钱；钩子
    o+=pose(a9-1.2,CUNH,'站')+walk(a9-1.0,CUNH,'86,83',1.7)+pose(a9+4.0,CUNH,'坐',' 面向="西"')
    o+=note(f'===== SH09（{a9:.1f}）：背袋里只剩两枚钱；有什么活给我干 =====')+cam(a9+0.2,'84.6,83.3',4.5,3.0)
    nh=t('N011','Agora'); qu=t('N011','Que'); ha=t('N011','Há',3); ga=t('N011','gancho')
    o+=act(nh-0.9,L,'翻找',1.2,'东')+f'  <拿 秒="{nh:.2f}" 角色="{L}" 物品="MD_Moeda" 数量="2"/>\n'+act(nh+0.6,L,'放',0.7,'东')+f'  <放下 秒="{nh+0.9:.2f}" 角色="{L}" 到="84,83"/>\n'
    o+=face(qu-0.3,L,CUNH)+say(qu,L,ha-qu-0.2)+say(ha,CUNH,nend('N011')-ha)+act(ga-0.2,CUNH,'点一下头')
    o+=cam(ga-0.6,'83.2,83.2',2.5,1.8)+bow(ga+0.5,L)
    return o
def sh10():
    e=nend('N012'); es=t('N012','estranha')
    o=CLEAN+lamp('82,90')+lamp('87,90',False)+stool('84,86')+on(B,'84,86','南',True)+f'  <眼睛 秒="0" 角色="{B}" 状态="闭" 用时="0"/>\n  <拿 秒="0" 角色="{B}" 物品="MD_Pao_Naco"/>\n  <吃 秒="0.4" 角色="{B}" 用时="{e-0.6:.2f}"/>\n'
    o+=on(IRMA,'83,89','西')+cam(0,'84.3,86.4',2.5)
    o+=walk(es-2.6,IRMA,'84,87',1.3)+note('妹妹从她身后走过，停一下，画个十字，轻手轻脚走开')+face(es+0.1,IRMA,'南')+f'  <粒子 秒="{es+0.4:.2f}" 角色="{IRMA}" 类型="十字" 数量="1"/>\n'+act(es+0.4,IRMA,'鞠躬',1.2)
    o+=walk(es+1.9,IRMA,'89,85',1.2)+f'  <眼睛 秒="{e+0.1:.2f}" 角色="{B}" 状态="睁" 用时="0.5"/>\n'
    return o
def sh28_29():
    """雨里，半路。她等着；他从坡上下来，停一步，再走近；她把裙子扬起来罩住两个人。"""
    v=1.4; put_=t('N032','Põe'); under=t('N032','mete'); a=T.at('SH29'); ask=nstart('N033'); w=a+10.4
    o=on(B,HALF_B,'西')+f'  <拿 秒="0" 角色="{B}" 物品="MD_Saia"/>\n'+on(L,HALF_TOP,'南')+cam(0,HALF_CAM,8.5)
    t1=0.2; t2=t1+6/v; t3=t2+0.7; t4=t3+4/v; assert t4<put_-0.05,(t4,put_)
    o+=walk(t1,L,'99,175',v)+face(t1+1.6,B,'北')+note('看见她，停一步，再走近')+walk(t3,L,HALF_L,v)
    o+=cam(t2-0.5,HALF_CAM,4.5,a-t2-0.5)+face(t4-0.9,B,'西')+face(t4+0.05,L,'东')
    o+=note(f'Põe-lhe（{put_:.1f}）：裙子从她手里扬起来，展开，落到两人头上；两人转过来并肩朝镜头')+act(put_,B,'抬臂',1.0,'西')
    o+=f'  <罩头 秒="{put_+0.15:.2f}" 角色="{B}" 同="{L}" 用时="1.90" 湿="0.7"/>\n'+face(under-0.1,B,'南')+face(under+0.1,L,'南')
    o+=note(f'===== SH29（{a:.1f}）：推到裙子下面两张脸，停住 =====')+cam(a-0.9,'99.5,171.2',2.5,2.6)
    o+=say(ask,B,1.4)+note('他不回答，靠到她肩上')+f'  <抱住 秒="{ask+2.1:.2f}" 角色="{L}" 目标="{B}" 方式="侧搂" 用时="{w-0.3-(ask+2.1):.2f}"/>\n'
    o+=note('最后两人一起慢慢往镇里走，裙子跟着走；同一速度，镜头跟着往下移')
    o+=walk(w,L,'99,160',1.0)+walk(w,B,'100,160',1.0)+cam(w+0.2,'99.5,167.6',2.5,3.8)
    return o
def sh42():
    dz=t('N047','Dez'); o=CLEAN+lamp('82,90')+lamp('87,90')+stool('85,80')+put('MD_Luar_Fraco','86,76')+put('MD_Vela_Mesa','85,83')
    o+=on(L,'86,74','北')+on(B,'86,82','南')+f'  <拿 秒="0" 角色="{B}" 物品="MD_Tigela_Sopa"/>\n'+cam(0,'86,78.3',4.5)
    o+=walk(0.3,L,'86,80',1.2)+walk(5.5,L,'85,80',1.2)+pose(6.5,L,'坐',' 面向="东"')+cam(5.6,'85.7,80.8',2.5,2.4)
    o+=walk(6.4,B,'86,81',1.2)+face(7.4,B,L)+act(7.7,B,'伸手',1.0,'西')+note('还没接汤，头一低，睡着了')+act(7.6,L,'低头')+zzz(8.2,L,8)
    return o
def half(a,hold=False,speedup=None):
    """SH43、SH54 的开场：和 SH28 同机位、同站位、同一段推近。返回 (xml, 他走到的时刻)。"""
    v=1.4; o=on(B,HALF_B,'西')+(f'  <拿 秒="0" 角色="{B}" 物品="MD_Saia"/>\n' if hold else '')+on(L,HALF_TOP,'南')+cam(0,HALF_CAM,8.5)
    if speedup: t2=0.2+5/v; o+=walk(0.2,L,'99,176',v)+note('看见她在等，加快两步')+walk(t2,L,HALF_L,speedup); t4=t2+5/speedup
    else: o+=walk(0.2,L,HALF_L,v); t4=0.2+10/v
    return o+face(1.8,B,'北')+cam(0.2+6/v-0.5,HALF_CAM,4.5,a-0.2-6/v-0.5)+face(t4-0.9,B,'西')+face(t4+0.05,L,'东'),t4
def sh43_44():
    a=T.at('SH44'); o,t4=half(a,speedup=1.9); me=t('N048','meu'); na=t('N048','Não'); o=o.replace('  <镜头 秒="0.00"',act(0.3,B,'颤抖',t4+0.5)+'  <镜头 秒="0.00"',1)
    e=t('N048','meu'); b=t('N048','pergunta'); 
    o+=say(max(t4+0.1,e-0.6),L,1.5)+act(na-0.1,B,'摇头',0.9)+say(na+0.2,B,nend('N048')-na-0.2)
    vi=t('N049','Vi'); tr=t('N049','Tratando')
    o+=note(f'===== SH44（{a:.1f}）：推到两人 =====')+cam(a-0.9,'99.5,171.3',2.5,2.0)+say(nstart('N049'),L,vi-nstart('N049')-0.15)+say(vi,B,tr-vi-0.2)+act(tr+0.3,L,'点一下头')
    o+=note('两人一起转头，往镇上子爵府的方向看')+face(tr+1.8,B,'南')+face(tr+2.0,L,'南')
    return o
DIM='  <灯 秒="0" 到="82,90" 状态="关"/>\n  <灯 秒="0" 到="87,90" 状态="关"/>\n  <灯 秒="0" 到="89,91" 状态="关"/>\n'
def sh45_46():
    a=T.at('SH46'); na=t('N050','mesma'); E=T.len+TAIL+3
    o=DIM+lamp('66,127')+lamp('64,127')+put('MD_Candelabro','60,122')+stool('57,124')+on(S,'57,124','东',True).replace('类型="坐"/>','类型="坐" 面向="东"/>')
    o+=on(VC,'68,120','西',True).replace('类型="坐"/>','类型="坐" 面向="西"/>')+on(VCA,'64,120','西',True).replace('类型="坐"/>','类型="坐" 面向="西"/>')
    o+=bow(0,VC)+zzz(0.6,VC,na)+f'  <动作 秒="0" 角色="{S}" 类型="弹琴" 速度="慢" 用时="{E:.0f}"/>\n'
    o+=on(L,'82,87','南')+pose(0,L,'躺',' 面向="东"')+on(B,'82,86','南')+pose(0,B,'躺',' 面向="东"')+on(PAI,'90,89','南')+pose(0,PAI,'躺')+on(GAB,'91,89','南')+pose(0,GAB,'躺',' 面向="西"')+zzz(a-2,GAB,20)
    o+=put('MD_Luar_Fraco','91,87')+note('窗口进来的一点月光，照着老人的床')
    o+=cam(0,'62.5,121.5',8.5)+note(f'na mesma（{na:.1f}）：镜头穿过关着的窗，跟着琴声飘过黑下来的镇子')+cam(na-0.4,'87,90',16,a+1.0-na)
    for i,(c,k) in enumerate((('60,125',0.0),('63,120',1.2),('66,113',na-1.0),('70,108',na+0.2),('75,103',na+1.3),('80,98',na+2.5),('85,94',na+3.8))): o+=f'  <粒子 秒="{max(0.3,k):.2f}" 到="{c}" 类型="音符" 间隔="{1.4+0.25*i:.2f}" 用时="{(na if i<2 else 4.0):.2f}"/>\n'
    o+=note(f'===== SH46（{a:.1f}）：落到老人的床，停住 =====')+cam(a+0.8,'90.4,88.7',2.5,2.6)
    od=t('N051','ouve'); o+=f'  <眼睛 秒="0" 角色="{PAI}" 状态="闭" 用时="0"/>\n  <眼睛 秒="{od:.2f}" 角色="{PAI}" 状态="睁" 用时="0.8"/>\n'+pose(od+1.3,PAI,'躺',' 面向="东"')+say(t('N051','É',2),PAI,2.2,'微笑')
    return o
def sh47():
    fi=t('N052','filha'); ge=t('N052','genro'); ba=t('N052','Baltasar'); d=SH['SH47']['dur']+TAIL
    o=CLEAN+lamp('82,90')+lamp('87,90',False)+stool('83,88','85,88','86,88')
    o+=on(PAI,'83,88','东',True).replace('类型="坐"/>','类型="坐" 面向="东"/>')
    for w,c in ((L,'85,88'),(B,'86,88')): o+=on(w,c,'西',True).replace('类型="坐"/>','类型="坐" 面向="西"/>')+f'  <拿 秒="0" 角色="{w}" 物品="MD_Pao_Naco"/>\n  <吃 秒="0.4" 角色="{w}" 用时="{ba-1.4:.2f}"/>\n'
    o+=on(IRMA,'83,90','西')+act(0.5,IRMA,'摆弄',fi+2.5,'西')+on(CUNH,'84,86','南')+act(0.4,CUNH,'俯身',ge+1.5,'南')+on(GAB,'86,86','南')+act(2.5,GAB,'叹气',1.6)
    o+=cam(0,'84.5,87',8.5)+say(nstart('N052')+0.05,PAI,fi-nstart('N052')-0.3)+cam(3.0,'84.9,88.3',4.5,ba-3.2)
    o+=note('只有他们俩停住了手：对视一眼，又一起盯着老人看')+face(ba-0.2,L,B)+face(ba+0.0,B,L)+face(ba+1.6,L,PAI)+face(ba+1.8,B,PAI)+say(ba+2.2,L,d-ba-2.2,'…')+say(ba+2.5,B,d-ba-2.5,'…')
    return o
def sh54_55():
    a=T.at('SH55'); o,t4=half(a,hold=True); mo=nstart('N060'); pu=t('N061','Põe'); ch=t('N061','chover',1,True); d=T.len+TAIL
    o+=note('他停在平时停的地方，等着她问。她没问')+say(mo,B,1.1)
    o+=note(f'===== SH55（{a:.1f}）：没有下雨，她还是把裙子罩上去 =====')+act(pu-0.1,B,'抬臂',1.0,'西')+f'  <罩头 秒="{pu:.2f}" 角色="{B}" 同="{L}" 用时="1.90"/>\n'+face(pu+1.5,B,'南')+face(pu+1.7,L,'南')
    o+=cam(pu+0.9,'99.5,171.2',2.5,2.4)+bow(pu+2.9,L)+note('停三秒，再慢慢拉开')+cam(ch+3.0,'99.5,171.5',16,d-ch-3.0+3)
    return o
def sh56_57():
    a=T.at('SH57'); C='110,45'; v=2.4; x='109.5,33'; che=t('N062','Chegam'); ad=t('N062','Adeus'); ad2=t('N062','Adeus',2); tb=2.0+12/v
    o='  <放置 秒="0" 物品="MD_Coche" 到="106,45" 面向="南" 临时="是"/>\n  <道具 秒="0" 到="106,45" 状态="马=2"/>\n'
    o+='  <群演 秒="0" 组="骡" 动物="Donkey" 数量="2" 区域="105,41,107,41" 面向="南" 种子="7560"/>\n  <上道具 秒="0" 角色="组:骡" 到="106,45" 座位="-0.5,2.8;0.5,2.8" 面向="南"/>\n'
    o+=on(S,'106,45','南')+f'  <上道具 秒="0" 角色="{S}" 到="106,45" 座位="0,0" 面向="南"/>\n'
    o+=on(L,'114,32','西')+on(B,'114,33','西')+cam(0,'111.5,33',8.5)
    o+=note('马车从镇里沿出镇路驶来，在两人面前停住')+f'  <移动道具 秒="0.2" 到="106,45" 去="110,34" 速度="{v}" 缓动="停"/>\n'
    o+=note('像讨钱的人：先低头，再抬脸')+walk(tb-2.0,L,'112,33',1.2)+walk(tb-2.0,B,'112,34',1.2)+bow(tb+0.1,L)+bow(tb+0.2,B)
    o+=f'  <上道具 秒="{che+0.1:.2f}" 角色="{S}" 到="106,45" 座位="-0.75,0" 用时="0.9" 面向="东"/>\n'+note('斯卡拉蒂从车窗里探出身')
    o+=act(ad-0.5,L,'停止')+act(ad-0.4,B,'停止')+say(ad,S,0.7)+say(ad2,L,0.7)
    o+=note(f'===== SH57（{a:.1f}）：马车往南走远，两人往北回镇，山上放炮 =====')+f'  <上道具 秒="{a-0.9:.2f}" 角色="{S}" 到="106,45" 座位="0,0" 用时="0.8" 面向="南"/>\n'
    o+=f'  <移动道具 秒="{a:.2f}" 到="106,45" 去="116,1" 经过="112,22;114,12" 速度="1.9" 缓动="起步"/>\n'
    o+=face(a+0.3,L,'南')+face(a+0.5,B,'南')+cam(a+0.6,'109,40',30,6.5)
    for w,c in ((L,'100,46'),(B,'101,46')): o+=walk(a+4.0,w,c,1.3)
    for i,(c,k) in enumerate((('96,64',5.0),('104,66',7.2),('99,65',9.6))): o+=f'  <爆炸 秒="{a+k:.2f}" 到="{c}" 次数="1" 大小="1.2" 震="0.03"/>\n'
    return o
def sh69():
    e=nend('N075'); o=put('Stool" 材料="WoodLog','85,95')+on(B,'85,95','南',True)+f'  <效果 秒="0.2" 角色="{B}" 类型="缝纫" 用时="{e-0.2:.2f}"/>\n'+act(0.3,B,'摆弄',e-0.3,'南')+cam(0,'85,95.5',4.5)
    return o+note('停下针，抬头往北看，好像听见有人叫她；再低头接着缝')+face(e+0.1,B,'北')+act(e+0.2,B,'抬头')+act(e+1.7,B,'停止')+face(e+1.8,B,'南')+act(e+1.9,B,'摆弄',5,'南')
if __name__=='__main__':
    P=lambda p:print(os.path.basename(p))
    with take('SH05','SH06','SH07','SH08','SH09') as T: P(W('SH05','圣灵飞过去了',M5,19.5,sh05_09(),notes=SS,season='秋',idle=EMPTY))
    P(W('SH10','布里蒙达在祈祷',M5,6.6,sh10(),notes=SS,season='秋',idle=EMPTY))
    with take('SH28','SH29') as T: P(W('SH28','一条裙子罩两个人',M5,16.5,sh28_29(),notes=HALF_NOTE,season='秋',weather='雨',idle=EMPTY))
    P(W('SH42','还没接汤就睡着了',M5,21,sh42(),notes=SS,season='冬',idle=EMPTY))
    with take('SH43','SH44') as T: P(W('SH43','斯卡拉蒂来了',M5,16.8,sh43_44(),notes=HALF_NOTE,season='冬',weather='阴',idle=EMPTY))
    with take('SH45','SH46') as T: P(W('SH45','只有聋子听见',M5,22,sh45_46(),notes=SS+'子爵府客厅 VC x56–77 z109–127：羽管键琴 58,124（朝东，坐 57,124），扶手椅 64,120 / 68,120。',season='冬',weather='阴',idle=EMPTY))
    P(W('SH47','昨夜我听见音乐',M5,7.5,sh47(),notes=SS,season='冬',weather='阴',idle=EMPTY))
    with take('SH54','SH55') as T: P(W('SH54','没有下雨',M5,16.8,sh54_55(),notes=HALF_NOTE,season='冬',weather='阴',idle=EMPTY))
    with take('SH56','SH57') as T: P(W('SH56','像讨钱的人',M5,10,sh56_57(),notes=SET+'出镇路从 99,45 往东南，经 110,30 到 116,9。',season='冬',weather='阴',idle=EMPTY))
    P(W('SH69','橄榄树下缝衣服',M5,15.5,sh69(),notes=SS+'后院橄榄树 84,96。',season='春',idle=EMPTY))
