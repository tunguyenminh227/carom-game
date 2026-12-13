# Sơ đồ luồng và phác thảo màn hình (task 47).
# Chạy: python docs/menu-ui/ve-phac-thao.py docs/menu-ui
# Toạ độ màn hình theo khung tham chiếu 2400 x 1080 (điện thoại 20:9, gốc ở góc trên trái).
# Script vừa vẽ SVG vừa đo: nút nằm trong vùng an toàn, đủ to, trong tầm ngón cái,
# không đè lên mặt vải. In bảng đo ra màn hình, có lỗi thì thoát mã 1.
import math, os, sys

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))

# ---------- Thông số chung ----------
W, H = 2400, 1080
DIAG_IN = 6.0
PX_PER_MM = math.hypot(W, H) / (DIAG_IN * 25.4)      # ~17.3 px/mm trên máy 6 inch 20:9
SAFE = dict(left=120, right=120, top=24, bottom=50)  # tai thỏ có thể ở trái hoặc phải
MIN_TAP_MM = 8.0                                     # nút bấm nhỏ nhất
MIN_TEXT = 32                                        # chữ nhỏ nhất (px), khoảng 12sp trên máy 1080p
THUMB_PIVOT = (W + 60, 760)                          # gốc ngón cái tay phải, ngoài mép phải
THUMB_EASY = 40 * PX_PER_MM                          # với thoải mái
THUMB_MAX = 58 * PX_PER_MM                           # với tới được

# Camera bàn chơi (CaromTable.unity): vị trí, góc cúi 47 độ.
CAM = (0.0, 2.932, -2.226)
PITCH = math.radians(47.0)
FOV_NOW = 30.0          # TableCameraFit hiện tại ở 20:9
FOV_NEW = 39.5          # đề xuất cho task 53
SHIFT_NEW = -235        # dịch tâm chiếu sang trái (px), chừa cột điều khiển bên phải

def project(p, vfov, shift=0):
    x, y, z = p[0] - CAM[0], p[1] - CAM[1], p[2] - CAM[2]
    c, s = math.cos(PITCH), math.sin(PITCH)
    yc, zc = y * c + z * s, -y * s + z * c
    f = (H / 2) / math.tan(math.radians(vfov / 2))
    return (W / 2 + shift + x * f / zc, H / 2 - yc * f / zc)

def quad(hx, hz, h, vfov, shift):
    return [project((sx * hx, h, sz * hz), vfov, shift) for sx, sz in [(-1, -1), (1, -1), (1, 1), (-1, 1)]]

CLOTH = quad(1.42, 0.71, 0.76, FOV_NEW, SHIFT_NEW)
RAIL = quad(1.54, 0.83, 0.797, FOV_NEW, SHIFT_NEW)
CLOTH_NOW = quad(1.42, 0.71, 0.76, FOV_NOW, 0)

# ---------- Màu (bảng màu task 34) ----------
C = dict(room="#1C1B20", panel="#2E2F33", wood="#3A2A20", brass="#B08D57", text="#ECE6DA",
         dim="#9B968C", cloth="#2F6B4F", rail="#4A2C20", red="#A3242B", wine="#5C1E28",
         safe="#E0533D", thumb="#6FCF97", aim="#7FD3FF")

# ---------- SVG ----------
class Svg:
    def __init__(s, w, h): s.w, s.h, s.o = w, h, []
    def add(s, t): s.o.append(t)
    def rect(s, x, y, w, h, fill="none", stroke="none", sw=1, rx=0, extra=""):
        s.add(f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" rx="{rx}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" {extra}/>')
    def text(s, x, y, t, size=14, fill="#222", anchor="start", weight="normal", extra=""):
        t = t.replace("&", "&amp;").replace("<", "&lt;")
        s.add(f'<text x="{x:.1f}" y="{y:.1f}" font-size="{size}" fill="{fill}" text-anchor="{anchor}" font-weight="{weight}" {extra}>{t}</text>')
    def save(s, name):
        body = "\n".join(s.o)
        with open(os.path.join(OUT, name), "w", encoding="utf-8") as f:
            f.write(f'<svg xmlns="http://www.w3.org/2000/svg" width="{s.w}" height="{s.h}" '
                    f'viewBox="0 0 {s.w} {s.h}" font-family="Segoe UI,Arial,sans-serif">\n'
                    f'<defs><pattern id="hatch" width="14" height="14" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">'
                    f'<line x1="0" y1="0" x2="0" y2="14" stroke="{C["aim"]}" stroke-width="3" opacity="0.35"/></pattern>'
                    f'<marker id="arr" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="8" markerHeight="8" orient="auto-start-reverse">'
                    f'<path d="M0,0 L10,5 L0,10 z" fill="#444"/></marker></defs>\n'
                    f'<rect width="100%" height="100%" fill="#fff"/>\n{body}\n</svg>\n')

# ---------- Khung điện thoại ----------
SC = 0.5          # 2400x1080 -> 1200x540 trên hình
OX, OY = 40, 100   # góc trên trái màn hình trên hình

def P(x, y): return (OX + x * SC, OY + y * SC)

class Screen:
    """Một màn: các phần tử có toạ độ khung 2400x1080; vẽ và đo."""
    def __init__(s, title, sub):
        s.svg = Svg(1280, 800)
        s.title, s.sub = title, sub
        s.items = []     # (số, tên, kind, hình) để đo
        s.n = 0
        s.svg.text(40, 32, title, 22, "#111", weight="bold")
        s.svg.text(40, 56, sub, 14, "#555")
        # thân máy
        x0, y0 = P(0, 0)
        s.svg.rect(x0 - 26, y0 - 18, W * SC + 52, H * SC + 36, fill="#111", rx=40)
        s.svg.rect(x0, y0, W * SC, H * SC, fill=C["room"], rx=18)
        s.svg.add(f'<clipPath id="scr"><rect x="{x0}" y="{y0}" width="{W*SC}" height="{H*SC}" rx="18"/></clipPath>')

    # --- hình nền ---
    def table(s, cloth=CLOTH, rail=RAIL, balls=True, hatch=True, cue=True):
        sv = s.svg
        pts = lambda q: " ".join(f"{P(*p)[0]:.1f},{P(*p)[1]:.1f}" for p in q)
        sv.add(f'<polygon points="{pts(rail)}" fill="{C["rail"]}" clip-path="url(#scr)"/>')
        sv.add(f'<polygon points="{pts(cloth)}" fill="{C["cloth"]}" clip-path="url(#scr)"/>')
        if hatch:
            sv.add(f'<polygon points="{pts(cloth)}" fill="url(#hatch)" stroke="{C["aim"]}" stroke-width="1.5" stroke-dasharray="6 4"/>')
        if balls:
            for (bx, bz, col) in [(-0.4, -0.2, "#F4F1E8"), (0.55, 0.25, "#E8C33A"), (0.2, -0.35, "#C8262D")]:
                cx, cy = P(*project((bx, 0.79, bz), FOV_NEW, SHIFT_NEW))
                sv.add(f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="6" fill="{col}"/>')
            if not cue: return
            # vạch ngắm + cơ
            a, b = P(*project((-0.4, 0.79, -0.2), FOV_NEW, SHIFT_NEW)), P(*project((0.55, 0.79, 0.25), FOV_NEW, SHIFT_NEW))
            sv.add(f'<line x1="{a[0]:.1f}" y1="{a[1]:.1f}" x2="{b[0]:.1f}" y2="{b[1]:.1f}" stroke="#fff" stroke-dasharray="4 4" opacity="0.7"/>')
            c0 = P(*project((-0.55, 0.8, -0.27), FOV_NEW, SHIFT_NEW)); c1 = P(*project((-1.25, 0.88, -0.6), FOV_NEW, SHIFT_NEW))
            sv.add(f'<line x1="{c0[0]:.1f}" y1="{c0[1]:.1f}" x2="{c1[0]:.1f}" y2="{c1[1]:.1f}" stroke="#D9B98A" stroke-width="4" stroke-linecap="round"/>')

    def dim(s, op=0.6):
        x0, y0 = P(0, 0)
        s.svg.rect(x0, y0, W * SC, H * SC, fill="#000", rx=18, extra=f'opacity="{op}"')

    # --- phần tử ---
    def _mark(s, x, y):
        s.n += 1
        cx, cy = P(x, y)
        s.svg.add(f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="11" fill="#FFD84D" stroke="#111"/>')
        s.svg.text(cx, cy + 5, str(s.n), 13, "#111", "middle", "bold")
        return s.n

    def button(s, x, y, w, h, label, primary=False, kind="tap", sub=None, size=26, mark=True, check=True):
        fill = C["brass"] if primary else C["wood"]
        size = max(size, MIN_TEXT)
        tc = C["room"] if primary else C["text"]
        x1, y1 = P(x, y)
        s.svg.rect(x1, y1, w * SC, h * SC, fill=fill, stroke=C["brass"], sw=1.5, rx=10)
        ty = y1 + h * SC / 2 + (size * SC) * 0.35 - (10 if sub else 0)
        s.svg.text(x1 + w * SC / 2, ty, label, size * SC, tc, "middle", "bold" if primary else "normal")
        if sub:
            s.svg.text(x1 + w * SC / 2, ty + 20, sub, MIN_TEXT * SC, tc if primary else C["dim"], "middle")
        n = s._mark(x + 10, y + 10) if mark else None
        if check: s.items.append((n, label, kind, ("rect", x, y, w, h)))
        return n

    def circle(s, cx, cy, r, label, primary=False, kind="tap", fill=None, mark=True):
        x1, y1 = P(cx, cy)
        s.svg.add(f'<circle cx="{x1:.1f}" cy="{y1:.1f}" r="{r*SC:.1f}" fill="{fill or (C["red"] if primary else C["wood"])}" stroke="{C["brass"]}" stroke-width="2"/>')
        s.svg.text(x1, y1 + 6, label, 15, C["text"], "middle", "bold" if primary else "normal")
        n = s._mark(cx - r * 0.75, cy - r * 0.75) if mark else None
        s.items.append((n, label, kind, ("circle", cx, cy, r)))
        return n

    def label(s, x, y, t, size=24, fill=None, anchor="start", weight="normal"):
        x1, y1 = P(x, y)
        s.svg.text(x1, y1, t, max(size, MIN_TEXT) * SC, fill or C["text"], anchor, weight)

    def box(s, x, y, w, h, fill=None, stroke=None, rx=10):
        x1, y1 = P(x, y)
        s.svg.rect(x1, y1, w * SC, h * SC, fill=fill or C["panel"], stroke=stroke or "none", sw=1.5, rx=rx)

    # --- lớp chú thích ---
    def overlays(s, thumb=True):
        sv = s.svg
        x0, y0 = P(SAFE["left"], SAFE["top"])
        sv.rect(x0, y0, (W - SAFE["left"] - SAFE["right"]) * SC, (H - SAFE["top"] - SAFE["bottom"]) * SC,
                stroke=C["safe"], sw=1.5, extra='stroke-dasharray="8 5"')
        # tai thỏ (vẽ bên trái, có thể nằm bên phải khi xoay máy)
        nx, ny = P(0, H / 2 - 110)
        sv.rect(nx, ny, 34, 110, fill="#000", rx=10)
        # thanh cử chỉ
        gx, gy = P(W / 2 - 200, H - 22)
        sv.rect(gx, gy, 200, 4, fill="#777", rx=2)
        if thumb:
            px, py = P(*THUMB_PIVOT)
            for r, op in [(THUMB_MAX, 0.08), (THUMB_EASY, 0.14)]:
                sv.add(f'<circle cx="{px:.1f}" cy="{py:.1f}" r="{r*SC:.1f}" fill="{C["thumb"]}" opacity="{op}" '
                       f'stroke="{C["thumb"]}" stroke-width="1.5" stroke-dasharray="6 4" clip-path="url(#scr)"/>')
        # chú giải
        ly = OY + H * SC + 46
        lx = 40
        def key(sw_svg, t):
            nonlocal lx
            sv.add(sw_svg.format(x=lx, y=ly - 12))
            sv.text(lx + 30, ly, t, 13, "#333")
            lx += 30 + len(t) * 7 + 26
        key('<rect x="{x}" y="{y}" width="22" height="14" fill="none" stroke="' + C["safe"] + '" stroke-dasharray="5 3" stroke-width="1.5"/>', "Vùng an toàn (chừa tai thỏ, thanh cử chỉ)")
        if thumb:
            key('<rect x="{x}" y="{y}" width="22" height="14" fill="' + C["thumb"] + '" opacity="0.5"/>', "Tầm ngón cái phải: đậm = thoải mái, nhạt = với tới")
        key('<rect x="{x}" y="{y}" width="14" height="14" rx="7" fill="#FFD84D" stroke="#111"/>', "Số phần tử, xem bảng trong menu-ui.md")

    def aim_key(s):
        sv = s.svg
        ly = OY + H * SC + 70
        sv.add(f'<rect x="40" y="{ly-12}" width="22" height="14" fill="url(#hatch)" stroke="{C["aim"]}" stroke-dasharray="4 3"/>')
        sv.text(70, ly, "Vùng ngắm = mặt vải: không đặt nút nào lên đây", 13, "#333")

    def note(s, t, line=0):
        s.svg.text(40, OY + H * SC + 96 + line * 20, t, 13, "#333")

    def save(s, name): s.svg.save(name)

# ---------- Đo ----------
def rect_of(shape):
    if shape[0] == "rect": return shape[1:]
    _, cx, cy, r = shape
    return (cx - r, cy - r, 2 * r, 2 * r)

def point_in_poly(pt, poly):
    x, y = pt; inside = False
    for i in range(len(poly)):
        x1, y1 = poly[i]; x2, y2 = poly[(i + 1) % len(poly)]
        if (y1 > y) != (y2 > y) and x < x1 + (y - y1) * (x2 - x1) / (y2 - y1): inside = not inside
    return inside

def overlaps_cloth(shape):
    x, y, w, h = rect_of(shape)
    pts = [(x + i * w / 8, y + j * h / 8) for i in range(9) for j in range(9)]
    if any(point_in_poly(p, CLOTH) for p in pts): return True
    return any(x <= cx <= x + w and y <= cy <= y + h for cx, cy in CLOTH)

def thumb_dist(shape):
    x, y, w, h = rect_of(shape)
    # điểm gần gốc ngón cái nhất của nút (chỉ cần chạm được một phần)
    nx = min(max(THUMB_PIVOT[0], x), x + w); ny = min(max(THUMB_PIVOT[1], y), y + h)
    return math.hypot(nx - THUMB_PIVOT[0], ny - THUMB_PIVOT[1])

ROWS, ERRORS = [], []
def measure(screen, name, one_hand=True, aim=False):
    for n, label, kind, shape in screen.items:
        x, y, w, h = rect_of(shape)
        safe = x >= SAFE["left"] and y >= SAFE["top"] and x + w <= W - SAFE["right"] and y + h <= H - SAFE["bottom"]
        size_mm = min(w, h) / PX_PER_MM
        big = size_mm >= MIN_TAP_MM - 1e-6 or kind == "drag"
        d = thumb_dist(shape)
        reach = "thoải mái" if d <= THUMB_EASY else ("với tới" if d <= THUMB_MAX else "XA")
        cloth = overlaps_cloth(shape) if aim else False
        ROWS.append((name, n or "", label, f"{w:.0f}x{h:.0f}", f"{size_mm:.1f}", "có" if safe else "KHÔNG",
                     reach if one_hand else "-", ("ĐÈ" if cloth else "không") if aim else "-"))
        if not safe: ERRORS.append(f"{name} #{n} {label}: ra ngoài vùng an toàn")
        if not big: ERRORS.append(f"{name} #{n} {label}: nhỏ hơn {MIN_TAP_MM} mm")
        if one_hand and reach == "XA": ERRORS.append(f"{name} #{n} {label}: ngoài tầm ngón cái")
        if cloth: ERRORS.append(f"{name} #{n} {label}: đè lên mặt vải")

# =====================================================================
# 1. Menu chính (task 49)
s = Screen("1. Menu chính (task 49)", "Scene Menu riêng. Nền là phòng bida, camera lia chậm. Nút chính dồn về nửa phải, trong tầm ngón cái.")
s.table(balls=False, hatch=False, cloth=quad(1.42, 0.71, 0.76, 44, -380), rail=quad(1.54, 0.83, 0.797, 44, -380))
s.dim(0.45)
s.label(160, 140, "CAROM 3 BĂNG", 64, C["brass"], weight="bold")
s.label(160, 190, "Logo và tên game riêng: task 48 / 43", 22, C["dim"])
s.button(1480, 110, 800, 300, "Thế ngày", True, sub="12/01 · chuỗi 5 ngày · chưa giải", size=44)
s.button(1480, 440, 800, 170, "Giải thế", sub="12/30 thế đã giải", size=34)
s.button(1480, 640, 800, 170, "Bài học", sub="1/3 bài xong", size=34)
s.button(2140, 860, 140, 140, "⚙", size=48)
s.label(2120, 935, "Cài đặt", 22, C["dim"], "end")
s.overlays()
measure(s, "Menu chính")
s.save("1-menu-chinh.svg")

# =====================================================================
# 2. Chọn thế (task 50)
s = Screen("2. Chọn thế (task 50)", "Lưới thẻ cuộn ngang, 2 hàng. Vuốt ở đâu cũng cuộn được. Nút “Thế kế tiếp” ở góc phải dưới cho người chơi một tay.")
s.box(0, 0, W, 190, fill=C["panel"], rx=0)
s.button(130, 30, 140, 140, "‹", size=56)
s.label(300, 115, "Giải thế", 40, weight="bold")
s.label(300, 160, "12/30 đã giải", 22, C["dim"])
for i, t in enumerate(["Tất cả", "Chưa giải", "Đã giải"]):
    s.button(1300 + i * 330, 30, 300, 140, t, primary=(i == 0), size=26, mark=(i == 0))
cards = [("Thế 1", "Ba băng cơ bản", 1, "✓ 2 lượt"), ("Thế 2", "Đi ngược", 2, "✓ 1 lượt"),
         ("Thế 3", "Bi dính băng", 2, "Đang dở"), ("Thế 4", "Chéo hai đầu", 3, "Chưa thử"),
         ("Thế 5", "Kéo về", 3, "Chưa thử"), ("Thế 6", "Ép phê dài", 4, "Chưa thử")]
for i in range(12):
    col, row = i // 2, i % 2
    x, y = 140 + col * 360, 230 + row * 400
    if x + 330 > W - 120: break
    nm, sub, d, st = cards[i % 6]
    s.box(x, y, 330, 370, fill=C["wood"], stroke=C["brass"])
    s.box(x + 20, y + 20, 290, 150, fill=C["cloth"], rx=6)
    s.label(x + 25, y + 215, f"{nm.split()[0]} {i+1}", 30, weight="bold")
    s.label(x + 25, y + 255, sub, 22, C["dim"])
    s.label(x + 25, y + 300, "Độ khó " + "●" * d + "○" * (5 - d), 22, C["brass"])
    s.label(x + 25, y + 345, st, 22, "#6FCF97" if st.startswith("✓") else C["text"])
    if i == 0:
        s.items.append((s._mark(x + 20, y + 20), "Thẻ thế (cả thẻ là vùng bấm)", "tap", ("rect", x, y, 330, 370)))
s.label(W - 140, 1020, "→ cuộn ngang", 22, C["dim"], "end")
s.button(1880, 840, 400, 160, "Thế kế tiếp ›", True, sub="Thế 3 · đang dở", size=30)
s.overlays()
measure(s, "Chọn thế", one_hand=False)
s.save("2-chon-the.svg")

# =====================================================================
# 3. Cài đặt (task 51)
s = Screen("3. Cài đặt (task 51)", "Một prefab dùng chung: mở từ menu chính (nền phòng) hoặc từ menu tạm dừng (nền bàn mờ). Đóng là về đúng chỗ đã mở.")
s.dim(0.0)
s.box(0, 0, W, 190, fill=C["panel"], rx=0)
s.label(160, 120, "Cài đặt", 44, weight="bold")
s.button(2140, 30, 140, 140, "✕", size=48)
rows = [("Tiếng bi", "slider", "80%"), ("Nhạc nền", "slider", "40%"), ("Vệt đường bi", "toggle", "Bật"),
        ("Ngôn ngữ", "seg", ("Tiếng Việt", "English")), ("Tay cầm máy (đề xuất)", "seg", ("Phải", "Trái"))]
for i, (t, kind, v) in enumerate(rows):
    y = 220 + i * 160
    s.box(160, y, W - 320, 140, fill=C["panel"])
    s.label(200, y + 85, t, 30)
    if kind == "slider":
        x1, y1 = P(1240, y + 70)
        s.svg.rect(x1, y1 - 3, 700 * SC, 6, fill=C["dim"], rx=3)
        s.svg.rect(x1, y1 - 3, 700 * SC * float(v[:-1]) / 100, 6, fill=C["brass"], rx=3)
        kx = 1240 + 700 * float(v[:-1]) / 100
        s.svg.add(f'<circle cx="{P(kx,0)[0]:.1f}" cy="{y1:.1f}" r="16" fill="{C["brass"]}"/>')
        s.label(2200, y + 85, v, 26, C["dim"], "end")
        s.items.append((s._mark(1240, y + 20), t, "drag", ("rect", 1220, y, 760, 140)))
    elif kind == "toggle":
        s.button(2000, y, 220, 140, v, True, size=28)
    else:
        s.button(1700, y, 250, 140, v[0], True, size=24)
        s.button(1970, y, 250, 140, v[1], size=24, mark=False)
s.overlays()
measure(s, "Cài đặt")
s.note("Danh sách cuộn dọc nếu màn thấp. Lưu ngay khi đổi (PlayerPrefs), không cần nút Lưu. Dòng “Tay cầm máy” chưa có trong task 51: cần chốt.")
s.save("3-cai-dat.svg")

# =====================================================================
# 4. Tạm dừng (task 52)
s = Screen("4. Tạm dừng (task 52)", "Phủ lên bàn chơi. Bi đang chạy thì đứng yên (Time.timeScale = 0, tạm dừng âm thanh), Tiếp tục là chạy tiếp đúng chỗ.")
s.table()
s.dim(0.65)
s.label(160, 200, "Tạm dừng", 48, weight="bold")
s.label(160, 260, "Thế 3 · Bi dính băng", 28, C["dim"])
s.label(160, 305, "Đã dùng 2/5 lượt", 28, C["dim"])
s.button(1480, 140, 800, 200, "Tiếp tục", True, size=40)
s.button(1480, 370, 800, 150, "Chơi lại thế", size=30)
s.button(1480, 550, 800, 150, "Cài đặt", size=30)
s.button(1480, 730, 800, 150, "Về menu", size=30)
s.overlays()
measure(s, "Tạm dừng")
s.note("Chơi lại thế / Về menu khi đã dùng lượt: hỏi xác nhận bằng hộp thoại nhỏ, nút “Có” cũng nằm bên phải.")
s.save("4-tam-dung.svg")

# =====================================================================
# 5a. Trong trận, đang ngắm (task 53)
def ingame_top(s, playing=False):
    s.label(150, 80, "Thế 3 · Bi dính băng", 30, weight="bold")
    s.label(150, 125, "Lượt 3/5 · bi cái: trắng", 24, C["dim"])
    s.button(1820, 30, 140, 140, "≈", size=44, sub="Vệt")
    s.button(1980, 30, 140, 140, "♪", size=44, sub="Âm")
    s.button(2140, 30, 140, 140, "II", size=44, sub="Dừng")

s = Screen("5a. Trong trận: đang ngắm (task 53)", "Bàn dồn sang trái, mọi nút nằm ở cột phải ngoài mặt vải. Ngón cái phải làm được cả lượt: tinh chỉnh hướng, điểm chạm, lực, Bắn.")
s.table()
ingame_top(s)
# điểm chạm
cx, cy, r = 1925, 420, 125
x1, y1 = P(cx, cy)
s.svg.add(f'<circle cx="{x1:.1f}" cy="{y1:.1f}" r="{r*SC:.1f}" fill="#F4F1E8" stroke="{C["brass"]}" stroke-width="2"/>')
s.svg.add(f'<circle cx="{x1:.1f}" cy="{y1:.1f}" r="{r*SC*0.5:.1f}" fill="none" stroke="#999" stroke-dasharray="3 3"/>')
s.svg.add(f'<circle cx="{x1+8:.1f}" cy="{y1-10:.1f}" r="7" fill="{C["red"]}"/>')
s.items.append((s._mark(cx - r * 0.8, cy - r * 0.8), "Điểm chạm (kéo chấm)", "drag", ("circle", cx, cy, r)))
s.label(cx, cy + r + 40, "trô 0.2 · phải 0.1", 20, C["dim"], "middle")
# thanh lực dọc
bx, by, bw, bh = 2140, 230, 140, 560
s.box(bx, by, bw, bh, fill=C["panel"], stroke=C["brass"])
fy = by + bh * 0.4
x1, y1 = P(bx, fy)
s.svg.rect(x1, y1, bw * SC, (by + bh - fy) * SC, fill=C["brass"], rx=8)
s.items.append((s._mark(bx + 10, by + 10), "Thanh lực (kéo dọc)", "drag", ("rect", bx, by, bw, bh)))
s.label(bx + bw / 2, by + bh + 40, "3.6 m/s", 22, C["text"], "middle")
# xem lại (chỉ hiện khi có cú trước)
s.button(1840, 630, 170, 150, "⟲", size=40, sub="Xem lại")
# tinh chỉnh hướng
fx, fy2, fw, fh = 1560, 880, 400, 150
s.box(fx, fy2, fw, fh, fill=C["panel"], stroke=C["brass"])
for k in range(13):
    tx = fx + 20 + k * (fw - 40) / 12
    x1, y1 = P(tx, fy2 + 30)
    s.svg.add(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x1:.1f}" y2="{y1 + (fh-60)*SC*(1 if k % 3 == 0 else 0.6):.1f}" stroke="{C["dim"]}"/>')
s.label(fx + fw / 2, fy2 + fh - 8, "◀ tinh chỉnh hướng ▶", 20, C["text"], "middle")
s.items.append((s._mark(fx + 10, fy2 + 10), "Dải tinh chỉnh hướng (kéo ngang)", "drag", ("rect", fx, fy2, fw, fh)))
# bắn
s.circle(2120, 925, 105, "BẮN", primary=True)
s.overlays()
s.aim_key()
measure(s, "Trong trận (ngắm)", aim=True)
s.note("Ngắm: chạm 1 lần lên bàn = chỉ thẳng tới điểm đó (như hiện nay, cần tay kia hoặc với xa).", 1)
s.note("Kéo trên bàn = xoay hướng tương đối, bắt đầu kéo ở đâu cũng được, nên kéo ở mép phải bàn bằng ngón cái là đủ.", 2)
s.save("5a-trong-tran-ngam.svg")

# =====================================================================
# 5b. Trong trận, bi đang chạy và sau cú đánh
s = Screen("5b. Trong trận: bi đang chạy / sau cú đánh (task 53, chỗ cho task 21)", "Bi chạy: camera nhìn từ trên (task 16), ẩn hết nút ngắm, chỉ còn Tạm dừng. Bi dừng: thẻ kết quả + nút hành động ở cột phải.")
s.table(hatch=False, cue=False)
ingame_top(s, playing=True)
s.box(130, 860, 1380, 160, fill=C["panel"], stroke=C["brass"])
s.label(170, 925, "Chưa ăn điểm: chạm bi thứ hai khi mới 2 băng", 30, C["text"], weight="bold")
s.label(170, 980, "Thẻ kết quả + gợi ý: nội dung do task 21 quyết định, đặt ở dải dưới, ngoài mặt vải", 22, C["dim"])
s.button(1840, 250, 420, 150, "Xem lại", size=32)
s.button(1840, 430, 420, 150, "Gợi ý", size=32, sub="còn 1")
s.button(1840, 820, 420, 200, "Đánh tiếp", True, size=38, sub="Lượt 4/5")
s.overlays()
s.aim_key()
measure(s, "Sau cú đánh", aim=True)
s.note("Khi bi đang chạy chỉ hiện nút Tạm dừng (và Vệt, Âm). Thắng thế: nút chính đổi thành “Thế kế tiếp”, thêm “Về danh sách”.", 1)
s.save("5b-trong-tran-sau-cu.svg")

# =====================================================================
# 0. Sơ đồ luồng
f = Svg(1280, 800)
f.text(40, 36, "Sơ đồ luồng màn hình (task 47)", 22, "#111", weight="bold")
f.text(40, 60, "Hộp liền: task 49–53 làm. Hộp nét đứt: thuộc task khác. Hộp tím: lớp phủ, mở đè lên màn đang có. [Back] = nút quay lại của Android.", 14, "#555")

def node(x, y, w, h, t, sub="", kind="main"):
    fill = {"main": "#F3E9D7", "scene": "#E3EEE7", "other": "#F4F4F4", "overlay": "#E8E6F3"}[kind]
    dash = 'stroke-dasharray="6 4"' if kind == "other" else ""
    f.rect(x, y, w, h, fill=fill, stroke="#555", sw=1.5, rx=10, extra=dash)
    f.text(x + w / 2, y + (h / 2 if not sub else h / 2 - 6) + 5, t, 15, "#111", "middle", "bold")
    if sub: f.text(x + w / 2, y + h / 2 + 16, sub, 12, "#555", "middle")

def path(pts, both=False, dash=False):
    d = "M" + " L".join(f"{x:.0f},{y:.0f}" for x, y in pts)
    f.add(f'<path d="{d}" fill="none" stroke="#444" stroke-width="1.6" '
          f'{"stroke-dasharray=\"6 4\"" if dash else ""} {"marker-start=\"url(#arr)\"" if both else ""} marker-end="url(#arr)"/>')

def lab(x, y, t, anchor="start"): f.text(x, y, t, 12, "#333", anchor)

# hai scene
f.rect(30, 90, 560, 680, fill="none", stroke="#9AB", sw=1, rx=14, extra='stroke-dasharray="3 3"')
f.text(44, 112, "Scene Menu (task 49)", 13, "#567", weight="bold")
f.rect(700, 90, 550, 680, fill="none", stroke="#9AB", sw=1, rx=14, extra='stroke-dasharray="3 3"')
f.text(714, 112, "Scene Bàn chơi (CaromTable)", 13, "#567", weight="bold")

node(60, 140, 200, 56, "Mở app", "logo, nạp dữ liệu", "scene")
node(60, 330, 200, 90, "Menu chính", "task 49 · hình 1")
node(60, 560, 200, 70, "Cài đặt", "task 51 · hình 3", "overlay")
node(330, 260, 190, 70, "Chọn thế", "task 50 · hình 2")
node(330, 420, 190, 70, "Danh sách bài học", "task 26", "other")
node(610, 260, 70, 230, "", "", "scene")
f.text(645, 365, "Màn", 14, "#111", "middle", "bold"); f.text(645, 383, "chờ", 14, "#111", "middle", "bold")
f.text(645, 403, "task 49", 11, "#555", "middle")

path([(160, 196), (160, 330)])
path([(160, 420), (160, 560)], both=True); lab(170, 495, "⚙  /  ✕, [Back]")
path([(260, 350), (300, 350), (300, 295), (330, 295)], both=True); lab(268, 285, "Giải thế")
path([(260, 375), (610, 375)]); lab(380, 368, "Thế ngày")
path([(260, 400), (300, 400), (300, 455), (330, 455)], dash=True); lab(268, 472, "Bài học")
path([(520, 295), (610, 295)]); lab(528, 287, "chọn 1 thế")
path([(520, 455), (610, 455)], dash=True)
lab(60, 670, "[Back] ở Menu chính → hỏi “Thoát game?”.")
lab(60, 690, "[Back] ở Chọn thế → Menu chính.")
lab(60, 710, "Thế ngày đã giải hôm nay → không vào bàn, hiện kết quả + nút chia sẻ (task 25).")
lab(60, 730, "Màn chờ đi cả hai chiều: vào bàn chơi và về menu.")

# trong trận
f.rect(745, 135, 270, 440, fill="#FBF8F2", stroke="#B08D57", sw=1.5, rx=12)
f.text(758, 155, "Trong trận", 13, "#8a6a35", weight="bold")
node(780, 170, 200, 70, "Ngắm", "task 53 · hình 5a")
node(780, 320, 200, 70, "Bi chạy", "camera từ trên · hình 5b")
node(780, 470, 200, 70, "Kết quả cú đánh", "task 21 · hình 5b", "other")
node(780, 660, 200, 70, "Giải xong thế", "task 21, Elo task 23", "other")
node(1070, 170, 160, 70, "Cài đặt", "cùng prefab", "overlay")
node(1070, 320, 160, 70, "Tạm dừng", "task 52 · hình 4", "overlay")

path([(680, 375), (720, 375), (720, 205), (780, 205)])
path([(880, 240), (880, 320)]); lab(888, 285, "Bắn")
path([(880, 390), (880, 470)]); lab(888, 435, "bi dừng")
path([(980, 505), (1000, 505), (1000, 220), (980, 220)]); lab(1004, 490, "Đánh tiếp")
path([(780, 495), (760, 495), (760, 355), (780, 355)]); lab(764, 430, "Xem lại")
path([(880, 540), (880, 660)], dash=True); lab(888, 605, "ăn điểm, xong thế")
path([(1015, 355), (1070, 355)], both=True); lab(1020, 345, "II / [Back]")
path([(1150, 320), (1150, 240)], both=True); lab(1156, 285, "Cài đặt / ✕")
lab(1060, 415, "Mở được ở mọi trạng thái")
lab(1060, 432, "trong khung “Trong trận”.")
lab(1060, 456, "Tiếp tục → đúng chỗ cũ,")
lab(1060, 473, "  bi đang chạy chạy tiếp.")
lab(1060, 497, "Chơi lại thế → Ngắm,")
lab(1060, 514, "  đặt lại bi, lượt về 0.")
lab(1060, 538, "Về menu → Màn chờ →")
lab(1060, 555, "  Menu chính.")
path([(780, 695), (645, 695), (645, 490)], dash=True); lab(655, 715, "Về danh sách → Chọn thế")
lab(990, 690, "Thế kế tiếp → Ngắm")
lab(990, 707, "(nạp thế mới, giữ scene)")
f.save("luong-man-hinh.svg")

# ---------- In bảng đo ----------
print(f"Khung 2400x1080, máy {DIAG_IN} inch: {PX_PER_MM:.2f} px/mm; nút nhỏ nhất {MIN_TAP_MM} mm = {MIN_TAP_MM*PX_PER_MM:.0f} px")
print(f"Ngón cái: gốc {THUMB_PIVOT}, thoải mái <= {THUMB_EASY:.0f} px, với tới <= {THUMB_MAX:.0f} px")
fmt = lambda q: "[" + ", ".join(f"({x:.0f},{y:.0f})" for x, y in q) + "]"
print(f"Mặt vải hiện tại (vfov {FOV_NOW}): {fmt(CLOTH_NOW)}")
print(f"Mặt vải đề xuất (vfov {FOV_NEW}, dịch {SHIFT_NEW}px): {fmt(CLOTH)}")
print()
print("| Màn | # | Phần tử | Cỡ (px) | Cạnh nhỏ (mm) | Trong vùng an toàn | Tầm ngón cái | Đè mặt vải |")
print("|---|---|---|---|---|---|---|---|")
for r in ROWS: print("| " + " | ".join(str(v) for v in r) + " |")
print()
if ERRORS:
    print("LỖI:"); [print(" - " + e) for e in ERRORS]; sys.exit(1)
print("Đạt hết.")
