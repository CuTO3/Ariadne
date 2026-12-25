# Localized shape names from Noita's procedural templates plus original epithets.
from collections import defaultdict
from pathlib import Path
import re
import struct
import sys

kinds = dict(Beam='光束', Blast='冲击', Bolt='魔弹', Burst='连发',
             Eradication='湮灭', Explosion='爆裂', Sinister='幽冥', Spread='散射')
forms = dict(stick='短杖', wand='魔杖', staff='长杖')
names = '''赤焰 绯红 余烬 落日 朱砂 红莲 熔岩 焦木
琥珀 铜辉 秋枫 赤铜 龙骨 暖沙 橡木 夕照
鎏金 麦穗 晨曦 蜂蜜 流沙 金环 星芒 日冕
青柠 嫩芽 新叶 藤蔓 古树 翠羽 松针 翡翠
碧潮 青岚 薄荷 极光 碧玉 流萤 海沫 冰川
寒星 霜花 天青 澄空 苍蓝 冬夜 深海 靛蓝
紫晶 暮霭 幻梦 夜幕 紫罗兰 薰衣草 星云 兰心
蔷薇 绯霞 桃花 樱雨 玫瑰 月影 银霜 雪松'''.split()

with open(sys.argv[1],'rb') as f:
    _,n,_,_=struct.unpack('<4I',f.read(16))
    index={}
    for _ in range(n):
        offset,size,length=struct.unpack('<3I',f.read(12))
        index[f.read(length).decode()]=(offset,size)
    def read(key):
        pos,length=index[key]
        f.seek(pos)
        return f.read(length)
    templates=read('data/scripts/gun/procedural/wands.lua').decode()
    groups=defaultdict(list)
    for kind,form,path in re.findall(r'name\s*=\s*"(\w+) (\w+)",\s*file\s*=\s*"([^"]+)"',templates):
        groups[kinds[kind]+forms[form]].append(Path(path).stem)
rows=[]
for group,items in groups.items():
    for key,prefix in [('wand_0626','鎏金'),('wand_0482','琥珀'),('wand_0455','碧潮')]:
        if key in items:
            items.remove(key)
            rows.append(key+'\t'+prefix+' · '+group)
    pool=[n for n in names if n not in ('鎏金','琥珀','碧潮')]
    for i,key in enumerate(sorted(items)):
        rows.append(key+'\t'+pool[i*len(pool)//len(items)]+' · '+group)
assert len(rows)==len(set(rows))==1000
(Path(__file__).resolve().parents[1]/'assets/journal/NoitaWands.tsv').write_bytes(('\n'.join(sorted(rows))+'\n').encode())
