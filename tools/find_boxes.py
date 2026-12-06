import sys, numpy as np
from PIL import Image
from scipy import ndimage as ndi
sys.path.insert(0, '.')
from build_art import key
for f in sys.argv[1:]:
    a = np.asarray(key(Image.open('src/' + f)).getchannel('A')) > 40
    a = ndi.binary_dilation(a, iterations=14)
    lab, n = ndi.label(a); objs = ndi.find_objects(lab)
    bx = []
    for i, s in enumerate(objs):
        y0, y1, x0, x1 = s[0].start, s[0].stop, s[1].start, s[1].stop
        if (y1 - y0) * (x1 - x0) < 2500: continue
        bx.append((x0 + 10, y0 + 10, x1 - 10, y1 - 10))
    bx.sort(key=lambda b: (round((b[1] + b[3]) / 2 / 250), b[0]))
    print(f, bx)
