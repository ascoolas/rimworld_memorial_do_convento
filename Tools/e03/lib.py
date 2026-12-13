import re
import json,os,textwrap
D='/home/claude/rimworld/Mod/Scripts/EP03/'
TL=json.load(open('/mnt/project-files/episodes/ep03/ep03_timeline_v1.1.json'))
SH={s['id']:s for s in TL['shots']}
BAL='  <换义肢 秒="0" 角色="巴尔塔萨" 类型="铁钩"/>\n'
BL_IDLE='  <闲人 秒="0" 状态="离场" 区域="90,176,110,195"/>  <!-- 布里蒙达家和门前：只留剧本里的人 -->\n  <闲人 秒="0" 状态="定格"/>  <!-- 安静：外面的人原地不动、不开关门 -->\n'
def W(sid,title,save,hour,body,notes='',season='春',weather='晴',idle='',extra_head='',dur=None):
    # sid 可带 a/b/c 后缀：同一个时间线镜头拆成几条分开录（蒙太奇），dur 给本条录多长
    s=dict(SH[re.sub(r'[a-z]$','',sid)]); scene=s['scene'].split('-')[1]
    if dur: s['dur']=dur
    nar='；'.join('%s @%.1f'%(n['id'],n['start']-s['start']) for n in s['narration'])
    hh='%d:%02d'%(int(hour),round((hour%1)*60))
    head=f"""E03-{scene}-{sid}  {title}  {s['dur']:.2f} 秒（pre {s['pre']}，post {s['post']}）  存档：{save}（{hh}，{season}，{weather}）
  调度：{s['camera']}
  动作：{s['action']}"""
    if notes: head+='\n  '+notes.strip().replace('\n','\n  ')
    head+=f'\n  旁白：{nar or "无"}'
    q=idle
    body='\n'.join(l for l in body.strip('\n').split('\n'))
    out=f'''<?xml version="1.0" encoding="utf-8"?>
<!--
{head}
-->
<剧本 名称="E03-{scene}-{sid} {title}" 镜头号="E03_{sid}">
  <时刻 秒="0" 小时="{hour}"/>
  <季节 秒="0" 季节="{season}"/>
  <天气 秒="0" 类型="{weather}"/>
{extra_head}{q}{body}
  <结束 秒="{s['dur']:.2f}"/>
</剧本>
'''
    # MINZOOM：导演 Mod 镜头缩放最小 2.5（CameraDirector.MinSize），小于 2.5 一律改成 2.5
    out=re.sub(r'缩放="([0-9.]+)"',lambda m:'缩放="2.5"' if float(m.group(1))<2.5 else m.group(0),out)
    path=f'{D}{scene}/E03-{scene}-{sid}_{title}.xml'; os.makedirs(os.path.dirname(path),exist_ok=True)
    open(path,'w',encoding='utf-8').write(out)
    return path
