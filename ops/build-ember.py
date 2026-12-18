"""Build Ariadne Ember from the bundled OFL release with fontTools."""
from pathlib import Path
from io import BytesIO
from zipfile import ZipFile, ZIP_DEFLATED
from fontTools.ttLib import TTFont
from fontTools.pens.recordingPen import RecordingPen
from fontTools.pens.t2CharStringPen import T2CharStringPen
from hashlib import sha256

root=Path(__file__).resolve().parents[1]/'assets/fonts'
src=ZipFile(next(root.glob('FusionPixel*.zip')))
font=TTFont(BytesIO(src.read(next(x for x in src.namelist() if x.endswith('.otf')))),recalcTimestamp=False)
import sys
family=sys.argv[1] if len(sys.argv)>1 else 'Ember'
bevel,spacing,scale,slant={
    'Ember':(19,42,1,0), 'Summit':(40,54,1.04,.09),
    'Mercy':(0,90,1.03,0), 'Rune':(33,55,.93,0),
    'Thorn':(47,58,.89,.035)
}[family]
name='Ariadne '+family
file='Ariadne'+family
cff=font['CFF '].cff
top=cff.topDictIndex[0]
glyphs=font.getGlyphSet()
def inset(a,b):
    # Keep the 100-unit pixel grid. Bevel only the ends of each segment.
    length=max(abs(b[0]-a[0]),abs(b[1]-a[1]))
    return tuple(round(x+(y-x)*min(.48,bevel/max(1,length))) for x,y in zip(a,b))
for key in font.getGlyphOrder():
    record=RecordingPen()
    glyphs[key].draw(record)
    if any(op not in ('moveTo','lineTo','closePath') for op,_ in record.value):continue
    width,left=font['hmtx'][key]
    if width:width=round(width*scale)+spacing
    font['hmtx'][key]=(width,left)
    pen=T2CharStringPen(width-top.Private.nominalWidthX,None)
    points=[]
    for op,args in record.value:
        if op!='closePath':
            x,y=args[0]
            points.append((round(x*scale+y*slant),y))
            continue
        if len(points)>1 and points[-1]==points[0]:points.pop()
        for i,pt in enumerate(points):
            (pen.moveTo if i==0 else pen.lineTo)(inset(pt,points[i-1]))
            if bevel:pen.lineTo(inset(pt,points[(i+1)%len(points)]))
        pen.closePath()
        points=[]
    top.CharStrings[key]=pen.getCharString(top.Private,cff.GlobalSubrs)
cff.fontNames=[file+'-Regular']
top.FamilyName=top.FullName=name
for rec in font['name'].names:
    value={1:name,3:file+' 1.0',4:name,6:cff.fontNames[0],16:name,18:name}.get(rec.nameID)
    if value:rec.string=value.encode(rec.getEncoding())
out=BytesIO()
font.save(out)
with ZipFile(root/(file+'.zip'),'w',ZIP_DEFLATED) as dest:
    for item in src.namelist():
        if not item.endswith('.otf'):dest.writestr(item,src.read(item))
    dest.writestr(file+'.otf',out.getvalue())
print(sha256(out.getvalue()).hexdigest().upper())
