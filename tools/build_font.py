# -*- coding: utf-8 -*-
"""Rebuild Dokuro static font (FOT-NewCinemaAStd-D, sharedassets0 font obj[340])
   by adding Microsoft YaHei glyphs for all Simplified Chinese chars used in
   translation_zh.tsv, enlarging the font atlas to 1024x1024 and rewriting the
   Font Texture (obj[11]).  Run from repo root:  python _mod\tools\build_font.py"""
import struct, os, sys, shutil, math
import numpy as np
from PIL import Image, ImageFont, ImageDraw

# usage: build_font.py <game_root>
#   game_root = Dokuro install dir (contains main.exe, main_Data\, _mod\backup_original\sharedassets0.assets.bak)
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)
ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else r'F:\SteamLibrary\steamapps\common\Dokuro'
FP = os.path.join(ROOT, '_mod', 'font_probe')
ASSET_SRC = os.path.join(ROOT, '_mod', 'backup_original', 'sharedassets0.assets.bak')
ASSET = os.path.join(ROOT, 'main_Data', 'sharedassets0.assets')
TSV = os.path.join(REPO, 'translations', 'translation_zh.tsv')
EXTRA = os.path.join(HERE, 'extra_chars.txt')
if not os.path.exists(TSV):
    TSV = os.path.join(ROOT, '_mod', 'translation_zh.tsv')
if not os.path.exists(EXTRA):
    EXTRA = os.path.join(ROOT, '_mod', 'tools', 'extra_chars.txt')

FONT0 = os.path.join(FP, 'font0.bin')
FONT_TEX = os.path.join(FP, 'fonttex.bin')
FONT0_NEW = os.path.join(FP, 'font0_new.bin')
TEX_NEW = os.path.join(FP, 'fonttex_new.bin')

EM = 19                      # CJK em size in px; original kana adv=19, latin cap height 17
BASELINE = 17.72             # original baseline from line top (px)
YH = r'C:\Windows\Fonts\msyh.ttc'
ATLAS_W = ATLAS_H = 1024
PAD = 2

# ---------------------------------------------------------------- helpers
def parse_font(b):
    n = struct.unpack_from('<I', b, 0)[0]
    name = b[4:4+n].decode('ascii')
    base = (4 + n + 3) & ~3
    hdr = b[base:base+0x50]
    pos = base + 0x50
    recs = []
    while pos + 44 <= len(b):
        idx = struct.unpack_from('<i', b, pos)[0]
        if not (0x20 <= idx <= 0xFFFF):
            break
        f = struct.unpack_from('<10f', b, pos + 4)
        recs.append((idx, f))
        pos += 44
    tail = b[pos:]
    return name, b[:base], hdr, recs, tail

def load_tex(b):
    n = struct.unpack_from('<I', b, 0)[0]
    base = (4 + n + 3) & ~3          # 16 for "Font Texture"
    w, h, size, fmt = struct.unpack_from('<4i', b, base)
    hdr_len = 72                      # 16-byte name + 56-byte header
    data = b[hdr_len:]
    assert w*h == size and fmt == 1 and len(data) == size, (w, h, size, fmt, len(data), len(b))
    return b[:hdr_len], w, h, data

def set_tex(hdr, w, h, size):
    hdr = bytearray(hdr)
    struct.pack_into('<3i', hdr, struct.unpack_from('<I', hdr, 0)[0] + 0)  # no-op keep
    return hdr

def ensure_probe():
    """Extract raw font (obj[340]) and Font Texture (obj[11]) from the user's own sharedassets0.assets backup."""
    if os.path.exists(FONT0) and os.path.exists(FONT_TEX):
        return
    os.makedirs(FP, exist_ok=True)
    data = open(ASSET_SRC, 'rb').read()
    data_off = struct.unpack_from('>I', data, 0xC)[0]
    def cut(i):
        p = 0x28 + i * 20
        off, size, tid = struct.unpack_from('<3I', data, p + 8)
        return data[data_off + off: data_off + off + size]
    open(FONT0, 'wb').write(cut(340))
    open(FONT_TEX, 'wb').write(cut(11))
    print('extracted font0.bin / fonttex.bin from', ASSET_SRC)

# ---------------------------------------------------------------- load fonts
ensure_probe()
f0 = open(FONT0, 'rb').read()
name0, namepart0, hdr0, recs0, tail0 = parse_font(f0)
print('font0:', name0, 'records', len(recs0), 'tail', len(tail0), 'hdr+recs end', len(namepart0) + len(hdr0) + 44*len(recs0))
tex = open(FONT_TEX, 'rb').read()
tex_hdr, tw, th, tdata = load_tex(tex)
old_atlas = np.frombuffer(tdata, dtype=np.uint8).reshape(th, tw)
print('old atlas', tw, th)

# ---------------------------------------------------------------- needed chars
texts = []
for ln in open(TSV, encoding='utf-8'):
    p = ln.rstrip('\n').split('\t')
    if len(p) >= 3:
        texts.append(p[2].replace('\\n', '\n'))
needed = set()
if os.path.exists(EXTRA):
    for ch in open(EXTRA, encoding='utf-8').read():
        if ch not in '\r\n\t ':
            needed.add(ch)
for t in texts:
    for ch in t:
        if ch not in '\r\n':
            needed.add(ch)
orig_codes = {c for c, _ in recs0}
new_chars = sorted(c for c in needed if ord(c) not in orig_codes)
print('tsv texts', len(texts), 'unique chars', len(needed), 'new CJK chars', len(new_chars))

# ---------------------------------------------------------------- render new glyphs
font = ImageFont.truetype(YH, EM, index=0)
def render(ch):
    img = Image.new('L', (96, 96), 0)
    d = ImageDraw.Draw(img)
    d.text((24, 48), ch, font=font, fill=255, anchor='ls')
    a = np.array(img)
    ys, xs = np.where(a > 0)
    if len(xs) == 0:
        return None
    x0, x1, y0, y1 = int(xs.min()), int(xs.max()), int(ys.min()), int(ys.max())
    crop = a[y0:y1+1, x0:x1+1].copy()
    adv = int(round(font.getlength(ch)))
    return crop, x0 - 24, 48 - y0, y1 - 48, adv

# tofu reference for missing-glyph detection
tofu_ref = render('\uFFFE')
new_glyphs = []   # (code, bitmap(np), f4, f5, f6, f7, f8)
bad = []
for ch in new_chars:
    r = render(ch)
    if r is None:
        bad.append((ch, 'empty')); continue
    crop, left, asc, desc, adv = r
    if crop.shape[1] <= 0 or crop.shape[0] <= 0:
        bad.append((ch, 'zero')); continue
    if adv <= 0:
        adv = int(crop.shape[1] + left)
    new_glyphs.append((ord(ch), crop, left, asc, desc, adv))
print('new glyphs ok', len(new_glyphs), 'bad', bad[:20], '...' if len(bad) > 20 else '')
hs = [g[1].shape[0] for g in new_glyphs]; ws = [g[1].shape[1] for g in new_glyphs]
advs = [g[5] for g in new_glyphs]
print('ink h min/max/mean', min(hs), max(hs), round(sum(hs)/len(hs), 2), 'w', min(ws), max(ws), 'adv', min(advs), max(advs))

# ---------------------------------------------------------------- items to pack: original + new
items = []   # dict: code, src('orig'|'new'), w,h, data, rect info
for c, fs in recs0:
    u, v, sw, sh = fs[0], fs[1], fs[2], fs[3]
    W = int(round(abs(sw) * 512)); H = int(round(abs(sh) * 512))
    x = int(round(u * 512)); y = int(round(v * 512)) - H
    if W > 0 and H > 0:
        data = old_atlas[y:y+H, x:x+W].copy()
    else:
        data = None
    items.append(dict(code=c, src='orig', w=W, h=H, data=data, fs=fs))
if 0x20 not in {c for c, _ in recs0}:
    # original font has no ASCII space record (only U+00A0 with adv 6); add a blank space glyph
    items.append(dict(code=0x20, src='new', w=0, h=0, data=None, f4=0.0, f5=-BASELINE, f6=0.0, f7=0.0, f8=6.0, f9=0.0))
for c, crop, left, asc, desc, adv in new_glyphs:
    items.append(dict(code=c, src='new', w=int(crop.shape[1]), h=int(crop.shape[0]), data=crop,
                      f4=float(left), f5=float(asc) - BASELINE, f6=float(crop.shape[1]),
                      f7=float(-crop.shape[0]), f8=float(adv), f9=0.0))

# pack: by height desc, shelf
order = sorted(range(len(items)), key=lambda i: (-items[i]['h'], -items[i]['w'], items[i]['code']))
atlas = np.zeros((ATLAS_H, ATLAS_W), dtype=np.uint8)
pos = {}
cx = 0; cy = 0; rowH = 0
for i in order:
    it = items[i]
    if it['w'] <= 0 or it['h'] <= 0:
        pos[i] = (0, 0); continue
    if cx + it['w'] + PAD > ATLAS_W:
        cx = 0; cy += rowH + PAD; rowH = 0
    if cy + it['h'] + PAD > ATLAS_H:
        print('ATLAS OVERFLOW at', i, it['code'], it['w'], it['h']); sys.exit(1)
    pos[i] = (cx, cy)
    atlas[cy:cy+it['h'], cx:cx+it['w']] = it['data']
    cx += it['w'] + PAD
    rowH = max(rowH, it['h'])
used_h = cy + rowH + PAD
print('atlas used', cx, 'rows to', used_h)

# ---------------------------------------------------------------- build new font binary
recs_out = []
for i, it in enumerate(items):
    x, y = pos[i]
    w, h = it['w'], it['h']
    if it['src'] == 'orig':
        fs = list(it['fs'])
        if w > 0 and h > 0:
            fs[0] = x / ATLAS_W
            fs[1] = (y + h) / ATLAS_H
            fs[2] = w / ATLAS_W if fs[2] >= 0 else -w / ATLAS_W
            fs[3] = (-h / ATLAS_H) if fs[3] < 0 else (h / ATLAS_H)
            # original f3 is always negative for non-empty glyphs; keep sign as in original
        recs_out.append((it['code'], fs))
    else:
        f0v = x / ATLAS_W
        f1v = (y + h) / ATLAS_H
        f2v = w / ATLAS_W
        f3v = -h / ATLAS_H
        recs_out.append((it['code'], [f0v, f1v, f2v, f3v, it['f4'], it['f5'], it['f6'], it['f7'], it['f8'], it['f9']]))

recs_out.sort(key=lambda r: r[0])
hdr_new = bytearray(hdr0)
struct.pack_into('<i', hdr_new, 0x20, len(recs_out) + 1)   # old: 656 for 655 records
body = bytearray()
for c, fs in recs_out:
    body += struct.pack('<i', c) + struct.pack('<10f', *fs)
font_new = bytes(namepart0) + bytes(hdr_new) + bytes(body) + tail0
print('new font bytes', len(font_new), 'records', len(recs_out))

# new texture object binary
n0 = struct.unpack_from('<I', tex_hdr, 0)[0]
tb = (4 + n0 + 3) & ~3
thdr = bytearray(tex_hdr)
struct.pack_into('<4i', thdr, tb, ATLAS_W, ATLAS_H, ATLAS_W*ATLAS_H, 1)
struct.pack_into('<i', thdr, 0x44, ATLAS_W*ATLAS_H)   # image-data byte count read by the engine
tex_new = bytes(thdr) + atlas.tobytes()

open(FONT0_NEW, 'wb').write(font_new)
open(TEX_NEW, 'wb').write(tex_new)
Image.fromarray(atlas, 'L').save(os.path.join(FP, 'atlas_new.png'))

# ---------------------------------------------------------------- patch sharedassets0.assets
data = open(ASSET_SRC, 'rb').read()
file_size = struct.unpack_from('>I', data, 4)[0]
data_off = struct.unpack_from('>I', data, 0xC)[0]
assert file_size == len(data), (file_size, len(data))
# object table
TEX_ENTRY, FONT_ENTRY = 11, 340
def ent(i):
    p = 0x28 + i*20
    pid = struct.unpack_from('<Q', data, p)[0]
    off, size, tid = struct.unpack_from('<3I', data, p+8)
    return pid, off, size, tid, p
print('tex entry', ent(TEX_ENTRY), 'font entry', ent(FONT_ENTRY))
N_ENTRIES = 341
entries = [ent(i) for i in range(N_ENTRIES)]
# gap check
abs_off = sorted((data_off + e[1], e[2], i) for i, e in enumerate(entries))
pos_end = data_off
for a, s, i in abs_off:
    pos_end = max(pos_end, a+s)
print('data end', pos_end, 'file', len(data))
tex_abs = data_off + entries[TEX_ENTRY][1]; tex_sz = entries[TEX_ENTRY][2]
font_abs = data_off + entries[FONT_ENTRY][1]; font_sz = entries[FONT_ENTRY][2]
assert tex_abs + tex_sz <= font_abs
assert data[tex_abs:tex_abs+16] == (struct.pack('<I', 12) + b'Font Texture')
assert data[font_abs:font_abs+4] == struct.pack('<I', 19)
assert font_abs + font_sz == len(data), (font_abs, font_sz, len(data))
# objects whose data starts after the texture must shift; verify no object lies inside the replaced tex/font ranges
for i, (pid, off, size, tid, p) in enumerate(entries):
    a = data_off + off
    if a < tex_abs < a + size or a < font_abs < a + size:
        raise SystemExit('object %d overlaps replaced region' % i)
    if tex_abs + tex_sz > a > tex_abs:
        print('WARN object %d lies inside old tex area' % i)

delta_tex = len(tex_new) - tex_sz
delta_font = len(font_new) - font_sz
new_data = data[:tex_abs] + tex_new + data[tex_abs+tex_sz:font_abs] + font_new + data[font_abs+font_sz:]
nd = bytearray(new_data)
# update object table
for i, (pid, off, size, tid, p) in enumerate(entries):
    if i == TEX_ENTRY:
        struct.pack_into('<I', nd, p+12, len(tex_new))
    elif i == FONT_ENTRY:
        struct.pack_into('<I', nd, p+12, len(font_new))
        struct.pack_into('<I', nd, p+8, off + delta_tex)
    elif data_off + off > tex_abs:
        struct.pack_into('<I', nd, p+8, off + delta_tex)
struct.pack_into('>I', nd, 4, len(nd))
outp = os.path.join(FP, 'sharedassets0.new')
open(outp, 'wb').write(nd)
print('new asset size', len(nd), 'delta', len(nd) - len(data), '->', outp)
print('objects shifted:', sum(1 for i, e in enumerate(entries) if i not in (TEX_ENTRY, FONT_ENTRY) and data_off + e[1] > tex_abs))
