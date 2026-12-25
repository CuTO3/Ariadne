import sys,re,struct,json
from pathlib import Path
import struct
f=open(sys.argv[1],'rb')
_,n,end,_=struct.unpack('<4I',f.read(16));idx={}
for _ in range(n):
 a,b,c=struct.unpack('<3I',f.read(12));idx[f.read(c).decode()]=(a,b)
def read(path):
 a,b=idx[path];f.seek(a);return f.read(b).decode('utf8','replace')
ids=[l.split('\t')[0] for l in Path('assets/journal/NoitaEnemies.tsv').read_text('utf8').splitlines() if 'prop' not in l]
paths={k:[p for p in idx if p.startswith('data/entities/animals/') and p.endswith('/'+k+'.xml')] for k in ids}
import xml.etree.ElementTree as ET
from functools import lru_cache
@lru_cache(None)
def model(path):
 # The game accepts duplicate attributes and non-XML comment syntax.
 text=re.sub(r'<!--.*?-->','',read(path),flags=re.S)
 root=ET.Element('root')
 stack=[root]
 for close,name,attrs in re.findall(r'<(/?)([\w.]+)\b([^>]*)>',text):
  if close:
   if stack[-1].tag==name:stack.pop()
   continue
  e=ET.SubElement(stack[-1],name,dict(re.findall(r'([\w]+)\s*=\s*"([^"]*)"',attrs)))
  if not attrs.rstrip().endswith('/'):stack.append(e)
 root=root.find('Entity')
 if root is None:return {}
 values={}
 def merge(node):
  for c in node:
   if c.tag=='Base':
    values.update(model(c.attrib['file']))
    merge(c)
   if c.tag=='DamageModelComponent':
    if c.get('_remove_from_base')=='1':values.clear();continue
    for k in ['hp','fire_probability_of_ignition']:
     if c.get(k)!=None:values[k]=float(c.get(k))
    for m in c.findall('damage_multipliers'):
     for k,v in m.attrib.items():values[k]=float(v)
 merge(root)
 return values
result={}
for k,v in paths.items():
 options=v or [p for p in idx if p.startswith(('data/entities/buildings/','data/entities/misc/','data/entities/projectiles/')) and p.endswith('/'+k+'.xml')]
 if not options:continue
 path=min(options,key=lambda x:(x.count('/'),len(x)))
 try:m=model(path)
 except Exception as e:print(k,str(e)[:72]);continue
 if m.get('hp',0)>0:result[k]=dict(m,path=path)
print(len(result))

for m in result.values():
 del m['path']
 m.pop('fire_probability_of_ignition',None)
assert result['boss_alchemist']['projectile']==.3 and result['boss_alchemist']['hp']==40
Path('assets/journal/NoitaDefense.json').write_text(json.dumps(result,sort_keys=True,indent=2)+'\n','utf8')
