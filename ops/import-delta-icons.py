"""Read GameMaker sprite frames from a local DELTARUNE installation.
Usage: py -3 ops/import-delta-icons.py <chapter5_windows/data.win>
No game files are modified. Raw RGBA frames stay in the ignored runtime cache.
"""
import bz2
import struct
import sys
from pathlib import Path

def signed(v, bits):
    mask = 1 << (bits - 1)
    return ((v & (2*mask-1)) ^ mask) - mask

# GameMaker's QOI variant, see UndertaleModLib/Util/QoiConverter.cs.
def unpack(blob, total):
    if blob[:4] != b'fioq' or total > 16777216:
        raise ValueError('Unexpected texture format')
    stream = iter(blob[12:])
    palette = [bytes(4)] * 64
    pixel = bytes([0, 0, 0, 255])
    buf = bytearray()
    while len(buf) < total*4:
        op = next(stream)
        run = 1
        if op < 64:
            pixel = palette[op]
        elif op < 128:
            run = (op & 31)+1 if op < 96 else 33+((op & 31)<<8)+next(stream)
        elif op >= 240:
            pixel = bytes(next(stream) if op & (8>>i) else c for i,c in enumerate(pixel))
        else:
            if op < 192:
                delta = (signed(op>>4,2), signed(op>>2,2), signed(op,2), 0)
            elif op < 224:
                b = next(stream)
                delta = (signed(op,5), signed(b>>4,4), signed(b,4), 0)
            else:
                val = op<<16 | next(stream)<<8 | next(stream)
                delta = tuple(signed(val>>i,5) for i in (15,10,5,0))
            pixel = bytes((x+y)&255 for x,y in zip(pixel,delta))
        r,g,b,a = pixel
        palette[(r^g^b^a)&63] = pixel
        buf.extend(pixel*run)
    return buf

def extract(path):
    data = path.read_bytes()
    def u(pos):
        return struct.unpack_from('<I',data,pos)[0]
    chunks = {}
    pos = 8
    while pos < len(data):
        chunks[data[pos:pos+4]] = pos+8
        pos += 8+u(pos+4)
    dest = Path(__file__).resolve().parents[1]/'var/cache/Tale/Icons'
    dest.mkdir(parents=True,exist_ok=True)
    wanted = {'equipchar','dmenu_items','dmenu_equip','treasurebox','savepoint','egg','heart','itemBag','shopicon'}
    monsters = {
        'diamondm_idle': 'Rudinn',
        'heartenemy_overworld': 'Hathy',
        'ponman_idle': 'Ponman',
        'rabbick_enemy': 'Rabbick',
        'blockguy_spared': 'Bloxer',
        'jigsawry_idle': 'Jigsawry',
        'diamond_knight_overworld': 'Rudinn_Ranger',
        'hathyx_idle': 'Head_Hathy',
        'omawaroid_idle': 'Ambyu-Lance',
        'poppup_idle': 'Poppup',
        'tasque_idle': 'Tasque',
        'werewire_idle': 'Werewire',
        'maus_idle': 'Maus',
        'virovirokun_idle': 'Virovirokun',
        'npc_swatchling_down': 'Swatchling',
        'werewerewire_idle': 'Werewerewire',
        'npc_tasquemanager': 'Tasque_Manager',
        'mauswheel_idle': 'Mauswheel',
        'shadowman_idle_a': 'Shadowguy',
        'shutta_idle': 'Shuttah',
        'npc_zapper': 'Zapper',
        'ribbick_Idle': 'Ribbick',
        'watercooler': 'Watercooler',
        'pippins_idle': 'Pippins',
        'elnina_idle': 'Elnina',
        'lanino_idle': 'Lanino',
        'npc_guei': 'Guei',
        'incense_spared': 'Balthizard',
        'bibliox_spare': 'Bibliox',
        'holywater_idle': 'Mizzle',
        'npc_wicabel': 'Wicabel',
        'npc_halo_bat': 'Winglade',
        'npc_organik': 'Organikk',
        'mizzle_idle_large': 'Miss_Mizzle',
        'enemy_floradin': 'Floradinn',
        'leafling_serious_idle': 'Leafling',
        'scarecrow_ow': 'Shi',
        'shinobeetle_spare_alone': 'Shinobeetle',
        'kakaw_idle': 'Kawkaw',
        'scissordancer_idle': 'Sheary',
        'netskie_recruit': 'Netskie',
        'terracotta_walk_right': 'Terakota',
    }
    pages = {}
    for j in range(u(chunks[b'SPRT'])):
        rec = u(chunks[b'SPRT']+4+j*4)
        start = u(rec)
        name = data[start:data.index(0,start)].decode().removeprefix('spr_')
        if name not in wanted and name not in monsters:
            continue
        limit = 1 if name in monsters else 40
        name = monsters.get(name,name)
        for frame in range(min(limit,u(rec+84))):
            ptr = u(rec+88+frame*4)
            x,y,w,h,*_,page = struct.unpack_from('<11H',data,ptr)
            pages.setdefault(page,[]).append((name,frame,x,y,w,h))
    for page,frames in pages.items():
        header = u(chunks[b'TXTR']+4+4*page)
        tex = u(header+24)
        if data[tex:tex+4]!=b'2zoq':
            raise ValueError('Unsupported data.win version')
        width,height = struct.unpack_from('<HH',data,tex+4)
        dec = bz2.BZ2Decompressor()
        blob = dec.decompress(data[tex+12:tex+12+u(header+8)+32],max_length=100000000)
        pixels = unpack(blob,width*height)
        for name,frame,x,y,w,h in frames:
            rgba = b''.join(pixels[(i*width+x)*4:(i*width+x+w)*4] for i in range(y,y+h))
            (dest/f'{name}-{frame}.rgba').write_bytes(struct.pack('<HH',w,h)+rgba)
    print(sum(map(len,pages.values())), 'frames')
if __name__=='__main__':
    extract(Path(sys.argv[1]))
