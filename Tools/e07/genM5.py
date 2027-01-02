# A 批：M5_Mafra。SH28–29 裙子。
from base import *
def sh28_29():
    """雨里，半路。她等着；他从坡上下来，停一步，再走近；她把裙子扬起来罩住两个人。"""
    v=1.4; put=t('N032','Põe'); under=t('N032','mete'); a=T.at('SH29'); ask=nstart('N033'); w=a+10.4
    o=on(B,HALF_B,'西')+f'  <拿 秒="0" 角色="{B}" 物品="MD_Saia"/>\n'+on(L,HALF_TOP,'南')+cam(0,HALF_CAM,8.5)
    t1=0.2; t2=t1+6/v; t3=t2+0.7; t4=t3+4/v; assert t4<put-0.05,(t4,put)
    o+=walk(t1,L,'99,175',v)+face(t1+1.6,B,'北')+note('看见她，停一步，再走近')+walk(t3,L,HALF_L,v)
    o+=cam(t2-0.5,HALF_CAM,4.5,a-t2-0.5)+face(t4-0.9,B,'西')+face(t4+0.05,L,'东')
    o+=note(f'Põe-lhe（{put:.1f}）：裙子从她手里扬起来，展开，落到两人头上；两人转过来并肩朝镜头')+act(put,B,'抬臂',1.0,'西')
    o+=f'  <罩头 秒="{put+0.15:.2f}" 角色="{B}" 同="{L}" 用时="1.90" 湿="0.7"/>\n'+face(under-0.1,B,'南')+face(under+0.1,L,'南')
    o+=note(f'===== SH29（{a:.1f}）：推到裙子下面两张脸，停住 =====')+cam(a-0.9,'99.5,171.2',2.5,2.6)
    o+=say(ask,B,1.4)+note('他不回答，靠到她肩上')+f'  <抱住 秒="{ask+2.1:.2f}" 角色="{L}" 目标="{B}" 方式="侧搂" 用时="{w-0.3-(ask+2.1):.2f}"/>\n'
    o+=note('最后两人一起慢慢往镇里走，裙子跟着走；同一速度，镜头跟着往下移')
    o+=walk(w,L,'99,160',1.0)+walk(w,B,'100,160',1.0)+cam(w+0.2,'99.5,167.6',2.5,3.8)
    return o
if __name__=='__main__':
    with take('SH28','SH29') as T:
        print(W('SH28','一条裙子罩两个人',M5,16.5,sh28_29(),notes=HALF_NOTE,season='秋',weather='雨',idle=EMPTY))
