from pathlib import Path
import json,zipfile
import subprocess,tarfile,sys
base=Path('assets/webview/world')
base.mkdir(parents=True,exist_ok=True)
rev='fd82700a2bfb8e3a73fef93d4d6165942849b9cb'
proc=subprocess.Popen(['git','-C',sys.argv[1],'archive',rev,'README.md','data'],stdout=subprocess.PIPE)
chunks=[]
z=None
with tarfile.open(fileobj=proc.stdout,mode='r|') as tar:
 for f in tar:
  if not f.isfile():continue
  content=tar.extractfile(f).read()
  if z is None or z.fp.tell()+len(content)>48*1024*1024:
   if z:z.close()
   path=base/('world%02d.zip'%len(chunks))
   chunks.append(path)
   z=zipfile.ZipFile(path,'w')
  z.writestr(zipfile.ZipInfo(f.name),content,zipfile.ZIP_DEFLATED,compresslevel=3)
z.close()
assert proc.wait()==0
manifest=Path('ops/deploy/resources.json')
data=json.loads(manifest.read_text('utf-8-sig'))
data={k:v for k,v in data.items() if not k.startswith('WorldPart')}
for i,path in enumerate(chunks):data['WorldPart%02d'%i]=path.as_posix()
manifest.write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n','utf8')
print(len(chunks),sum(f.stat().st_size for f in chunks))
