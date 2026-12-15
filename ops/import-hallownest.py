"""Cache artwork and journal translations from the player's local PC installation.
Usage: python ops/import-hallownest.py "...\Hollow Knight" (UnityPy 1.25.4, pycryptodome).
"""
from pathlib import Path
import sys, re, struct, base64, html
import UnityPy
from Crypto.Cipher import AES

root = Path(__file__).resolve().parents[1]
cache = root / 'var/cache/Hallownest'
cache.mkdir(parents=True, exist_ok=True)
env = UnityPy.load(str(Path(sys.argv[1]) / 'hollow_knight_Data/resources.assets'))
objects = {obj.path_id: obj for obj in env.objects}
sprites = {obj.peek_name(): obj for obj in env.objects if obj.type.name == 'Sprite'}


def language(name):
    text = next(o.read().m_Script for o in env.objects if o.type.name == 'TextAsset' and o.peek_name() == name)
    raw = AES.new(b'UKu52ePUBwetZ9wNX88o54dnfKRu0T1l', AES.MODE_ECB).decrypt(base64.b64decode(text))
    return {k: ' '.join(html.unescape(v).split()) for k,v in re.findall(
        r'<entry name="([^"]+)">(.*?)</entry>', raw.decode('utf8'), re.S)}


zh, en = language('ZH_Journal'), language('EN_Journal')
notes = []
for line in (root / 'assets/maps/HallownestJournal.tsv').read_text(encoding='utf-8-sig').splitlines():
    key, code, _, _, icon, portrait, *_ = line.split('\t')
    for name, suffix in [(icon, ''), (portrait, '-full')]:
        if name in sprites:
            sprites[name].read().image.save(cache / (key + suffix + '.png'))
    notes.append('\t'.join([key] + [lang.get(prefix + code, '') for prefix in ('DESC_', 'NOTE_') for lang in (zh, en)]))
(cache / 'notes.tsv').write_text('\n'.join(notes), encoding='utf8')
sprites['pin_grub_location'].read().image.save(cache / 'grub.png')
for obj in env.objects:
    if obj.type.name != 'GameObject' or obj.peek_name() != 'Charm Icons':
        continue
    for part in obj.read().m_Component:
        raw = part.component.deref().get_raw_data()
        if len(raw) < 520 or struct.unpack_from('<q',raw,40)[0] != sprites['charm_sprite_01'].path_id:
            continue
        for i in range(1,49):
            sprite = objects.get(struct.unpack_from('<q',raw,40+12*i)[0])
            if sprite and sprite.type.name == 'Sprite':
                sprite.read().image.save(cache / ('gotCharm_%d.png' % i))
art = {
    'hasDash':'Inv_0015_dash-cloak', 'hasWalljump':'items__0003_mantis-claw',
    'hasSuperDash':'items__0000_crystal-heart', 'hasDoubleJump':'items__0002_emperor-wings',
    'hasAcidArmour':'items__0001_acid-armour', 'hasShadowDash':'items__0004_shade_cloak',
    'hasKingsBrand':'inv_white_brand','hasDashSlash':'Inv_0021_inv_dash_strike_skill',
    'hasUpwardSlash':'Inv_0022_inv_uppercut_skill','hasCyclone':'Inv_0023_inv_whirlwind_skill',
    'hasLantern':'Lumafly_Lantern0000','hasTramPass':'inv_item__0001_tram_pass',
    'hasQuill':'inv_item__0004_quill','hasPinGrub':'inv_item__0008_jar_col_map',
    'hasDreamNail':'dream_nail_0003_1','dreamNailUpgraded':'dream_nail_0000_4',
    'mothDeparted':'pin_shop_dream_moth','hasGodfinder':'pin_god_seeker',
    'lurienDefeated':'Pin_Watcher','monomonDefeated':'Pin_Teacher','hegemolDefeated':'Pin_Beast',
    'nail1':'nail_upgrade_0002_sharpened_nail','nail2':'nail_upgrade_0001_channel-nail',
    'nail3':'nail_upgrade_03_coil_nail','nail4':'nail_upgrade_0000_pure-nail',
    'colosseum':'pin_colosseum','notch':'Charm_Notch','station':'pin_stag_station',
    'cocoon':'pin_blue_health','smith':'pin_shop_nailsmith',
    'map':'inv_item__0006_area_map','ore':'inv_item__0009_ore','root':'pin_dream_tree',
    'relicsWanderersJournal':'inv_item__0013_wanderers-journal','relicsHallownestSeal':'inv_item__0012_hallownest-seal',
    'relicsKingsIdol':'inv_item__0010_Kings_idol','relicsArcaneEgg':'inv_item__0011_arcane-egg',
    'rancidEggs':'inv_rancid_egg','vesselFragments':'Inv_0031_inv_soul_piece','vessel':'Inventory_soul_vessel_full',
    'hasPinBench':'pin_bench','hasPinSpa':'pin_spa','hasPinTram':'pin_tram_location',
    'hasPinDreamPlant':'pin_dream_tree','hasPinStag':'pin_stag_station','hasPinBlackEgg':'Pin_Black_Egg',
    'hasJournal':'pin_shop_hunter','hasHuntersMark':'pin_shop_hunter','loveKey':'inv_Love_Key'
}
for i, name in enumerate(['0025_spell_fireball','0026_spell_quake','0024_spell_scream']):
    for level in range(2):
        art['spell'+str(2*i+level)]='Inv_'+name+'_01'+('_level2' if level else '')
for key, name in art.items():
    if name in sprites:
        sprites[name].read().image.save(cache / (key+'.png'))

print('Cached %d entries in %s' % (len(notes), cache))