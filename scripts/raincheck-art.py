"""Draws the pictures on RainCheck's lobby button into RainCheck/art, which scripts/build.ps1 puts inside the dll.
    python scripts/raincheck-art.py

Run it again when a game update adds a stage. The names are in Nasalization, whose licence allows finished pictures of words but
not the font itself, so it is read from this PC and never kept here, and each name stays one whole picture. The numbers are in
Orbitron, which is free to share. Sizes are in the pixels of a 4K screen, where the button is 508 by 128, drawn at four times that. The mod
cuts them to the pixels of whatever screen it is on.
"""
import glob, html, json, os, re, subprocess, tempfile
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace('\\', '/')
OUT = HERE + '/RainCheck/art/'
GAME = 'D:/Games/Steam/steamapps/common/Risk of Rain 2/Risk of Rain 2_Data/StreamingAssets/Language/en'
EDGE = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'
NASALIZATION = os.environ['LOCALAPPDATA'].replace('\\', '/') + '/Microsoft/Windows/Fonts/Nasalization Rg.otf'

# Tune the look here.
WHITE, BLUE, GREY, YELLOW, RED = '#fff', '#5b93ff', '#b9c1d0', '#ffd873', '#ff8073'
SHADOW = '0 2px 5px #000c'
NAME, NAME_TOP, ROOM = 42, 19, 378      # a stage's name: its size, where it sits, and how wide it may be before it gets smaller
NOTE, NOTE_TOP = 26, 82                 # the line under the logo
LOW, LOW_TOP, ORBITRON = 30, 76, .905   # the stage and time, and Orbitron's size where its letters are as tall as Nasalization's
LOGO_WIDE, LOGO_LINE = 340.8, 70       # the logo: how wide "raincheck" is, and the line it stands on. raindrop is the same size
SCALE, PAD, ROW, WIDE = 4, 12, 72, 640
NOTES = [('Choose A Save', GREY), ('Risk Of Precipitation', '#f1e8ff'), ('ProperSave Will Load', YELLOW), ('CheepSave Will Load', YELLOW), ('Saving Off', RED)]


def stages():
    found = set()
    for path in glob.glob(GAME + '/**/*', recursive=True):
        if not path.endswith(('.txt', '.json')): continue
        for said in re.findall(r'"MAP_[A-Z0-9_]*_(?:TITLE|NAME)"\s*:\s*("(?:[^"\\]|\\.)*")', open(path, encoding='utf-8-sig').read()):
            found.add(json.loads(said).split(': ', 1)[-1])      # one stage's is called _NAME. Without "Hidden Realm: ", as Names.Place does
    return sorted(found)


def spans(words): return ' '.join('<span style="color:%s">%s</span>' % (c, html.escape(w)) for w, c in words)


rows = []
for name in stages():
    w = name.split(' ')
    rows.append(('name', name, spans([(x, BLUE if len(w) > 1 and i == len(w) - 1 else WHITE) for i, x in enumerate(w)])))
for note, colour in NOTES: rows.append(('note', note, spans([(x, colour) for x in note.split(' ')])))
rows.append(('logo', 'raindrop', '<span>rain</span><span style="color:#cfe0ff">drop</span>'))
rows.append(('low', 'Stage', spans([('Stage', GREY)])))
for c in '0123456789:': rows.append(('low', c, spans([(c, GREY)])))

page = '''<!DOCTYPE html><meta charset="utf-8"><style>@font-face{font-family:N;src:url("file:///%s")}@font-face{font-family:O;font-weight:100 900;src:url("file:///%s")}
*{margin:0}html,body{background:transparent;overflow:hidden}.r{position:absolute;left:%dpx;white-space:pre;line-height:1;text-shadow:%s;font-variant-ligatures:none;font-feature-settings:"liga" 0,"clig" 0,"calt" 0}
.name,.note,.logo{font-family:N}.logo{color:#fff}.name{font-size:%dpx}.note{font-size:%dpx}.low{font:500 %spx/1 O}</style>%s<pre id="said" style="display:none"></pre><script>
const sit=(size,font)=>{const c=document.createElement('canvas').getContext('2d');c.font=size+'px '+font;const m=c.measureText('x');return (size-m.fontBoundingBoxAscent-m.fontBoundingBoxDescent)/2+m.fontBoundingBoxAscent};
Promise.all([document.fonts.load('32px N'),document.fonts.load('500 32px O')]).then(()=>{const said=[...document.querySelectorAll('.r')].map(d=>{
 if(d.classList.contains('name'))d.style.fontSize=Math.min(%d,%d*%d/d.getBoundingClientRect().width)+'px';
 let ink=0;if(d.classList.contains('logo')){const c=document.createElement('canvas').getContext('2d');c.font='100px N';const m=c.measureText('raincheck'),s=100*%s/(m.actualBoundingBoxRight+m.actualBoundingBoxLeft);d.style.fontSize=s+'px';ink=-m.actualBoundingBoxLeft*s/100}
 const box=d.getBoundingClientRect(),words=[...d.children].map(s=>s.getBoundingClientRect());
 const size=parseFloat(getComputedStyle(d).fontSize);return{size,ink,line:sit(size,'N'),wide:box.width,cuts:words.slice(1).map((r,i)=>(words[i].right+r.left)/2-box.left)}});
 document.getElementById('said').textContent=JSON.stringify({said,drop:sit(%d,'N')-sit(%s,'O'),space:sit?(()=>{const c=document.createElement('canvas').getContext('2d');c.font='500 %spx O';return c.measureText('Stage ').width})():0})})</script>'''
low = LOW * ORBITRON
page = page % (NASALIZATION, OUT + 'source/Orbitron.ttf', PAD, SHADOW, NAME, NOTE, low,
               ''.join('<div class="r %s" style="top:%dpx">%s</div>' % (kind, i * ROW + (0 if kind == 'logo' else PAD), body) for i, (kind, _, body) in enumerate(rows)), NAME, NAME, ROOM, LOGO_WIDE, LOW, low, low)
work = tempfile.mkdtemp().replace('\\', '/')
open(work + '/page.html', 'w', encoding='utf-8').write(page)


def edge(*what):
    return subprocess.run([EDGE, '--headless=new', '--disable-gpu', '--user-data-dir=' + work + '/edge', '--allow-file-access-from-files', '--hide-scrollbars', '--force-device-scale-factor=%d' % SCALE,
                           '--virtual-time-budget=4000', '--window-size=%d,%d' % (WIDE, len(rows) * ROW), *what, 'file:///' + work + '/page.html'], capture_output=True, timeout=60, stdin=subprocess.DEVNULL).stdout.decode('utf-8', 'replace')


said = json.loads(html.unescape(re.search(r'<pre id="said"[^>]*>(.+?)</pre>', edge('--dump-dom'), re.S).group(1)))
edge('--default-background-color=00000000', '--screenshot=' + work + '/sheet.png')
sheet = Image.open(work + '/sheet.png').convert('RGBA')
assert sheet.size == (WIDE * SCALE, len(rows) * ROW * SCALE), sheet.size

for old in glob.glob(OUT + '*.png') + glob.glob(OUT + '*.jpg'): os.remove(old)
# One line for each picture: its words, its file, how far down the button it goes, how wide it is without its margins, and where
# one word ends and the next begins, all in 4K pixels.
lines = ['# Made by scripts/raincheck-art.py. words|file|top|width|cuts']
used, digits = set(), Image.new('RGBA', (0, 0))
strip, at = [], 0
for i, ((kind, words, _), m) in enumerate(zip(rows, said['said'])):
    cell = sheet.crop((0, i * ROW * SCALE, round((m['wide'] + 2 * PAD) * SCALE), (i + 1) * ROW * SCALE))
    assert cell.getbbox(), words
    if kind == 'low':
        strip.append((words, cell, m['wide'])); continue
    file = re.sub('[^a-z0-9]+', '-', words.lower()).strip('-')
    while file in used: file += '-2'
    used.add(file)
    if kind == 'logo':      # it starts where its r does, as the logo's own picture does
        cell = cell.crop((round(m['ink'] * SCALE), 0, cell.width, cell.height)); m['cuts'] = [c - m['ink'] for c in m['cuts']]; m['wide'] -= m['ink']
    cell.save(OUT + file + '.png', optimize=True)
    top = NOTE_TOP - PAD if kind == 'note' else LOGO_LINE - m['line'] if kind == 'logo' else NAME_TOP + (NAME - m['size']) / 2 - PAD
    lines.append('%s|%s|%.2f|%.2f|%s' % (words, file, top, m['wide'], ','.join('%.2f' % c for c in m['cuts'])))
# "Stage" and the numbers share one picture, a cell each.
sheet = Image.new('RGBA', (sum(c.width for _, c, _ in strip), ROW * SCALE))
for words, cell, wide in strip:
    sheet.paste(cell, (at, 0))
    lines.append('%s|numbers|%.2f|%.2f|%.2f' % (words, LOW_TOP + said['drop'] - PAD, said['space'] if words == 'Stage' else wide, at / SCALE))
    at += cell.width
sheet.save(OUT + 'numbers.png', optimize=True)
open(OUT + 'names.txt', 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')

# The logo, from Chroma's export, 50 tall with 4 of room all round. At three times that, which is nearest to its own size.
logo = Image.open(OUT + 'source/logo.png').convert('RGBA'); logo = logo.crop(logo.getbbox())
logo = logo.resize((round(logo.width / logo.height * 150), 150), Image.LANCZOS)
whole = Image.new('RGBA', (logo.width + 24, 174)); whole.paste(logo, (12, 12)); whole.save(OUT + 'logo.png', optimize=True)

# The drop, 80 tall, with its shadow under it and 16 of room all round.
drop = Image.open(OUT + 'source/drop.png').convert('RGBA'); drop = drop.crop(drop.getbbox()); tall = 80 * SCALE
drop = drop.resize((round(drop.width * tall / drop.height), tall), Image.LANCZOS); m = 16 * SCALE
under = Image.new('L', (drop.width + 2 * m, tall + 2 * m)); under.paste(drop.getchannel('A').point(lambda a: a * 2 // 3), (m, m + 4 * SCALE))
whole = Image.merge('RGBA', [Image.new('L', under.size)] * 3 + [under.filter(ImageFilter.GaussianBlur(7 * SCALE / 2))])
whole.alpha_composite(drop, (m, m)); whole.save(OUT + 'drop.png', optimize=True)

# The paint the drop is made of, for while the menu is open: a photo from Pexels by Graphizy, with its white paper swapped for the
# button's dark grey. blot.png is the shape it spreads in.
paint = Image.open(OUT + 'source/paint.jpg').convert('RGB'); px = paint.load(); grey = (0x29, 0x2b, 0x32)
for y in range(paint.height):
    for x in range(paint.width):
        c = px[x, y]; a = 255 - min(c)
        if not a: px[x, y] = grey; continue
        ink = [255 - (255 - v) * 255 / a for v in c]; a = min(1, a * 1.25 / 255)
        px[x, y] = tuple(round(g + (i - g) * a) for g, i in zip(grey, ink))
paint.save(OUT + 'paint.jpg', quality=90)
Image.open(OUT + 'source/blot.png').save(OUT + 'blot.png', optimize=True)

# A corner, as on the lobby's own boxes: two arms with slanted ends.
big = Image.new('L', (32 * 16, 32 * 16)); ImageDraw.Draw(big).polygon([(x * 16, y * 16) for x, y in ((0, 0), (30, 0), (22, 8), (8, 8), (8, 22), (0, 30))], fill=255)
Image.merge('RGBA', [Image.new('L', (128, 128), 255)] * 3 + [big.resize((128, 128), Image.BOX)]).save(OUT + 'corner.png', optimize=True)
print(len(rows), 'rows,', sum(os.path.getsize(f) for f in glob.glob(OUT + '*.png')) // 1024, 'KB')
