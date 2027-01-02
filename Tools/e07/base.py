# E07 各批共用的小函数和坐标常量（坐标以美术指导的布景为准，改了只改这里）。
from lib import *
ACT='/home/claude/rimworld/Mod/Actors/'; CRW='/home/claude/rimworld/Mod/Crowds/'
def card(*names): return next((n for n in names if os.path.exists(ACT+n+'.xml')),names[-1])   # 卡还没到先用后备，卡到了重跑
def tpl(*names): return next((n for n in names if os.path.exists(CRW+n+'.xml')),names[-1])
L='巴尔塔萨-39'; B='布里蒙达'
M5='M5_Mafra_E07'; M6A='M6_Ilha_1724'; M6B='M6_Ilha_1725'; M8='M8_容托山_E07'; M3='M3_里斯本'; M9T='M9T_特茹河'; M1='M1_王宫_E06'; M9='M9_阿连特茹'
EMPTY='  <闲人 秒="0" 状态="离场"/>\n'; FREEZE='  <闲人 秒="0" 状态="定格"/>\n'; WALKERS='  <闲人 秒="0" 状态="走动"/>\n'
def on(who,cell,face='南',sit=False,hand='铁钩',hide=False):
    o=f'  <登场 秒="0" 角色="{who}" 到="{cell}" 面向="{face}"'+(' 名牌="隐藏"' if hide else '')+'/>\n'
    if who.startswith('巴尔塔萨'): o+=f'  <换义肢 秒="0" 角色="{who}" 类型="{hand}"/>\n'
    if sit: o+=f'  <姿势 秒="0" 角色="{who}" 类型="坐"/>\n'
    return o
def cam(t,at,z,d=None): return f'  <镜头 秒="{t:.2f}" 对准="{at}" 缩放="{z}"'+(f' 用时="{d:.2f}"' if d else '')+'/>\n'
def say(t,who,d,kind='说话'): return f'  <气泡 秒="{t:.2f}" 角色="{who}" 类型="{kind}" 用时="{d:.2f}"/>\n'
def act(t,who,kind,d=None,dir=None,extra=''): return f'  <动作 秒="{t:.2f}" 角色="{who}" 类型="{kind}"'+(f' 方向="{dir}"' if dir else '')+(f' 用时="{d:.2f}"' if d else '')+f'{extra}/>\n'
def face(t,who,to): return f'  <面向 秒="{t:.2f}" 角色="{who}" 目标="{to}"/>\n'
def pose(t,who,k,extra=''): return f'  <姿势 秒="{t:.2f}" 角色="{who}" 类型="{k}"{extra}/>\n'
def walk(t,who,to,v,extra=''): return f'  <走 秒="{t:.2f}" 角色="{who}" 到="{to}" 速度="{v}"{extra}/>\n'
def note(s): return f'  <!-- {s} -->\n'
def crowd(g,t,rect,n,f,seed,extra=''): return f'  <群演 秒="0" 组="{g}" 模板="{t}" 数量="{n}" 区域="{rect}" 面向="{f}" 种子="{seed}"{extra}/>\n'

# ---- 半路（M5_Meio_Caminho）：SH28、SH43、SH54 三场同一个机位、同一个站位，坐标只写在这里 ----
HALF_CAM='99.5,171'          # 两人中间
HALF_B='100,171'; HALF_L='99,171'   # 布里蒙达在画面右边，巴尔塔萨在左边
HALF_TOP='99,181'            # 他从画面上方走下来
HALF_NOTE='布景 Scripts/EP04/布景_M5_马夫拉镇.xml 布景 Scripts/EP07/布景_M5_E07_半路.xml。上山路 x97–101；半路站位 99,171 / 100,171。SH28、SH43、SH54 机位和站位完全相同（base.py 的 HALF_*）。'
# ---- 弥撒广场（M6_Ilha_1725）：小教堂占 x97–103 z166–170，朝南；人群 x88–112 z150–164 ----
CAPELA='100,168'; SARILHO='93,167'; ALTAR='100,167'
