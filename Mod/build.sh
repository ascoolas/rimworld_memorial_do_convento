#!/bin/bash
# 编译导演 Mod：同时产出 1.6（net48）和 1.7（.NET 10）两份 DLL
# 产物：Mod/1.6/Assemblies/MemorialDirector.dll、Mod/1.7/Assemblies/MemorialDirector.dll
# 1.7 需要 .NET 10 SDK
set -e
python3 "$(dirname "$0")/../Tools/check_dict_keys.py" || { echo "字典重复键，停止编译"; exit 1; }
cd "$(dirname "$0")/Source/Director"
for v in 1.6 1.7; do
  rm -rf obj   # 两个目标框架共用 obj，切换前清掉
  dotnet build -c Release -nologo -v q -p:GameVersion=$v
done
ls -l ../../1.6/Assemblies/ ../../1.7/Assemblies/
