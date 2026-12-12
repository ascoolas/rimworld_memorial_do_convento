"""布里蒙达之眼（透视）占位贴图。美术定稿前先用；定稿按同名替换。
画布 192×256 = 1.5×2 格（128 px/格），中心对着 pawn DrawPos + (0, 0.2)。z 向上为正：像素 y = (1.2 - z) * 128，x = 96 + x*128。
风格：旧解剖版画——半透明羊皮纸底、米白骨骼线描（深褐描边）、淡赭红内脏。"""
import os, math
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Textures", "MemorialDirector", "Xray")
os.makedirs(OUT, exist_ok=True)
S = 4  # 超采样
W, H = 192 * S, 256 * S
SEPIA = (96, 66, 40, 230); BONE = (246, 239, 222, 245); PARCH = (232, 222, 198, 150)
LUNG = (214, 150, 138, 170); HEART = (165, 38, 40, 215); LIVER = (118, 30, 32, 200); GUT = (140, 92, 52, 195); STOM = (188, 118, 96, 190)

def P(x, z): return (96 * S + x * 128 * S, (1.2 - z) * 128 * S)
def box(x, z, rx, rz): a = P(x - rx, z + rz); b = P(x + rx, z - rz); return [a[0], a[1], b[0], b[1]]
def lw(px): return max(1, int(px * S))

BODY = {  # 躯干半宽, 臀半宽, 头半径, 躯干上下
    "Male": (0.30, 0.27, 0.24), "Female": (0.26, 0.30, 0.23), "Thin": (0.23, 0.22, 0.23),
    "Fat": (0.40, 0.40, 0.25), "Hulk": (0.40, 0.30, 0.24), "Child": (0.29, 0.27, 0.27), "Baby": (0.30, 0.29, 0.30),
}

def body(kind, view):
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    sh, hip, hr = BODY[kind]
    if view == "east": sh, hip = sh * 0.72, hip * 0.72
    hx = 0.05 if view == "east" else 0.0
    top, bot = 0.18, -0.52
    # 剪影：躯干（上宽下臀）+ 头
    poly = [P(-sh, top), P(sh, top), P(hip, bot + 0.08), P(hip * 0.8, bot), P(-hip * 0.8, bot), P(-hip, bot + 0.08)]
    d.polygon(poly, fill=PARCH, outline=SEPIA)
    d.ellipse(box(hx, 0.42, hr, hr * 1.02), fill=PARCH, outline=SEPIA, width=lw(1.5))
    # 内脏（背面只淡淡一层）
    oa = 1.0 if view != "north" else 0.45
    def col(c): return c[:3] + (int(c[3] * oa),)
    if view == "east":
        d.ellipse(box(0.02, -0.02, sh * 0.55, 0.15), fill=col(LUNG))
        d.ellipse(box(0.07, -0.05, 0.07, 0.07), fill=col(HEART))
        d.ellipse(box(0.03, -0.22, sh * 0.5, 0.07), fill=col(LIVER))
        for i in range(4): d.arc(box(0.0, -0.36 + i * 0.03, sh * 0.55, 0.06), 0, 360, fill=col(GUT), width=lw(4))
    else:
        d.ellipse(box(-sh * 0.45, -0.02, sh * 0.38, 0.16), fill=col(LUNG)); d.ellipse(box(sh * 0.45, -0.02, sh * 0.38, 0.16), fill=col(LUNG))
        d.ellipse(box(sh * 0.1, -0.06, 0.07, 0.08), fill=col(HEART))
        d.ellipse(box(-sh * 0.35, -0.22, sh * 0.42, 0.07), fill=col(LIVER))
        d.ellipse(box(sh * 0.3, -0.22, sh * 0.3, 0.06), fill=col(STOM))
        for i in range(3):
            for j in range(3): d.ellipse(box((j - 1) * hip * 0.42, -0.33 - i * 0.055, hip * 0.2, 0.035), outline=col(GUT), width=lw(4))
    # 骨骼
    def bone_line(pts, w=3.0):
        d.line(pts, fill=SEPIA, width=lw(w + 2), joint="curve"); d.line(pts, fill=BONE, width=lw(w), joint="curve")
    # 头骨
    d.ellipse(box(hx, 0.43, hr * 0.78, hr * 0.82), outline=BONE, width=lw(3))
    d.ellipse(box(hx, 0.43, hr * 0.78 + 0.012, hr * 0.82 + 0.012), outline=SEPIA, width=lw(1))
    if view == "south":
        for ex in (-0.07, 0.07): d.ellipse(box(ex, 0.42, 0.045, 0.04), fill=(80, 55, 35, 200))
        d.line([P(-0.07, 0.30), P(0.07, 0.30)], fill=BONE, width=lw(3))
    elif view == "east":
        d.ellipse(box(hx + 0.10, 0.42, 0.04, 0.04), fill=(80, 55, 35, 200))
    # 脊柱
    sx = -0.06 if view == "east" else 0.0
    for i in range(10):
        z = top - 0.02 - i * 0.06
        d.rectangle(box(sx, z, 0.025, 0.018), fill=BONE, outline=SEPIA)
    # 锁骨/肩
    if view != "east":
        bone_line([P(-sh * 0.95, top - 0.03), P(-0.02, top - 0.06)]); bone_line([P(sh * 0.95, top - 0.03), P(0.02, top - 0.06)])
    # 肋骨
    for i in range(6):
        z = top - 0.10 - i * 0.052; w = sh * (0.85 - i * 0.04)
        if view == "east":
            bone_line([P(sx, z), P(sx + w * 0.9, z - 0.04), P(sx + w * 1.1, z - 0.08)], 2.2)
        else:
            bone_line([P(-0.02, z), P(-w * 0.7, z - 0.02), P(-w, z - 0.07)], 2.2)
            bone_line([P(0.02, z), P(w * 0.7, z - 0.02), P(w, z - 0.07)], 2.2)
    # 骨盆
    if view == "east":
        d.ellipse(box(sx + 0.03, bot + 0.10, hip * 0.6, 0.07), outline=BONE, width=lw(4))
    else:
        d.ellipse(box(-hip * 0.45, bot + 0.10, hip * 0.42, 0.08), outline=BONE, width=lw(4))
        d.ellipse(box(hip * 0.45, bot + 0.10, hip * 0.42, 0.08), outline=BONE, width=lw(4))
    return im.resize((192, 256), Image.LANCZOS)

def lesion(name, view, frame=0):
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    ex = 0.03 if view == "east" else 0.0
    if name == "Feto_Cordao":
        if view == "north": return None
        d.ellipse(box(ex, -0.33, 0.20, 0.17), fill=(205, 120, 110, 120), outline=(120, 40, 40, 200), width=lw(2))
        d.ellipse(box(ex - 0.02, -0.30, 0.13, 0.11), fill=(236, 182, 160, 230), outline=(130, 70, 60, 230), width=lw(2))
        d.ellipse(box(ex + 0.07, -0.25, 0.065, 0.06), fill=(240, 190, 168, 240), outline=(130, 70, 60, 230), width=lw(2))
        for k in range(2):  # 脐带绕颈两圈
            d.ellipse(box(ex + 0.06, -0.30 + k * 0.012, 0.05 + k * 0.012, 0.025), outline=(150, 30, 50, 255), width=lw(3))
        d.line([P(ex + 0.02, -0.31), P(ex - 0.05, -0.40), P(ex, -0.46)], fill=(150, 30, 50, 255), width=lw(3))
    elif name == "Podre":
        import random; r = random.Random(7)
        for i in range(9):
            x = ex + r.uniform(-0.17, 0.17); z = r.uniform(-0.48, -0.30)
            d.ellipse(box(x, z, r.uniform(0.03, 0.06), r.uniform(0.02, 0.045)), fill=(62, 84, 36, 210))
            if i % 3 == 0: d.line([P(x, z), P(x, z - r.uniform(0.04, 0.09))], fill=(70, 90, 40, 200), width=lw(2))
    elif name == "Lombriga":
        pts = []
        for i in range(40):
            t = i / 39; x = ex - 0.15 + 0.30 * t
            z = -0.36 + 0.035 * math.sin(t * 9 + frame * math.pi)
            pts.append(P(x, z))
        d.line(pts, fill=(120, 80, 60, 230), width=lw(7)); d.line(pts, fill=(238, 214, 192, 255), width=lw(5))
    elif name == "Intestino":
        import random; r = random.Random(3)
        for i in range(3):
            d.arc(box(ex, -0.30 - i * 0.06, 0.18, 0.035), 0, 360, fill=(120, 72, 38, 220), width=lw(6))
        for i in range(22):
            d.ellipse(box(ex + r.uniform(-0.17, 0.17), r.uniform(-0.46, -0.26), 0.008, 0.008), fill=(250, 250, 240, 255))
    elif name == "Tumor":
        d.ellipse(box(ex + (0.03 if view != "north" else 0), 0.20, 0.075, 0.06), fill=(70, 12, 18, 230), outline=(140, 30, 30, 255), width=lw(2))
        d.ellipse(box(ex + 0.05, 0.215, 0.03, 0.022), fill=(150, 40, 40, 200))
    im = im.resize((192, 256), Image.LANCZOS)
    return im

def item_fissura():
    im = Image.new("RGBA", (128 * S, 128 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    pts = [(30, 60), (52, 66), (60, 54), (78, 70), (98, 64)]
    pts = [(x * S, y * S) for x, y in pts]
    glow = Image.new("RGBA", im.size, (0, 0, 0, 0)); g = ImageDraw.Draw(glow)
    g.line(pts, fill=(255, 80, 40, 150), width=10 * S); glow = glow.filter(ImageFilter.GaussianBlur(6 * S))
    im = Image.alpha_composite(im, glow); d = ImageDraw.Draw(im)
    d.line(pts, fill=(200, 20, 20, 255), width=3 * S)
    d.line([(60 * S, 54 * S), (66 * S, 40 * S)], fill=(200, 20, 20, 255), width=2 * S)
    return im.resize((128, 128), Image.LANCZOS)

def glow_ring():
    im = Image.new("RGBA", (128 * S, 128 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([22 * S, 22 * S, 106 * S, 106 * S], outline=(255, 210, 90, 255), width=8 * S)
    im = im.filter(ImageFilter.GaussianBlur(5 * S)); d = ImageDraw.Draw(im)
    d.ellipse([30 * S, 30 * S, 98 * S, 98 * S], outline=(255, 236, 160, 230), width=3 * S)
    return im.resize((128, 128), Image.LANCZOS)

for k in BODY:
    for v in ("south", "north", "east"):
        body(k, v).save(os.path.join(OUT, f"Body_{k}_{v}.png"))
for n in ("Feto_Cordao", "Podre", "Lombriga", "Intestino", "Tumor"):
    for v in ("south", "north", "east"):
        im = lesion(n, v)
        if im is not None: im.save(os.path.join(OUT, f"Lesion_{n}_{v}.png"))
    if n == "Lombriga":
        for v in ("south", "north", "east"): lesion(n, v, 1).save(os.path.join(OUT, f"Lesion_{n}_b_{v}.png"))
item_fissura().save(os.path.join(OUT, "Item_Fissura.png"))
glow_ring().save(os.path.join(OUT, "Glow_Ring.png"))
print("ok", len(os.listdir(OUT)))
