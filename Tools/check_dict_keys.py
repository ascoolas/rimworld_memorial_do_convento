#!/usr/bin/env python3
"""编译前查 C# 静态字典重复键（重复键会让整个类型初始化失败，游戏里所有相关指令报错）。"""
import re,glob,sys,os
bad=0
for f in sorted(glob.glob(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Mod','Source','Director','*.cs'))):
    s=open(f,encoding='utf-8').read()
    for m in re.finditer(r'new\s+Dictionary<\s*string\s*,\s*(string|ThingDef|\w+)\s*>\s*(\([^)]*\))?\s*\{',s):
        i=m.end();depth=1
        while depth:
            c=s[i]; depth+=(c=='{')-(c=='}'); i+=1
        keys=re.findall(r'\{\s*("[^"]+")\s*,\s*[^{}]*?\}',s[m.end():i-1])
        seen=set()
        for k in keys:
            if k in seen:
                print(f"{f}:{s.count(chr(10),0,m.start())+1} 字典重复键 {k}"); bad+=1
            seen.add(k)
sys.exit(1 if bad else 0)
