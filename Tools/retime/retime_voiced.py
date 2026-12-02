#!/usr/bin/env python3
"""
按配音版时间轴重排导演剧本的时间点（2026-12-02）。
用法：python3 retime_voiced.py 旧timeline.json 配音版timeline.json 剧本目录 [--write]
做法：每个镜头内，用“镜头开始、每条旁白的开始和结束、镜头结束”做锚点，
旧时间 → 新时间 分段线性映射。改 秒= 和 到达=，<结束> 用新时长；注释里的“@x.x”和首行“x.x 秒”同步。
SH01 文件含 SH02（接在后面）；SH56a/SH56b 是 SH56 的两半（在 SH56a 的 <结束> 处切）。
"""
import json, re, sys, glob, os

def load(p): return {s['id']: s for s in json.load(open(p, encoding='utf-8'))['shots']}

def anchors(o, n):
    """返回 (旧, 新) 锚点列表，时间相对镜头开头。"""
    pts = [(0.0, 0.0)]
    for a, b in zip(o['narration'], n['narration']):
        assert a['id'] == b['id']
        os_, ns_ = a['start'] - o['start'], b['start'] - n['start']
        oe, ne = os_ + a['est_dur'], ns_ + b['dur']
        pts += [(os_, ns_), (oe, ne)]
    pts.append((o['dur'], n['dur']))
    pts = sorted(set(pts))
    return pts

def mapper(pts):
    def f(t):
        if t <= pts[0][0]: return t - pts[0][0] + pts[0][1]
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            if t <= x1:
                return y0 if x1 == x0 else y0 + (t - x0) * (y1 - y0) / (x1 - x0)
        return pts[-1][1] + (t - pts[-1][0])
    return f

def concat(old, new, ids):
    """几个连续镜头当一个文件：锚点按顺序接起来。"""
    pts, oo, nn = [], 0.0, 0.0
    for i in ids:
        for x, y in anchors(old[i], new[i]): pts.append((x + oo, y + nn))
        oo += old[i]['dur']; nn += new[i]['dur']
    return sorted(set(pts)), oo, nn

def fmt(x):
    s = f"{x:.1f}"
    return s

def process(path, f, new_end, write, shift_in=0.0, shift_out=0.0):
    src = open(path, encoding='utf-8').read()
    changes = []
    def sub_attr(m):
        key, val = m.group(1), float(m.group(2))
        nv = f(val + shift_in) - shift_out
        nv = max(0.0, round(nv, 1))
        if abs(nv - val) >= 0.05: changes.append(f"{key} {val}→{fmt(nv)}")
        return f'{key}="{fmt(nv) if abs(nv-val)>=0.05 else m.group(2)}"'
    head, sep, body = src.partition('<剧本')
    body = re.sub(r'(?<![\w])(秒|到达)="([0-9]+(?:\.[0-9]+)?)"', sub_attr, body)
    if new_end is not None:
        body = re.sub(r'<结束 秒="[0-9.]+"', f'<结束 秒="{fmt(new_end)}"', body)
    def sub_at(m):
        v = float(m.group(1)); nv = round(f(v + shift_in) - shift_out, 1)
        return f"@{fmt(nv)}" if abs(nv - v) >= 0.05 else m.group(0)
    head = re.sub(r'@([0-9]+(?:\.[0-9]+)?)', sub_at, head)
    if new_end is not None:
        head = re.sub(r'(\S)  ([0-9]+(?:\.[0-9]+)?) 秒', lambda m: f"{m.group(1)}  {fmt(new_end)} 秒", head, count=1)
        head = head.replace('-->', f'  配音版重排（2026-12-02）：时间点按 voiced_v1 时间轴重算，新时长 {fmt(new_end)} 秒。\n-->', 1) if '配音版重排' not in head else head
    out = head + sep + body
    if write and out != src: open(path, 'w', encoding='utf-8').write(out)
    return changes

def main():
    old, new = load(sys.argv[1]), load(sys.argv[2])
    root, write = sys.argv[3], '--write' in sys.argv
    files = sorted(glob.glob(os.path.join(root, 'S*', '*.xml')))
    sh56a_end_old = None
    for path in files:
        m = re.search(r'镜头号="E01_(SH\w+)"', open(path, encoding='utf-8').read())
        if not m: continue
        sid = m.group(1)
        if sid == 'SH01':
            pts, _, nd = concat(old, new, ['SH01', 'SH02']); f = mapper(pts); end = nd; si = so = 0.0
        elif sid in ('SH56a', 'SH56b'):
            pts = anchors(old['SH56'], new['SH56']); f = mapper(pts)
            a = [p for p in files if 'SH56a' in p][0]
            cut_old = float(re.search(r'<结束 秒="([0-9.]+)"', open(a, encoding='utf-8').read()).group(1)) if sh56a_end_old is None else sh56a_end_old
            sh56a_end_old = cut_old
            cut_new = round(f(cut_old), 1)
            if sid == 'SH56a': end, si, so = cut_new, 0.0, 0.0
            else: end, si, so = round(new['SH56']['dur'] - cut_new, 1), cut_old, cut_new
        elif sid in new:
            f = mapper(anchors(old[sid], new[sid])); end = new[sid]['dur']; si = so = 0.0
        else:
            print(f"?? {sid} 不在时间轴里，跳过"); continue
        ch = process(path, f, end, write, si, so)
        print(f"{os.path.basename(path)}  结束→{fmt(end)}  改了 {len(ch)} 处" + (f"：{'; '.join(ch[:6])}{' …' if len(ch)>6 else ''}" if ch else ""))

if __name__ == '__main__': main()
