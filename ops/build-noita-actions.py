# Extract static spell metadata from vanilla data.wak without executing Lua.
from pathlib import Path
import re
import struct
import sys

import math
import xml.etree.ElementTree as ET

archive = Path(sys.argv[1])
index = {}
with archive.open('rb') as f:
    _, count, _, _ = struct.unpack('<4I', f.read(16))
    for _ in range(count):
        offset, size, length = struct.unpack('<3I', f.read(12))
        index[f.read(length).decode()] = (offset, size)


def read(path):
    offset, size = index[path]
    with archive.open('rb') as f:
        f.seek(offset)
        return f.read(size)


def field(body, key):
    match = re.search(r'^\s*'+key+r'\s*=\s*"([^"]*)"', body, re.M)
    return match[1].lstrip('$') if match else ''


def stats(body):
    result = {}
    def add(key, value, digits=0, suffix='', signed=False):
        value = round(value, digits)
        if value:
            result[key] = ('+' if signed and value>0 else '') + f'{value:g}' + suffix

    paths = set(re.findall(r'\badd_projectile(?:_trigger_\w+)?\(\s*"([^"]+)"', body))
    if len(paths)==1 and next(iter(paths)) in index:
        # Some vanilla entities repeat attributes (e.g. ball_lightning).
        xml = read(next(iter(paths))).decode('utf8',errors='replace').splitlines()
        for _ in range(8):
            try:
                entity = ET.fromstring('\n'.join(xml))
                break
            except ET.ParseError as error:
                if 'duplicate attribute' not in str(error):
                    entity = ET.Element('Entity')
                    break
                line,col = error.position
                old = xml[line-1]
                xml[line-1] = old[:col]+re.sub(r'^[\w.:-]+\s*=\s*"[^"]*"','',old[col:])
        else:
            entity = ET.Element('Entity')
        shot = entity.find('ProjectileComponent')
        if shot is not None:
            add('damage_projectile',float(shot.get('damage',0))*25,2)
            explosion = entity.find('LightningComponent/config_explosion')
            if explosion is None and any(shot.get(k)=='1' for k in ('on_collision_die','on_death_explode','on_lifetime_out_explode')):
                explosion = shot.find('config_explosion')
            if explosion is not None and float(explosion.get('damage',0))>0:
                add('damage_explosion',float(explosion.get('damage',0))*25)
                add('explosion_radius',float(explosion.get('explosion_radius',0)))
            add('spread_degrees',math.degrees(float(shot.get('direction_random_rad',0))),1,'°')
            if 'speed_min' in shot.attrib and 'speed_max' in shot.attrib:
                add('speed_multiplier',(float(shot.get('speed_min'))+float(shot.get('speed_max')))/2)
            add('bounces',float(shot.get('bounces_left',0)))
    for attr, key, scale, suffix in [
            ('c.damage_projectile_add','damage_projectile',25,''),
            ('c.damage_critical_chance','damage_critical_chance',1,'%'),
            ('c.spread_degrees','spread_degrees',1,'°'),
            ('c.fire_rate_wait','fire_rate_wait',1/60,' 秒'),
            ('current_reload_time','reload_time',1/60,' 秒')]:
        ref = re.escape(attr)
        changes = re.findall(r'^\s*'+ref+r'\s*=\s*'+ref+r'\s*([+-])\s*([\d.]+)\s*$',body,re.M)
        if len(changes)==1:
            sign,amount = changes[0]
            add(key,float(sign+amount)*scale,2,suffix,True)
    return ';'.join(k+'='+v for k,v in result.items())


source = read('data/scripts/gun/gun_actions.lua').decode()
source = re.sub(r'--\[\[.*?\]\]', '', source, flags=re.S)
source = re.sub(r'--[^\n]*', '', source)
parts = re.split(r'^\s*id\s*=\s*"(\w+)"', source, flags=re.M)
rows = {}
for spell, body in zip(parts[1::2], parts[2::2]):
    kind = re.search(r'\btype\s*=\s*ACTION_TYPE_(\w+)', body)
    if not kind:
        continue
    mana = re.search(r'^\s*mana\s*=\s*(-?\d+)\s*,', body, re.M)
    cost = mana[1] if mana else '10'  # gun.lua ACTION_MANA_DRAIN_DEFAULT
    draws = re.findall(r'\bdraw_actions\(\s*(\d+)\s*,', body)
    triggers = re.findall(r'add_projectile_trigger_(\w+)\([^)\n]+,\s*(\d+)\s*\)', body)
    mode, draw = 'stop', '0'
    if len(triggers)==1 and not draws:
        mode, draw = triggers[0]
    elif len(draws)==1 and not triggers:
        mode, draw = 'draw', draws[0]
    if (kind[1]=='OTHER' or spell.startswith(('IF_', 'RANDOM_', 'ADD_', 'ALL_', 'DIVIDE_'))
            or spell in {'RESET','DUPLICATE','BURST_X'} or len(draws)+len(triggers)>1
            or 'draw_shot(' in body or 'draw_action(' in body):
        mode, draw = 'dynamic', '0'
    rows[spell] = '\t'.join((spell,kind[1],cost,mode,draw,field(body,'description'),
                              field(body,'sprite'),stats(body) or '-',field(body,'name')))
if len(rows)<350:
    raise ValueError('Unexpected action format')
target = Path(__file__).resolve().parents[1]/'assets/journal/NoitaActions.tsv'
target.write_bytes(('\n'.join(rows[k] for k in sorted(rows))+'\n').encode())
