"""布里蒙达之眼（透视）贴图。名字、配色照美术第五批第 1 节 + 第八批 A1；对位按原版 Naked_* 身体估的，等试拍再校。
输出 Textures/MemorialDirector/Overlays/Olho/：
  Veu_{体型}_{方向}.png        羊皮纸淡化层（导演加的：代替“身体和衣服 alpha 35%”，把人压淡）
  Orgaos_{体型}_{方向}.png     器官层（心、两肺、肝、胃、盘曲的肠，器官之间留缝）
  Esqueleto_{体型}_{方向}.png  骨骼层（肋骨、点线脊柱、锁骨、骨盆、头骨）
  状态件 {名}.png / {名}_east.png（Feto、Pus、Verme(+_b)、Intestino_Vermes、Tumor、Estomago_Vazio、Estomago_Cheio、Nervos）
  Fissura_Chapa.png（物品版，1×1 格）、Olho_Contorno.png（地下物描边，白色，导演着淡金 #F0D278）
体型 Male/Female/Thin/Fat/Hulk/Child；方向 south/north/east（west 由导演翻转）。
画布 192×256 = 1.5×2 格（128 px/格），中心对 pawn DrawPos + (0, 0.2)。像素 y = (1.2 - z) * 128，x = 96 + x*128。"""
import os, math, random
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Textures", "MemorialDirector", "Overlays", "Olho")
os.makedirs(OUT, exist_ok=True)
S = 4
W, H = 192 * S, 256 * S
OUTL = (0x6E, 0x62, 0x58, 255); BONE = (0xE6, 0xDC, 0xC8, 255); PARCH = (236, 226, 204, 170)
LUNG = (0xD8, 0x9A, 0x9A, 255); HEART = (0xB8, 0x3A, 0x32, 255); LIVER = (0x7A, 0x2E, 0x28, 255)
STOM = (0xC8, 0x90, 0x6A, 255); GUT = (0xD8, 0xA8, 0x90, 255); GUT_D = (0xA8, 0x78, 0x62, 255)

def P(x, z): return (96 * S + x * 128 * S, (1.2 - z) * 128 * S)
def box(x, z, rx, rz): a = P(x - rx, z + rz); b = P(x + rx, z - rz); return [a[0], a[1], b[0], b[1]]
def lw(px): return max(1, int(px * S))
def new(): im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)
def done(im, size=(192, 256)): return im.resize(size, Image.LANCZOS)

# 躯干半宽、臀半宽、头半径
BODY = {"Male": (0.30, 0.27, 0.24), "Female": (0.26, 0.30, 0.23), "Thin": (0.23, 0.22, 0.23),
        "Fat": (0.40, 0.40, 0.25), "Hulk": (0.40, 0.30, 0.24), "Child": (0.29, 0.27, 0.27)}
TOP, BOT, HEADZ = 0.18, -0.52, 0.42

def dims(kind, view):
    sh, hip, hr = BODY[kind]
    if view == "east": sh, hip = sh * 0.72, hip * 0.72
    return sh, hip, hr, (0.05 if view == "east" else 0.0)

def veu(kind, view):
    im, d = new(); sh, hip, hr, hx = dims(kind, view)
    d.polygon([P(-sh, TOP), P(sh, TOP), P(hip, BOT + 0.08), P(hip * 0.8, BOT), P(-hip * 0.8, BOT), P(-hip, BOT + 0.08)], fill=PARCH)
    d.ellipse(box(hx, HEADZ, hr, hr * 1.02), fill=PARCH)
    return done(im.filter(ImageFilter.GaussianBlur(1.5 * S)))

def orgaos(kind, view):
    im, d = new(); sh, hip, hr, hx = dims(kind, view)
    a = 1.0 if view != "north" else 0.5
    def c(col): return col[:3] + (int(255 * a),)
    o = dict(outline=c(OUTL), width=lw(1))
    if view == "east":
        d.ellipse(box(0.02, -0.02, sh * 0.55, 0.15), fill=c(LUNG), **o)
        d.ellipse(box(0.08, -0.06, 0.06, 0.065), fill=c(HEART), **o)
        d.ellipse(box(0.03, -0.215, sh * 0.5, 0.06), fill=c(LIVER), **o)
        for i in range(3): d.ellipse(box(0.01, -0.33 - i * 0.05, sh * 0.55, 0.035), fill=c(GUT), **o)
    else:
        d.ellipse(box(-sh * 0.46, -0.01, sh * 0.36, 0.16), fill=c(LUNG), **o)
        d.ellipse(box(sh * 0.46, -0.01, sh * 0.36, 0.16), fill=c(LUNG), **o)
        d.ellipse(box(sh * 0.1, -0.07, 0.065, 0.075), fill=c(HEART), **o)
        d.ellipse(box(-sh * 0.36, -0.215, sh * 0.42, 0.065), fill=c(LIVER), **o)
        d.ellipse(box(sh * 0.34, -0.215, sh * 0.3, 0.055), fill=c(STOM), **o)
        for i in range(3):
            for j in range(3):
                d.ellipse(box((j - 1) * hip * 0.42, -0.325 - i * 0.055, hip * 0.2, 0.032), fill=c(GUT), outline=c(GUT_D), width=lw(1.5))
    return done(im)

def esqueleto(kind, view):
    im, d = new(); sh, hip, hr, hx = dims(kind, view)
    def bone(pts, w=2.4):
        d.line(pts, fill=OUTL, width=lw(w + 2), joint="curve"); d.line(pts, fill=BONE, width=lw(w), joint="curve")
    # 头骨
    d.ellipse(box(hx, HEADZ + 0.01, hr * 0.80, hr * 0.84), outline=OUTL, width=lw(5))
    d.ellipse(box(hx, HEADZ + 0.01, hr * 0.80, hr * 0.84), outline=BONE, width=lw(2.6))
    if view == "south":
        for ex in (-0.065, 0.065): d.ellipse(box(ex, HEADZ, 0.042, 0.038), fill=(0x6E, 0x62, 0x58, 220))
        bone([P(-0.07, HEADZ - 0.12), P(0.07, HEADZ - 0.12)], 2.0)
    elif view == "east":
        d.ellipse(box(hx + 0.10, HEADZ, 0.038, 0.036), fill=(0x6E, 0x62, 0x58, 220))
    # 点线脊柱
    sx = -0.06 if view == "east" else 0.0
    for i in range(11):
        z = TOP - 0.01 - i * 0.058
        d.ellipse(box(sx, z, 0.022, 0.017), fill=BONE, outline=OUTL, width=lw(1))
    if view != "east":
        bone([P(-sh * 0.95, TOP - 0.03), P(-0.02, TOP - 0.06)]); bone([P(sh * 0.95, TOP - 0.03), P(0.02, TOP - 0.06)])
    for i in range(6):
        z = TOP - 0.10 - i * 0.052; w = sh * (0.86 - i * 0.04)
        if view == "east":
            bone([P(sx, z), P(sx + w * 0.9, z - 0.04), P(sx + w * 1.1, z - 0.08)], 1.8)
        else:
            bone([P(-0.025, z), P(-w * 0.7, z - 0.02), P(-w, z - 0.07)], 1.8)
            bone([P(0.025, z), P(w * 0.7, z - 0.02), P(w, z - 0.07)], 1.8)
    if view == "east":
        d.ellipse(box(sx + 0.03, BOT + 0.10, hip * 0.6, 0.065), outline=OUTL, width=lw(5)); d.ellipse(box(sx + 0.03, BOT + 0.10, hip * 0.6, 0.065), outline=BONE, width=lw(2.6))
    else:
        for sgn in (-1, 1):
            d.ellipse(box(sgn * hip * 0.45, BOT + 0.10, hip * 0.42, 0.075), outline=OUTL, width=lw(5))
            d.ellipse(box(sgn * hip * 0.45, BOT + 0.10, hip * 0.42, 0.075), outline=BONE, width=lw(2.6))
    return done(im)

# 状态件：south 一张（north 也用），east 一张（往前挪一点）
def state(name, east=False, frame=0):
    im, d = new(); ex = 0.03 if east else 0.0
    if name == "Feto":
        d.ellipse(box(ex, -0.33, 0.20, 0.17), fill=(205, 130, 118, 150), outline=OUTL, width=lw(1.5))
        d.ellipse(box(ex - 0.01, -0.36, 0.13, 0.10), fill=(236, 186, 164, 255), outline=(130, 70, 60, 255), width=lw(1.5))
        d.ellipse(box(ex + 0.02, -0.43, 0.065, 0.06), fill=(240, 194, 172, 255), outline=(130, 70, 60, 255), width=lw(1.5))   # 头朝下
        for k in range(2):   # 脐带绕颈两圈，3px 红线
            d.ellipse(box(ex + 0.02, -0.38 + k * 0.014, 0.058 + k * 0.012, 0.022), outline=(176, 24, 40, 255), width=lw(3))
        d.line([P(ex - 0.04, -0.37), P(ex - 0.10, -0.30), P(ex - 0.05, -0.24)], fill=(176, 24, 40, 255), width=lw(3))
    elif name == "Pus":
        r = random.Random(7)
        for i in range(6):
            x = ex + r.uniform(-0.10, 0.10); z = r.uniform(-0.50, -0.40); rx, rz = r.uniform(0.03, 0.05), r.uniform(0.022, 0.035)
            d.ellipse(box(x, z, rx + 0.008, rz + 0.008), fill=(0x3A, 0x3A, 0x1E, 230)); d.ellipse(box(x, z, rx, rz), fill=(0x5E, 0x6A, 0x2E, 255))
    elif name == "Verme":
        pts = [P(ex - 0.13 + 0.26 * (i / 39), -0.37 + 0.03 * math.sin((i / 39) * 2 * math.pi + frame * math.pi)) for i in range(40)]
        d.line(pts, fill=OUTL, width=lw(6)); d.line(pts, fill=(246, 240, 228, 255), width=lw(4))
    elif name == "Intestino_Vermes":
        r = random.Random(3)
        for i in range(3): d.ellipse(box(ex, -0.31 - i * 0.06, 0.19, 0.036), outline=(0x8A, 0x5A, 0x3A, 255), width=lw(7))
        for i in range(10):
            x, z = ex + r.uniform(-0.16, 0.16), r.uniform(-0.45, -0.27)
            d.arc(box(x, z, 0.012, 0.009), 200, 340, fill=(0xF0, 0xEA, 0xD8, 255), width=lw(2.5))
    elif name == "Tumor":
        d.ellipse(box(ex + (0.04 if east else 0.02), 0.20, 0.09, 0.075), fill=(0x4A, 0x1E, 0x22, 255), outline=(30, 10, 12, 255), width=lw(2))
        d.ellipse(box(ex + (0.06 if east else 0.04), 0.22, 0.03, 0.022), fill=(110, 40, 46, 255))
    elif name in ("Estomago_Vazio", "Estomago_Cheio"):
        x0 = 0.04 if east else 0.10
        if name == "Estomago_Vazio":
            d.ellipse(box(x0, -0.215, 0.07, 0.03), fill=(150, 140, 132, 255), outline=OUTL, width=lw(1.5))
        else:
            d.ellipse(box(x0, -0.215, 0.10, 0.065), fill=STOM, outline=OUTL, width=lw(1.5))
            d.ellipse(box(x0, -0.22, 0.065, 0.04), fill=(0xB0, 0x90, 0x40, 255))
    elif name == "Nervos":
        r = random.Random(11)
        for i in range(26):
            x, z = r.uniform(-0.25, 0.25), r.uniform(-0.5, 0.15)
            d.line([P(0, z + 0.05), P(x, z)], fill=(0xE8, 0xD8, 0x90, 200), width=lw(1))
    return done(im)

def fissura():
    im = Image.new("RGBA", (128 * S, 128 * S), (0, 0, 0, 0))
    pts = [(x * S, y * S) for x, y in [(28, 62), (50, 68), (60, 54), (78, 72), (100, 64)]]
    g = Image.new("RGBA", im.size, (0, 0, 0, 0)); ImageDraw.Draw(g).line(pts, fill=(230, 90, 80, 140), width=12 * S)
    im = Image.alpha_composite(im, g.filter(ImageFilter.GaussianBlur(6 * S))); d = ImageDraw.Draw(im)
    d.line(pts, fill=(0xC8, 0x3A, 0x2A, 255), width=2 * S); d.line([(60 * S, 54 * S), (66 * S, 40 * S)], fill=(0xC8, 0x3A, 0x2A, 255), width=2 * S)
    return im.resize((128, 128), Image.LANCZOS)

def contorno():
    im = Image.new("RGBA", (128 * S, 128 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im); r = random.Random(5)
    pts = []
    for i in range(48):
        a = 2 * math.pi * i / 48; rr = 40 + r.uniform(-3, 3)
        pts.append((64 * S + rr * S * math.cos(a), 64 * S + rr * S * math.sin(a)))
    d.line(pts + [pts[0]], fill=(255, 255, 255, 255), width=3 * S, joint="curve")
    for i in range(16):
        a = 2 * math.pi * i / 16 + 0.1
        d.line([(64 * S + 46 * S * math.cos(a), 64 * S + 46 * S * math.sin(a)), (64 * S + 54 * S * math.cos(a), 64 * S + 54 * S * math.sin(a))], fill=(255, 255, 255, 230), width=2 * S)
    return im.resize((128, 128), Image.LANCZOS)

for k in BODY:
    for v in ("south", "north", "east"):
        veu(k, v).save(os.path.join(OUT, f"Veu_{k}_{v}.png"))
        orgaos(k, v).save(os.path.join(OUT, f"Orgaos_{k}_{v}.png"))
        esqueleto(k, v).save(os.path.join(OUT, f"Esqueleto_{k}_{v}.png"))
for n in ("Feto", "Pus", "Verme", "Intestino_Vermes", "Tumor", "Estomago_Vazio", "Estomago_Cheio", "Nervos"):
    state(n).save(os.path.join(OUT, f"{n}.png")); state(n, True).save(os.path.join(OUT, f"{n}_east.png"))
state("Verme", frame=1).save(os.path.join(OUT, "Verme_b.png")); state("Verme", True, 1).save(os.path.join(OUT, "Verme_b_east.png"))
fissura().save(os.path.join(OUT, "Fissura_Chapa.png"))
contorno().save(os.path.join(OUT, "Olho_Contorno.png"))
print("ok", len(os.listdir(OUT)))
