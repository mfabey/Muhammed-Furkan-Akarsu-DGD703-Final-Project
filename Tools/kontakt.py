import sys, glob, os
from PIL import Image, ImageDraw
kl, cikti = sys.argv[1], sys.argv[2]
ds = sorted(glob.glob(os.path.join(kl, '*.png')))
ds = [d for d in ds if 'kontakt' not in os.path.basename(d)]
S = 6; W = 320; H = 180; E = 14
R = (len(ds) + S - 1) // S
im = Image.new('RGB', (S * W, R * (H + E)), (20, 20, 24)); dr = ImageDraw.Draw(im)
for i, d in enumerate(ds):
    k = Image.open(d).convert('RGB').resize((W, H), Image.LANCZOS)
    x, y = (i % S) * W, (i // S) * (H + E)
    im.paste(k, (x, y + E)); dr.text((x + 3, y + 1), os.path.basename(d)[:-4], fill=(230, 230, 120))
im.save(cikti, quality=88); print(len(ds), im.size)
