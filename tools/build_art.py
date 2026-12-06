#!/usr/bin/env python3
"""Tiptoe Tricks art pipeline (same idea as stealth-top tools/chars/build_chars.py, bright house theme).
Painted part sheets in tools/src (flat magenta background) -> keyed, rotated so 'front' faces +x, cropped, scaled to PPU
px per world unit, soft drop-shadow variants for props, shelf-packed into Assets/Resources/art/atlas.png + art.json.
Also writes tileable procedural floor textures (wood, tile, carpet, grass...) to Assets/Resources/art/floor_*.png.
art.json parts[name] = {x,y,w,h (atlas px, y from top), sw,sh (world units), px,py (pivot 0-1, y from bottom)}"""
import json, os, numpy as np
from PIL import Image, ImageFilter, ImageDraw
from scipy import ndimage as ndi
R = '/workspace/tiptoe-tricks'; SRC = R + '/tools/src/'; OUT = R + '/Assets/Resources/art/'; PPU = 160; PAD = 6
os.makedirs(OUT, exist_ok=True)
def key(im):
    a = np.asarray(im.convert('RGB')).astype(np.float32); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    sp = np.minimum(r, b) - g; bg = sp > 60; near = ndi.binary_dilation(bg, iterations=6)
    soft = np.clip(1 - (sp - 10) / (60 - 10), 0, 1); al = np.where(bg, 0., np.where(near, soft, 1.))
    ds = np.clip(sp, 0, None) * near; a[..., 0] -= ds * .9; a[..., 2] -= ds * .9           # de-spill magenta fringes
    return Image.fromarray(np.dstack([np.clip(a, 0, 255), al * 255]).astype(np.uint8), 'RGBA')
_sheets = {}
def sheet(n):
    if n not in _sheets: _sheets[n] = key(Image.open(SRC + n))
    return _sheets[n]
def crop_alpha(im):
    bb = im.getchannel('A').point(lambda v: 255 if v > 12 else 0).getbbox(); return im.crop(bb) if bb else im
P = {}
def part(name, sh, box, rot, size, piv=(.5, .5), shadow=False, squash=None, flip=False):
    P[name] = dict(sh=sh, box=box, rot=rot, size=size, piv=piv, shadow=shadow, squash=squash, flip=flip)
# ---------------- characters (front = +x). size = longest side in world units (1 unit ~ 1 m)
part('pip_head', 'parts_pip.jpg', (176, 112, 378, 393), 90, .34)
part('pip_torso', 'pip_torso_top.jpg', (142, 170, 555, 445), 90, .5, squash=('x', .72))   # overhead shoulders, hood on the back (no front pocket)
part('pip_arm', 'parts_pip.jpg', (116, 482, 449, 590), 0, .40, (.06, .5))
part('pip_shoe', 'parts_pip.jpg', (610, 688, 702, 905), 90, .21)
part('crab_head', 'parts_crabtree.jpg', (170, 158, 383, 386), 90, .36)
part('crab_torso', 'parts_crabtree.jpg', (532, 114, 934, 416), 90, .74, squash=('x', .74))
part('crab_arm', 'parts_crabtree.jpg', (118, 488, 477, 604), 0, .48, (.06, .5))
part('crab_shoe', 'parts_crabtree.jpg', (129, 716, 430, 859), 0, .25)
part('dog_body', 'parts_biscuit.jpg', (71, 75, 497, 331), 0, .62)
part('dog_head', 'parts_biscuit.jpg', (612, 64, 894, 333), 0, .32)
part('dog_paw', 'parts_biscuit.jpg', (146, 412, 400, 542), 0, .17, (.1, .5))
part('dog_sleep', 'parts_biscuit.jpg', (97, 636, 441, 941), 0, .62, shadow=True)
part('dog_bed', 'parts_biscuit.jpg', (554, 613, 939, 950), 0, .9, shadow=True)
# ---------------- props (sheet 'back' at the top of the image -> stays at +y / against the wall)
K = 'props_kitchen.jpg'; L = 'props_living.jpg'
part('counter_sink', K, (70, 121, 498, 341), 0, 2.5, shadow=True)
part('stove', K, (517, 139, 703, 342), 0, .95, shadow=True)
part('fridge', K, (744, 77, 928, 372), 0, 1.25, shadow=True)
part('table_round', K, (145, 378, 444, 656), 0, 1.35, shadow=True)
part('chair', K, (508, 394, 640, 627), 0, .78, shadow=True)
part('plant_fig', K, (147, 660, 321, 880), 0, .72, shadow=True)
part('rug_runner', K, (341, 724, 676, 876), 0, 2.0)
part('counter_toast', K, (699, 692, 924, 888), 0, 1.15, shadow=True)
part('sofa', L, (15, 46, 418, 254), 0, 2.4, shadow=True)
part('armchair', L, (420, 35, 634, 257), 0, 1.05, shadow=True)
part('tv_console', L, (642, 70, 1001, 236), 0, 2.0, shadow=True)
part('rug_round', L, (588, 254, 976, 639), 0, 2.7)
part('coffee_table', L, (62, 315, 374, 513), 0, 1.3, shadow=True)
part('bookshelf', L, (138, 544, 261, 966), 0, 2.1, shadow=True)
part('plant_monstera', L, (358, 647, 631, 898), 0, 1.0, shadow=True)
part('floor_lamp', L, (727, 696, 886, 908), 0, .6, shadow=True)

B = 'props_bath.jpg'
part('bathtub', B, (38, 78, 378, 324), 0, 1.6, shadow=True)
part('toilet', B, (433, 63, 588, 332), 0, .72, shadow=True)
part('vanity', B, (678, 81, 969, 319), 0, 1.05, shadow=True)
part('shower', B, (77, 387, 321, 632), 0, 1.0, shadow=True)
part('rug_bathmat', B, (385, 399, 641, 625), 0, .8)
part('basket', B, (692, 388, 956, 625), 0, .62, shadow=True)
part('towel_rail', B, (95, 674, 288, 930), 0, .62, shadow=True)
part('fern', B, (375, 668, 636, 922), 0, .6, shadow=True)
part('soapdish', B, (711, 726, 933, 905), 0, .28, shadow=True)
D = 'props_bed.jpg'
part('bed_double', D, (58, 21, 347, 381), 0, 2.1, shadow=True)
part('nightstand_clock', D, (421, 80, 621, 306), 0, .55, shadow=True)
part('nightstand_book', D, (731, 113, 924, 308), 0, .55, shadow=True)
part('wardrobe', D, (90, 403, 274, 700), 0, 1.25, shadow=True)
part('dresser', D, (363, 399, 667, 654), 0, 1.25, shadow=True)
part('rug_oval', D, (693, 428, 987, 650), 0, 2.0)
part('slippers', D, (99, 744, 276, 938), 0, .42, shadow=True)
part('armchair_mustard', D, (397, 698, 628, 954), 0, .95, shadow=True)
part('hamper', D, (739, 716, 924, 952), 0, .55, shadow=True)
Kd = 'props_kids.jpg'
part('bed_kid', Kd, (51, 18, 286, 377), 0, 1.9, shadow=True)
part('toychest', Kd, (377, 34, 613, 365), 0, .95, shadow=True)
part('drums', Kd, (667, 63, 999, 363), 0, 1.4, shadow=True)
part('kids_desk', Kd, (31, 420, 311, 655), 0, 1.05, shadow=True)
part('rug_road', Kd, (347, 396, 641, 672), 0, 1.8)
part('blocks', Kd, (682, 413, 972, 655), 0, .8)
part('teddy', Kd, (54, 685, 264, 944), 0, .48, shadow=True)
part('toys', Kd, (332, 748, 642, 915), 0, .75, shadow=True)
part('beanbag', Kd, (694, 713, 960, 947), 0, .9, shadow=True)
Dn = 'props_dining.jpg'
part('dining_table', Dn, (48, 74, 407, 296), 0, 2.4, shadow=True)
part('dining_chair', Dn, (466, 70, 594, 282), 0, .66, shadow=True)
part('sideboard', Dn, (682, 88, 961, 274), 0, 1.6, shadow=True)
part('console', Dn, (76, 361, 347, 545), 0, 1.3, shadow=True)
part('rug_hall', Dn, (444, 330, 607, 630), 0, 2.4)
part('shoe_rack', Dn, (698, 386, 945, 566), 0, 1.0, shadow=True)
part('umbrellas', Dn, (109, 664, 271, 913), 0, .5, shadow=True)
part('clock_grand', Dn, (470, 650, 572, 966), 0, .8, shadow=True)
part('coat_stand', Dn, (731, 652, 892, 953), 0, .7, shadow=True)
U = 'props_utility.jpg'
part('washer', U, (117, 81, 278, 298), 0, .72, shadow=True)
part('dryer', U, (418, 81, 578, 298), 0, .72, shadow=True)
part('ironing', U, (663, 126, 960, 226), 0, 1.4, shadow=True)
part('drying_rack', U, (66, 400, 346, 575), 0, 1.3, shadow=True)
part('laundry_shelf', U, (423, 388, 578, 576), 0, .8, shadow=True)
part('car', U, (711, 291, 887, 620), 0, 3.9, shadow=True)
part('workbench', U, (80, 707, 352, 861), 0, 1.7, shadow=True)
part('mower', U, (418, 644, 576, 917), 0, .95, shadow=True)
part('bike', U, (736, 645, 886, 943), 0, 1.5, shadow=True)
G = 'props_garden.jpg'
part('lounger', G, (132, 58, 262, 334), 0, 1.9, shadow=True)
part('bbq', G, (400, 102, 608, 297), 0, .85, shadow=True)
part('parasol', G, (689, 69, 946, 325), 0, 1.9, shadow=True)
part('flowerbed', G, (110, 386, 282, 627), 0, 1.6, shadow=True)
part('gnome', G, (454, 419, 559, 568), 0, .36, shadow=True)
part('sprinkler', G, (740, 436, 894, 591), 0, .45, shadow=True)
part('pool', G, (82, 690, 313, 920), 0, 1.7, shadow=True)
part('hedge', G, (394, 694, 616, 918), 0, 1.1, shadow=True)
part('bench', G, (748, 675, 878, 937), 0, 1.5, shadow=True)
# ---------------- item icons (4x3 grid cells, 288 px)
IA = ['whoopee', 'mustard', 'pepper', 'glue', 'soap', 'clingfilm', 'dye', 'hotsauce', 'spider', 'marbles', 'pinksock', 'itch']
IB = ['wrench', 'gnome', 'treats', 'mouse', 'foam', 'tape', 'record', 'drumsticks', 'duck', 'batteries', 'popper', 'bell']
for sh, names in (('items_a.jpg', IA), ('items_b.jpg', IB)):
    for i, n in enumerate(names):
        c, r = i % 4, i // 4; part('it_' + n, sh, (c * 288 + 4, r * 288 + 4, c * 288 + 284, r * 288 + 284), 0, .62)

def shadow_of(im, blur):
    a = im.getchannel('A'); pad = blur * 3
    big = Image.new('L', (im.width + pad * 2, im.height + pad * 2), 0); big.paste(a, (pad, pad))
    big = big.filter(ImageFilter.GaussianBlur(blur)); s = Image.new('RGBA', big.size, (20, 12, 6, 0)); s.putalpha(big.point(lambda v: int(v * .85)))
    return s, pad
def build():
    imgs, meta_extra = {}, {}
    for n, s in P.items():
        im = sheet(s['sh']).crop(s['box'])
        if s['rot']: im = im.rotate(s['rot'], expand=True, resample=Image.BICUBIC)
        im = crop_alpha(im)
        if s['squash']: ax, k = s['squash']; im = im.resize((max(1, int(im.width * k)), im.height) if ax == 'x' else (im.width, max(1, int(im.height * k))), Image.LANCZOS)
        Lm = max(im.size); k = s['size'] * PPU / Lm; im = im.resize((max(2, round(im.width * k)), max(2, round(im.height * k))), Image.LANCZOS)
        imgs[n] = im; meta_extra[n] = (s['size'], s['piv'])
        if s['shadow']:
            blur = max(4, int(PPU * .05)); sh, pad = shadow_of(im, blur); imgs[n + '_sh'] = sh
            Ls = max(sh.size) / PPU; meta_extra[n + '_sh'] = (Ls, (.5, .5))
    order = sorted(imgs, key=lambda n: -imgs[n].height); W = 4096; HMAX = 4096; pages = [[]]; x = y = 0; rowh = 0; pos = {}
    for n in order:
        im = imgs[n]
        if x + im.width + PAD > W: x = 0; y += rowh + PAD; rowh = 0
        if y + im.height > HMAX: pages.append([]); x = y = 0; rowh = 0
        pos[n] = (len(pages) - 1, x, y); pages[-1].append(n); x += im.width + PAD; rowh = max(rowh, im.height)
    meta = {'ppu': PPU, 'pages': [], 'parts': {}}
    for pi, names in enumerate(pages):
        H = max(pos[n][2] + imgs[n].height for n in names); H2 = 1
        while H2 < H: H2 *= 2
        atlas = Image.new('RGBA', (W, H2), (0, 0, 0, 0))
        for n in names:
            _, px, py = pos[n]; im = imgs[n]; atlas.paste(im, (px, py)); size, piv = meta_extra[n]
            meta['parts'][n] = {'pg': pi, 'x': px, 'y': py, 'w': im.width, 'h': im.height, 'sw': round(im.width / PPU, 4), 'sh': round(im.height / PPU, 4), 'px': piv[0], 'py': piv[1]}
        atlas.save(OUT + 'atlas%d.png' % pi, optimize=True); meta['pages'].append(H2)
    json.dump(meta, open(OUT + 'art.json', 'w'), separators=(',', ':'))
    for f in os.listdir(OUT):
        if f.startswith('atlas') and f.endswith('.png') and f[5:-4].isdigit() and int(f[5:-4]) >= len(pages): os.remove(OUT + f)
    if os.path.exists(OUT + 'atlas.png'): os.remove(OUT + 'atlas.png'); os.path.exists(OUT + 'atlas.png.meta') and os.remove(OUT + 'atlas.png.meta')
    W, H2 = W, len(pages)
    print('atlas', W, H2, len(imgs), 'parts')

# ---------------- tileable procedural floors (512 px = 2 world units)
rng = np.random.default_rng(7); N = 512
def wnoise(sig, amp=1.):
    n = rng.standard_normal((N, N)); n = ndi.gaussian_filter(n, sig, mode='wrap'); n /= (n.std() + 1e-6); return n * amp
def save(name, rgb):
    Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), 'RGB').save(OUT + 'floor_' + name + '.png', optimize=True)
def wood(base, dark, plank=36, name='wood'):
    img = np.zeros((N, N, 3)); y = np.arange(N)[:, None]; x = np.arange(N)[None, :]
    rows = N // plank; grain = wnoise((1.5, 40), 1)
    for r in range(rows):
        y0, y1 = r * plank, (r + 1) * plank; off = rng.integers(0, N); seg = rng.choice([256, 512 // 3 + 1, 512])
        tint = rng.uniform(-.12, .12)
        for s in range(0, N, seg):
            t2 = tint + rng.uniform(-.06, .06); xs = (np.arange(N) - off) % N
            m = (xs >= s) & (xs < s + seg)
            col = np.array(base) * (1 + t2); band = img[y0:y1]
            band[:, m] = col
            # end joint
            j = (s + off) % N; img[y0:y1, j:j + 2] = np.array(dark)
        img[y0:y0 + 2] = np.array(dark)
    g = grain[..., None] * 9; fine = wnoise(.8, 4)[..., None]
    rings = (np.sin((x * .05 + wnoise(6, 3)) * 1.0) * 3)[..., None] if False else 0
    img = img + g + fine; save(name, img)
def tiles(c1, c2, grout, ts=64, name='tile', diag=False):
    y, x = np.mgrid[0:N, 0:N]; cx, cy = (x // ts), (y // ts)
    chk = ((cx + cy) % 2 == 0)[..., None]
    img = np.where(chk, np.array(c1, float), np.array(c2, float))
    var = rng.uniform(-6, 6, (N // ts, N // ts)); img = img + np.kron(var, np.ones((ts, ts)))[..., None]
    gx = (x % ts < 2) | (y % ts < 2); img[gx] = grout
    edge = ((x % ts < 5) | (y % ts < 5)) & ~gx; img[edge] = img[edge] * .985 + 2
    img = img + wnoise(1, 2.5)[..., None] + wnoise(20, 3)[..., None]; save(name, img)
def carpet(base, name='carpet'):
    img = np.ones((N, N, 3)) * np.array(base, float); img += wnoise(.7, 7)[..., None] + wnoise(5, 4)[..., None]; save(name, img)
def grass(name='grass'):
    img = np.ones((N, N, 3)) * np.array([112, 160, 74], float)
    img += wnoise(.6, 10)[..., None] * np.array([.6, 1, .4]) + wnoise(14, 9)[..., None] * np.array([.8, 1, .5])
    # little blades
    for _ in range(2500):
        x0, y0 = rng.integers(0, N, 2); l = rng.integers(3, 8); c = rng.uniform(.85, 1.2)
        for i in range(l): img[(y0 + i) % N, (x0 + i // 3) % N] *= c
    save(name, img)
def paving(name='paving'):
    y, x = np.mgrid[0:N, 0:N]; s = 128; row = y // (s // 2); xo = (x + (row % 2) * s // 2) % N
    img = np.ones((N, N, 3)) * np.array([196, 186, 170], float)
    var = rng.uniform(-10, 10, (N // (s // 2), N // s + 1))
    img += var[row, xo // s][..., None]; g = (xo % s < 3) | (y % (s // 2) < 3); img[g] = [150, 140, 126]
    img += wnoise(1, 4)[..., None]; save(name, img)
if __name__ == '__main__':
    build()
    wood([186, 140, 96], [128, 90, 58], 32, 'wood')                  # living room oak
    wood([206, 172, 128], [156, 124, 88], 32, 'wood_light')          # bedroom maple
    tiles([240, 234, 220], [222, 178, 150], [190, 180, 168], 64, 'tile_kitchen')
    tiles([236, 242, 244], [226, 236, 240], [180, 196, 204], 32, 'tile_bath')
    carpet([170, 188, 214], 'carpet_blue'); carpet([214, 186, 160], 'carpet_beige')
    grass(); paving()
    tiles([150, 150, 150], [142, 142, 142], [110, 110, 110], 128, 'concrete')
    tiles([226, 232, 236], [196, 210, 220], [170, 180, 188], 64, 'tile_laundry')
    wood([150, 104, 70], [96, 64, 40], 32, 'wood_dark')
    print('floors ok')
