# -*- coding: utf-8 -*-
"""布里蒙达之眼（透视）定稿贴图。美术指导 2026-12-12。
与导演占位 Mod/Tools/art/gen_xray.py 同名、同画布、同对位（192×256 = 1.5×2 格；P(x,z) 同一套换算；躯干/头尺寸沿用 BODY 表），
直接覆盖 Mod/Textures/MemorialDirector/Xray/ 即可。
风格：18 世纪解剖图谱的铜版插图——羊皮纸淡底、米白骨骼 + 暖灰细描边、器官平涂柔色 + 暗面细排线；克制，不发光、不血腥。
用法：python3 gen_xray_final.py [输出目录]（默认 ../out）"""
import os, sys, math, random
from PIL import Image, ImageDraw, ImageFilter, ImageChops

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "out")
os.makedirs(OUT, exist_ok=True)
S = 4
W, H = 192 * S, 256 * S
def P(x, z): return (96 * S + x * 128 * S, (1.2 - z) * 128 * S)
def box(x, z, rx, rz): a = P(x - rx, z + rz); b = P(x + rx, z - rz); return [a[0], a[1], b[0], b[1]]
def lw(px): return max(1, int(round(px * S)))

# 调色（第五批规格）
INK = (110, 98, 88, 235)          # 暖灰描边 #6E6258
INK_D = (78, 60, 46, 240)         # 深一档（眼眶、排线）
BONE = (230, 220, 200, 250)       # #E6DCC8
BONE_S = (200, 186, 162, 250)     # 骨头暗面
PARCH = (236, 226, 204, 105)      # 羊皮纸淡底（身体剪影）
LUNG = (216, 154, 154, 205); HEART = (184, 58, 50, 230); LIVER = (122, 46, 40, 225)
STOM = (200, 144, 106, 220); GUT = (216, 168, 144, 225); GUT_L = (150, 100, 76, 230); KIDNEY = (150, 62, 54, 215)

BODY = {"Male": (0.30, 0.27, 0.24), "Female": (0.26, 0.30, 0.23), "Thin": (0.23, 0.22, 0.23),
        "Fat": (0.40, 0.40, 0.25), "Hulk": (0.40, 0.30, 0.24), "Child": (0.29, 0.27, 0.27), "Baby": (0.30, 0.29, 0.30)}
TOP, BOT = 0.18, -0.52

def layer(): return Image.new("RGBA", (W, H), (0, 0, 0, 0))

def hatch(im, shape_fn, angle=-35, gap=3.2, side=(1, -1), alpha=95):
    """在 shape_fn 画出的区域里加铜版细排线，只在暗面（side 指向右下）渐强。"""
    m = Image.new("L", (W, H), 0); shape_fn(ImageDraw.Draw(m))
    bb = m.getbbox()
    if not bb: return
    lines = Image.new("L", (W, H), 0); d = ImageDraw.Draw(lines)
    g = gap * S; a = math.radians(angle); dx, dy = math.cos(a), math.sin(a)
    L = W + H
    for k in range(-L, L, int(g)):
        cx, cy = W / 2 + k * -dy, H / 2 + k * dx
        d.line([(cx - dx * L, cy - dy * L), (cx + dx * L, cy + dy * L)], fill=255, width=lw(0.7))
    # 暗面渐变
    grad = Image.new("L", (W, H), 0); gd = ImageDraw.Draw(grad)
    x1, y1, x2, y2 = bb
    for i in range(24):
        t = i / 23
        v = int(255 * max(0, (t - 0.35) / 0.65))
        gx = x1 + (x2 - x1) * t if side[0] > 0 else x2 - (x2 - x1) * t
        gd.rectangle([gx, y1, x2 if side[0] > 0 else gx, y2], fill=v) if side[0] > 0 else gd.rectangle([x1, y1, gx, y2], fill=v)
    mask = ImageChops.multiply(ImageChops.multiply(m, lines), grad)
    col = Image.new("RGBA", (W, H), INK_D[:3] + (alpha,))
    im.alpha_composite(Image.composite(col, Image.new("RGBA", (W, H), (0, 0, 0, 0)), mask))

def blob(d, pts, fill, outline=INK, width=1.6):
    d.polygon(pts, fill=fill); d.line(pts + [pts[0]], fill=outline, width=lw(width), joint="curve")

def ell_pts(x, z, rx, rz, n=40, wob=0.0, seed=0, a0=0, a1=360):
    r = random.Random(seed); out = []
    for i in range(n):
        t = math.radians(a0 + (a1 - a0) * i / n)
        k = 1 + r.uniform(-wob, wob)
        out.append(P(x + rx * k * math.cos(t), z + rz * k * math.sin(t)))
    return out

def bone_line(d, pts, w=2.4):
    d.line(pts, fill=INK, width=lw(w + 1.6), joint="curve"); d.line(pts, fill=BONE, width=lw(w), joint="curve")

def curve(p0, p1, p2, n=16):
    out = []
    for i in range(n + 1):
        t = i / n
        x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0]
        z = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]
        out.append(P(x, z))
    return out

def gut_coil(d, cx, cz, rx, rz, rows=4, tube=4.2, seed=0):
    """盘曲的小肠：在椭圆里来回折的一根管子。"""
    pts = []
    for i in range(rows):
        z = cz + rz * 0.8 - (1.6 * rz) * i / max(1, rows - 1)
        span = rx * math.sqrt(max(0.05, 1 - ((z - cz) / rz) ** 2)) * 0.92
        xs = [cx - span, cx + span] if i % 2 == 0 else [cx + span, cx - span]
        for j in range(9):
            t = j / 8; x = xs[0] + (xs[1] - xs[0]) * t
            pts.append(P(x, z + 0.012 * math.sin(t * math.pi * 3 + i)))
    d.line(pts, fill=GUT_L, width=lw(tube + 1.8), joint="curve")
    d.line(pts, fill=GUT, width=lw(tube), joint="curve")
    return pts

# ------------------------------------------------------------------ 身体
def body(kind, view):
    im = layer(); d = ImageDraw.Draw(im)
    sh, hip, hr = BODY[kind]
    side = view == "east"
    if side: sh, hip = sh * 0.72, hip * 0.72
    hx = 0.05 if side else 0.0
    child = kind in ("Child", "Baby")
    # 羊皮纸剪影（和占位同一轮廓，保证对位）
    poly = [P(-sh, TOP), P(sh, TOP), P(hip, BOT + 0.08), P(hip * 0.8, BOT), P(-hip * 0.8, BOT), P(-hip, BOT + 0.08)]
    d.polygon(poly, fill=PARCH); d.line(poly + [poly[0]], fill=INK[:3] + (150,), width=lw(1.2))
    d.ellipse(box(hx, 0.42, hr, hr * 1.02), fill=PARCH, outline=INK[:3] + (150,), width=lw(1.2))

    back = view == "north"
    oa = 0.38 if back else 1.0
    def c(col): return col[:3] + (int(col[3] * oa),)

    # ---------------- 器官（先画，骨头盖在上面）
    org = layer(); od = ImageDraw.Draw(org)
    if side:
        lp = ell_pts(0.03, 0.0, sh * 0.62, 0.15, wob=0.03, seed=1)
        blob(od, lp, c(LUNG)); hatch(org, lambda m: m.polygon(lp, fill=255))
        hp = [P(0.10, 0.02), P(0.16, -0.04), P(0.10, -0.11), P(0.04, -0.05)]
        blob(od, hp, c(HEART))
        lv = ell_pts(0.02, -0.21, sh * 0.6, 0.06, wob=0.04, seed=2)
        blob(od, lv, c(LIVER)); hatch(org, lambda m: m.polygon(lv, fill=255), alpha=70)
        gut_coil(od, 0.03, -0.36, sh * 0.6, 0.10, rows=4, seed=3)
    elif back:
        for sx in (-1, 1):
            lp = ell_pts(sx * sh * 0.45, -0.02, sh * 0.40, 0.16, wob=0.03, seed=5 + sx)
            blob(od, lp, c(LUNG), outline=c(INK))
            kp = ell_pts(sx * sh * 0.35, -0.27, 0.045, 0.06, seed=9)       # 背面看得到两颗肾
            blob(od, kp, c(KIDNEY), outline=c(INK))
    else:
        for sx in (-1, 1):
            # 肺：外缘圆、内缘被心脏挤出凹口
            pts = []
            for i in range(30):
                t = math.radians(-90 + 360 * i / 30)
                x = sx * sh * 0.44 + sh * 0.38 * math.cos(t) * (0.82 if sx * math.cos(t) < 0 else 1.0)
                z = -0.01 + 0.165 * math.sin(t)
                pts.append(P(x, z))
            blob(od, pts, LUNG)
            hatch(org, lambda m, pts=pts: m.polygon(pts, fill=255))
            for k in range(2):     # 肺叶分界细线
                od.line(curve((sx * sh * 0.12, 0.06 - k * 0.07), (sx * sh * 0.45, 0.02 - k * 0.07), (sx * sh * 0.78, -0.04 - k * 0.07), 8), fill=INK[:3] + (120,), width=lw(0.9))
        # 心（偏人物左侧 = 画面右）
        hc = sh * 0.12
        hp = [P(hc - 0.065, 0.03), P(hc + 0.02, 0.055), P(hc + 0.10, 0.01), P(hc + 0.09, -0.08), P(hc + 0.01, -0.14), P(hc - 0.075, -0.05)]
        blob(od, hp, HEART)
        od.line([P(hc - 0.01, 0.04), P(hc - 0.02, 0.10)], fill=INK, width=lw(2.6)); od.line([P(hc - 0.01, 0.04), P(hc - 0.02, 0.10)], fill=HEART, width=lw(1.4))
        # 肝（人物右 = 画面左）、胃（画面右）
        lv = [P(-sh * 0.85, -0.17), P(sh * 0.05, -0.16), P(-sh * 0.05, -0.24), P(-sh * 0.70, -0.27)]
        blob(od, lv, LIVER); hatch(org, lambda m: m.polygon(lv, fill=255), alpha=70)
        st = [P(sh * 0.10, -0.16), P(sh * 0.55, -0.15), P(sh * 0.75, -0.20), P(sh * 0.55, -0.27), P(sh * 0.25, -0.25), P(sh * 0.15, -0.21)]
        blob(od, st, STOM)
        # 小肠盘曲 + 一圈大肠框
        big = [P(-hip * 0.62, -0.29), P(hip * 0.62, -0.29), P(hip * 0.66, -0.46), P(-hip * 0.66, -0.46)]
        od.line(big + [big[0]], fill=GUT_L, width=lw(6.0), joint="curve"); od.line(big + [big[0]], fill=(200, 150, 120, 225), width=lw(4.2), joint="curve")
        gut_coil(od, 0.0, -0.375, hip * 0.5, 0.065, rows=4, tube=3.4, seed=4)
    im.alpha_composite(org)

    # ---------------- 骨骼
    # 头骨
    if side:
        cr = ell_pts(hx - 0.01, 0.45, hr * 0.80, hr * 0.78, n=48)
        blob(d, cr, BONE, width=1.8)
        jaw = [P(hx + hr * 0.20, 0.33), P(hx + hr * 0.78, 0.32), P(hx + hr * 0.70, 0.25), P(hx + hr * 0.10, 0.25)]
        blob(d, jaw, BONE_S, width=1.6)
        d.ellipse(box(hx + hr * 0.52, 0.44, hr * 0.14, hr * 0.13), fill=(120, 96, 78, 200), outline=INK, width=lw(1))
        d.polygon([P(hx + hr * 0.78, 0.39), P(hx + hr * 0.70, 0.35), P(hx + hr * 0.80, 0.35)], fill=INK_D)
        for i in range(4): d.line([P(hx + hr * (0.45 + i * 0.09), 0.33), P(hx + hr * (0.45 + i * 0.09), 0.30)], fill=INK, width=lw(1))
        d.arc(box(hx - 0.02, 0.43, hr * 0.12, hr * 0.10), 0, 360, fill=INK, width=lw(1))      # 耳孔
    else:
        cr = ell_pts(hx, 0.45, hr * 0.80, hr * 0.80, n=48)
        blob(d, cr, BONE, width=1.8)
        hatch(im, lambda m: m.polygon(cr, fill=255), alpha=60)
        if not back:
            jaw = [P(-hr * 0.48, 0.33), P(hr * 0.48, 0.33), P(hr * 0.36, 0.25), P(-hr * 0.36, 0.25)]
            blob(d, jaw, BONE_S, width=1.6)
            for ex in (-1, 1):
                d.ellipse(box(ex * hr * 0.32, 0.43, hr * 0.17, hr * 0.15), fill=(120, 96, 78, 200), outline=INK, width=lw(1))
                d.arc(box(ex * hr * 0.50, 0.36, hr * 0.18, hr * 0.06), 200 if ex < 0 else 270, 270 if ex < 0 else 340, fill=INK, width=lw(1))   # 颧骨
            d.polygon([P(0, 0.39), P(-hr * 0.08, 0.33), P(hr * 0.08, 0.33)], fill=INK_D)
            d.line([P(-hr * 0.36, 0.30), P(hr * 0.36, 0.30)], fill=INK, width=lw(1.2))
            for i in range(-3, 4): d.line([P(i * hr * 0.1, 0.32), P(i * hr * 0.1, 0.285)], fill=INK, width=lw(0.9))
        else:
            d.arc(box(0, 0.42, hr * 0.5, hr * 0.35), 200, 340, fill=INK, width=lw(1))           # 枕骨缝
    # 颈椎 + 脊柱
    sx0 = -0.06 if side else 0.0
    n_v = 12
    for i in range(n_v):
        z = TOP + 0.06 - i * (TOP + 0.06 - (BOT + 0.14)) / (n_v - 1)
        curv = (0.015 * math.sin(i / (n_v - 1) * math.pi)) if side else 0
        w = 0.022 if i < 2 else 0.028
        if back or side or i < 2:
            d.rounded_rectangle(box(sx0 - curv, z, w, 0.017), radius=lw(2), fill=BONE, outline=INK, width=lw(1))
            if back: d.line([P(0, z + 0.008), P(0, z - 0.012)], fill=INK, width=lw(1.2))   # 棘突
    # 锁骨 / 肩胛
    if not side:
        for s in (-1, 1):
            bone_line(d, curve((s * 0.02, TOP - 0.03), (s * sh * 0.5, TOP - 0.01), (s * sh * 0.95, TOP - 0.03), 10), 2.6)
        if back:
            for s in (-1, 1):
                sc = [P(s * sh * 0.25, TOP - 0.05), P(s * sh * 0.85, TOP - 0.06), P(s * sh * 0.40, TOP - 0.24)]
                blob(d, sc, BONE_S, width=1.4)
    # 胸骨（正面）
    if view == "south":
        st = [P(-0.022, TOP - 0.05), P(0.022, TOP - 0.05), P(0.018, TOP - 0.30), P(0, TOP - 0.34), P(-0.018, TOP - 0.30)]
        blob(d, st, BONE, width=1.3)
    # 肋骨（下面几根短、细）
    nr = 6 if child else 7
    ribs = layer(); rd = ImageDraw.Draw(ribs); d_keep = d; d = rd
    for i in range(nr):
        z = TOP - 0.08 - i * 0.046; w = sh * (0.92 - i * 0.035); t = 1.9 - i * 0.14
        if side:
            bone_line(d, curve((sx0, z + 0.01), (sx0 + w * 0.8, z - 0.01), (sx0 + w * 1.15, z - 0.07 - i * 0.004), 10), t)
        else:
            x0 = 0.03 if view == "south" else 0.01
            for s in (-1, 1):
                bone_line(d, curve((s * x0, z), (s * w * 0.85, z + 0.012), (s * w, z - 0.06 - i * 0.004), 12), t)
    rr, rg, rb, ra = ribs.split(); ribs = Image.merge("RGBA", (rr, rg, rb, ra.point(lambda v: int(v * (0.72 if not back else 1.0)))))
    im.alpha_composite(ribs); d = d_keep
    # 骨盆（蝴蝶形）
    pz = BOT + 0.09
    if side:
        pv = [P(sx0 - 0.02, pz + 0.06), P(sx0 + hip * 0.55, pz + 0.05), P(sx0 + hip * 0.62, pz - 0.01), P(sx0 + hip * 0.25, pz - 0.06), P(sx0, pz - 0.03)]
        blob(d, pv, BONE, width=1.4)
    else:
        for s in (-1, 1):
            wing = [P(s * 0.035, pz + 0.035)] + [P(s * (hip * 0.42 + hip * 0.36 * math.cos(math.radians(a))), pz + 0.01 + 0.05 * math.sin(math.radians(a))) for a in range(150, -40, -20)] + [P(s * hip * 0.30, pz - 0.05), P(s * 0.04, pz - 0.045)]
            blob(d, wing, BONE, width=1.3)
            d.arc(box(s * hip * 0.30, pz - 0.028, 0.022, 0.016), 0, 360, fill=INK[:3] + (150,), width=lw(1))   # 闭孔（只描线，不涂黑，免得像眼睛）
        sac = [P(-0.035, pz + 0.06), P(0.035, pz + 0.06), P(0, pz - 0.06)]
        blob(d, sac, BONE_S, width=1.2)
    return im.resize((192, 256), Image.LANCZOS)

# ------------------------------------------------------------------ 病灶
def lesion(name, view, frame=0):
    im = layer(); d = ImageDraw.Draw(im)
    ex = 0.03 if view == "east" else 0.0
    if name == "Feto_Cordao":
        if view == "north": return None
        ut = ell_pts(ex, -0.33, 0.19, 0.165, n=40)
        blob(d, ut, (226, 170, 160, 150), outline=(140, 70, 64, 220), width=1.6)
        hatch(im, lambda m: m.polygon(ut, fill=255), alpha=55)
        # 胎儿头朝下、背朝外蜷成 C 形
        bodyc = ell_pts(ex + 0.02, -0.29, 0.085, 0.10, n=30)
        blob(d, bodyc, (238, 196, 176, 240), outline=(120, 70, 60, 240), width=1.6)
        head = ell_pts(ex - 0.01, -0.40, 0.068, 0.062, n=30)
        blob(d, head, (240, 200, 180, 245), outline=(120, 70, 60, 240), width=1.6)
        d.line(curve((ex + 0.06, -0.33), (ex + 0.10, -0.25), (ex + 0.05, -0.21), 8), fill=(120, 70, 60, 240), width=lw(1.4))   # 蜷起的腿
        # 脐带绕颈两圈（红线 3px，size 3 看得清）
        for k in range(2):
            d.ellipse(box(ex - 0.005, -0.352 + k * 0.016, 0.042 + k * 0.006, 0.014), outline=(150, 30, 46, 255), width=lw(2.6))
        d.line(curve((ex + 0.05, -0.34), (ex + 0.13, -0.40), (ex + 0.10, -0.46), 10), fill=(150, 30, 46, 255), width=lw(3))
        d.ellipse(box(ex + 0.10, -0.465, 0.04, 0.022), fill=(150, 50, 60, 220), outline=(110, 30, 40, 240), width=lw(1))      # 胎盘
    elif name == "Podre":
        r = random.Random(7)
        for i in range(8):
            x = ex + r.uniform(-0.15, 0.15); z = r.uniform(-0.48, -0.32)
            pts = ell_pts(x, z, r.uniform(0.028, 0.05), r.uniform(0.02, 0.035), n=14, wob=0.3, seed=i)
            blob(d, pts, (94, 106, 46, 220), outline=(58, 58, 30, 240), width=1.4)
            d.ellipse(box(x - 0.006, z + 0.004, 0.008, 0.006), fill=(58, 58, 30, 230))
        hatch(im, lambda m: [m.ellipse(box(ex, -0.40, 0.17, 0.09), fill=255)], alpha=50)
    elif name == "Lombriga":
        pts = []
        for i in range(48):
            t = i / 47; x = ex - 0.16 + 0.32 * t
            z = -0.36 + 0.032 * math.sin(t * 8.5 + frame * math.pi) * (0.4 + 0.6 * math.sin(t * math.pi))
            pts.append(P(x, z))
        d.line(pts, fill=(120, 84, 64, 240), width=lw(6.4), joint="curve"); d.line(pts, fill=(236, 214, 192, 255), width=lw(4.4), joint="curve")
        for i in range(4, 46, 4): d.line([pts[i], pts[i + 1]], fill=(176, 146, 120, 230), width=lw(4.4))   # 体节
        d.ellipse([pts[-1][0] - lw(3), pts[-1][1] - lw(3), pts[-1][0] + lw(3), pts[-1][1] + lw(3)], fill=(200, 160, 140, 255))
    elif name == "Intestino":
        coil = gut_coil(d, ex, -0.37, 0.17, 0.085, rows=4, tube=5.0)
        r = random.Random(3)
        for i in range(10):
            p = coil[r.randrange(len(coil))]
            ang = r.uniform(0, math.pi)
            d.arc([p[0] - lw(5), p[1] - lw(3), p[0] + lw(5), p[1] + lw(3)], math.degrees(ang), math.degrees(ang) + 150, fill=(244, 236, 216, 255), width=lw(1.6))
        # 褐色内容物
        for i in range(6):
            p = coil[r.randrange(len(coil))]
            d.ellipse([p[0] - lw(2.5), p[1] - lw(2), p[0] + lw(2.5), p[1] + lw(2)], fill=(120, 80, 44, 230))
    elif name == "Tumor":
        x = ex + (0.04 if view == "east" else 0.0)
        tp = ell_pts(x + 0.01, 0.21, 0.085, 0.06, n=24, wob=0.12, seed=21)
        blob(d, tp, (74, 30, 34, 240), outline=(40, 14, 18, 255), width=1.6)
        for k in range(3): d.ellipse(box(x + 0.03 - k * 0.025, 0.225 - k * 0.01, 0.014, 0.01), fill=(130, 50, 54, 220))
        hatch(im, lambda m: m.polygon(tp, fill=255), alpha=90)
    elif name in ("Estomago_Vazio", "Estomago_Cheio"):
        if view == "north": return None
        x0 = 0.02 if view == "east" else 0.08
        if name == "Estomago_Vazio":      # 瘪的胃，发灰，皱褶线
            st = [P(x0 - 0.06, -0.15), P(x0 + 0.08, -0.15), P(x0 + 0.12, -0.19), P(x0 + 0.06, -0.23), P(x0 - 0.04, -0.21)]
            blob(d, st, (176, 150, 136, 225))
            for k in range(3): d.line(curve((x0 - 0.04, -0.17 - k * 0.015), (x0 + 0.03, -0.16 - k * 0.015), (x0 + 0.09, -0.18 - k * 0.012), 8), fill=INK[:3] + (170,), width=lw(1))
        else:                             # 饱胃：胃里一团黄褐的食物
            st = [P(x0 - 0.08, -0.14), P(x0 + 0.10, -0.13), P(x0 + 0.16, -0.20), P(x0 + 0.08, -0.28), P(x0 - 0.04, -0.26), P(x0 - 0.09, -0.20)]
            blob(d, st, STOM)
            food = ell_pts(x0 + 0.03, -0.21, 0.07, 0.04, n=18, wob=0.2, seed=31)
            blob(d, food, (196, 160, 80, 235), outline=(130, 100, 50, 230), width=1.0)
            hatch(im, lambda m: m.polygon(st, fill=255), alpha=70)
    elif name == "Nervos":                # 神经网：全身浅黄细线（第15章“痛苦的神经网络”）
        r = random.Random(41)
        col = (232, 216, 144, 210)
        def branch(x, z, ang, length, depth):
            if depth == 0 or length < 0.02: return
            x2 = x + length * math.cos(ang); z2 = z + length * math.sin(ang)
            d.line([P(x, z), P(x2, z2)], fill=col, width=lw(0.8 + depth * 0.3))
            for da in (-0.5, 0.45):
                if r.random() < 0.85: branch(x2, z2, ang + da + r.uniform(-0.2, 0.2), length * 0.68, depth - 1)
        sxn = -0.06 if view == "east" else 0.0
        for i in range(9):
            z = 0.14 - i * 0.07
            d.line([P(sxn, z + 0.035), P(sxn, z - 0.035)], fill=col, width=lw(2))
            for sgn in ((1,) if view == "east" else (-1, 1)):
                branch(sxn, z, (0 if sgn > 0 else math.pi) - sgn * 0.25, 0.10, 4)
        branch(0, 0.24, math.pi / 2, 0.08, 3)
    return im.resize((192, 256), Image.LANCZOS)

def item_fissura():
    s = 128 * S; im = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    pts = [(28, 62), (44, 58), (52, 68), (64, 55), (74, 64), (88, 58), (100, 66)]
    pts = [(x * S, y * S) for x, y in pts]
    glow = Image.new("RGBA", im.size, (0, 0, 0, 0)); g = ImageDraw.Draw(glow)
    g.line(pts, fill=(220, 90, 60, 110), width=9 * S); glow = glow.filter(ImageFilter.GaussianBlur(5 * S))
    im = Image.alpha_composite(im, glow); d = ImageDraw.Draw(im)
    d.line(pts, fill=(110, 20, 16, 255), width=int(3.4 * S), joint="curve")
    d.line(pts, fill=(200, 58, 42, 255), width=2 * S, joint="curve")
    for a, b in [((64, 55), (68, 44)), ((44, 58), (40, 50)), ((88, 58), (92, 70))]:
        d.line([(a[0] * S, a[1] * S), (b[0] * S, b[1] * S)], fill=(200, 58, 42, 255), width=int(1.4 * S))
    return im.resize((128, 128), Image.LANCZOS)

def glow_ring():
    """地下物描边（第五批 1.4 Olho_Contorno）：不规则的淡金圈 + 细小放射短线，不要像游戏光环。"""
    s = 128 * S; im = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    r = random.Random(5); pts = []
    for i in range(36):
        t = 2 * math.pi * i / 36; k = 38 + r.uniform(-3, 3)
        pts.append((64 * S + k * S * math.cos(t), 64 * S + k * S * math.sin(t)))
    soft = Image.new("RGBA", im.size, (0, 0, 0, 0)); sd = ImageDraw.Draw(soft)
    sd.line(pts + [pts[0]], fill=(240, 210, 120, 120), width=7 * S); soft = soft.filter(ImageFilter.GaussianBlur(4 * S))
    im = Image.alpha_composite(im, soft); d = ImageDraw.Draw(im)
    d.line(pts + [pts[0]], fill=(240, 210, 120, 255), width=3 * S, joint="curve")
    for i in range(0, 36, 3):
        t = 2 * math.pi * i / 36
        a = (64 * S + 44 * S * math.cos(t), 64 * S + 44 * S * math.sin(t)); b = (64 * S + 50 * S * math.cos(t), 64 * S + 50 * S * math.sin(t))
        d.line([a, b], fill=(240, 210, 120, 220), width=int(1.5 * S))
    return im.resize((128, 128), Image.LANCZOS)

if __name__ == "__main__":
    for k in BODY:
        for v in ("south", "north", "east"):
            body(k, v).save(os.path.join(OUT, f"Body_{k}_{v}.png"))
    for n in ("Feto_Cordao", "Podre", "Lombriga", "Intestino", "Tumor", "Estomago_Vazio", "Estomago_Cheio", "Nervos"):
        for v in ("south", "north", "east"):
            im = lesion(n, v)
            if im is not None: im.save(os.path.join(OUT, f"Lesion_{n}_{v}.png"))
        if n == "Lombriga":
            for v in ("south", "north", "east"): lesion(n, v, 1).save(os.path.join(OUT, f"Lesion_{n}_b_{v}.png"))
    item_fissura().save(os.path.join(OUT, "Item_Fissura.png"))
    glow_ring().save(os.path.join(OUT, "Glow_Ring.png"))
    print("ok", len(os.listdir(OUT)))
