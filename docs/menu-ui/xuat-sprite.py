# Xuất nền nút 9-slice, icon, đồng xu, huy hiệu rank ra PNG cho Unity (task 48).
# Chạy từ gốc repo: python docs/menu-ui/xuat-sprite.py
# Chỉ xuất vài ảnh: thêm một phần tên, ví dụ: python docs/menu-ui/xuat-sprite.py CueShard
# Cần: Pillow và Edge hoặc Chrome (đặt biến BROWSER nếu không ở chỗ mặc định).
#
# Hình vẽ theo đơn vị của prototype (960 x 432). Xuất 2,5 lần nên 1 px của sprite bằng 1 đơn vị
# trong Canvas tham chiếu 2400 x 1080. Ghi đè PNG cũ, giữ nguyên .meta (viền 9-slice nằm trong đó).
# Đổi BORDER của tấm nào thì sửa lại Border của sprite đó trong Unity.
import glob, math, os, re, shutil, subprocess, sys, tempfile
from PIL import Image, ImageChops, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "App", "Art", "UI")
RANK_SVG = os.path.join(ROOT, "docs", "menu-ui", "prototype", "rank-icons")
K = 2.5

DEFS = '''<svg width="0" height="0" style="position:absolute"><defs>
<linearGradient id="mnEdge" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff6d8"/><stop offset="0.45" stop-color="#d9ad62"/><stop offset="1" stop-color="#5e3f16"/></linearGradient>
<radialGradient id="mnWine" cx="0.5" cy="0.3" r="0.85"><stop offset="0" stop-color="#9c3442"/><stop offset="0.6" stop-color="#651d29"/><stop offset="1" stop-color="#34090f"/></radialGradient>
<linearGradient id="mnWood" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5c3d27"/><stop offset="0.5" stop-color="#3b2516"/><stop offset="1" stop-color="#1e120a"/></linearGradient>
<pattern id="mnGrain" width="120" height="9" patternUnits="userSpaceOnUse"><path d="M0 2 Q30 0 60 3 T120 2 M0 6.5 Q40 8.5 80 6 T120 7" fill="none" stroke="#000" stroke-opacity="0.18" stroke-width="0.8"/><path d="M0 4.3 Q50 3 120 4.6" fill="none" stroke="#ffd9a8" stroke-opacity="0.06" stroke-width="0.8"/></pattern>
<radialGradient id="mnVig" cx="0.5" cy="0.45" r="0.7"><stop offset="0.55" stop-color="#0d0205" stop-opacity="0"/><stop offset="1" stop-color="#0d0205" stop-opacity="0.55"/></radialGradient>
<linearGradient id="mnGloss" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity="0.2"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>
<linearGradient id="mnShine" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset="0.5" stop-color="#fff3d0" stop-opacity="0.35"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>
<radialGradient id="mnCoin" cx="0.38" cy="0.3" r="0.8"><stop offset="0" stop-color="#fff1c8"/><stop offset="0.45" stop-color="#d6a95e"/><stop offset="1" stop-color="#6b4a1c"/></radialGradient>
<radialGradient id="mnCoinIn" cx="0.5" cy="0.35" r="0.7"><stop offset="0" stop-color="#7a2433"/><stop offset="1" stop-color="#2c070d"/></radialGradient>
<radialGradient id="mnPillWine" cx="0.5" cy="0.3" r="0.8"><stop offset="0" stop-color="#7a2433"/><stop offset="1" stop-color="#34090f"/></radialGradient>
<linearGradient id="mnPillOn" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#f6dc9c"/><stop offset="0.55" stop-color="#c99b4f"/><stop offset="1" stop-color="#8a5a22"/></linearGradient>
<linearGradient id="mnTrack" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#140c0a" stop-opacity="0.75"/><stop offset="0.5" stop-color="#2e1e16" stop-opacity="0.55"/><stop offset="1" stop-color="#140c0a" stop-opacity="0.75"/></linearGradient>
<linearGradient id="mnFill" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff"/><stop offset="0.45" stop-color="#e9e9e9"/><stop offset="1" stop-color="#a0a0a0"/></linearGradient>
<linearGradient id="cueShade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity="0.55"/><stop offset="0.3" stop-color="#fff" stop-opacity="0.08"/><stop offset="0.55" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="0.6"/></linearGradient>
<radialGradient id="spCue" cx="0.38" cy="0.32" r="0.75"><stop offset="0" stop-color="#fff"/><stop offset="0.45" stop-color="#f3eee2"/><stop offset="0.8" stop-color="#c9c0ae"/><stop offset="1" stop-color="#8f877a"/></radialGradient>
<radialGradient id="spRim" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#fff1c8"/><stop offset="0.78" stop-color="#e3bd76"/><stop offset="0.9" stop-color="#d6a95e"/><stop offset="1" stop-color="#6b4a1c"/></radialGradient>
<radialGradient id="tbFelt" cx="0.5" cy="0.45" r="0.65"><stop offset="0" stop-color="#4f9a72"/><stop offset="0.6" stop-color="#2F6B4F"/><stop offset="1" stop-color="#1c4433"/></radialGradient>
<radialGradient id="tbW" cx="0.35" cy="0.3" r="0.8"><stop offset="0" stop-color="#fff"/><stop offset="0.5" stop-color="#ECE6DA"/><stop offset="1" stop-color="#8f877a"/></radialGradient>
<radialGradient id="tbY" cx="0.35" cy="0.3" r="0.8"><stop offset="0" stop-color="#fff3b8"/><stop offset="0.45" stop-color="#E8C33A"/><stop offset="1" stop-color="#7d5f10"/></radialGradient>
<radialGradient id="tbR" cx="0.35" cy="0.3" r="0.8"><stop offset="0" stop-color="#ff9a8f"/><stop offset="0.45" stop-color="#C8262D"/><stop offset="1" stop-color="#5c0d12"/></radialGradient>
</defs></svg>'''

ITEMS = []      # (đường dẫn trong OUT, rộng, cao, svg)


def f(v):
    return f"{v:.2f}".rstrip("0").rstrip(".")


def add(path, w, h, body, vb=None):
    ITEMS.append((path, w, h, f'<svg width="{f(w)}" height="{f(h)}" viewBox="{vb or f"0 0 {f(w)} {f(h)}"}">{body}</svg>'))


def notch(x, y, X, Y, r, d=0.0):
    """Khung góc khuyết, thụt vào d. Cung góc giữ nguyên tâm nên viền trong song song viền ngoài."""
    rho = r + d
    s = math.sqrt(rho * rho - d * d)
    a = f"A{f(rho)} {f(rho)} 0 0 0"
    return (f"M{f(x+s)} {f(y+d)} H{f(X-s)} {a} {f(X-d)} {f(y+s)} V{f(Y-s)} {a} {f(X-s)} {f(Y-d)} "
            f"H{f(x+s)} {a} {f(x+d)} {f(Y-s)} V{f(y+s)} {a} {f(x+s)} {f(y+d)} Z")


# ---------- Tấm nền 9-slice ----------
# Mặt tấm chừa 1 đơn vị trên và hai bên, 3 đơn vị dưới (có gờ hoặc bóng dày 2). Vì vậy tâm mặt tấm cao hơn
# tâm ảnh 2,5 px: EditorUiKit.PlateFaceOffsetY.
LINE = "#7e6642"        # viền mảnh, trầm của mọi khung không bấm được


def vgrad(id, stops):
    n = len(stops) - 1
    return (f'<linearGradient id="{id}" x1="0" y1="0" x2="0" y2="1">'
            + "".join(f'<stop offset="{f(i / n)}" stop-color="{c}"/>' for i, c in enumerate(stops)) + "</linearGradient>")


def button(name, face, edge, hairline, hair_opacity, lip, grain=False, radial=None):
    """Khuôn chung của mọi nút hành động: góc khuyết 19 px, viền ngoài sáng, rãnh tối, chỉ trong, gờ dưới.
    Các loại chỉ khác màu. Border trong Unity: trái, phải, trên 40, dưới 45."""
    w, h, r = 80, 64, 7.6
    x, y, X, Y = 1.8, 1.8, w - 1.8, h - 3.8         # viền ngoài dày 1.6, nằm giữa đường này
    p = notch(x, y, X, Y, r)
    fill = f"url(#{name}F)"
    g = f'<path d="{p}" fill="url(#mnGrain)"/>' if grain else ""
    add(f"Plates/T_UI_Button_{name}.png", w, h, f'''<defs>{radial or vgrad(name + "F", face)}{vgrad(name + "E", edge)}</defs>
<path d="{p}" transform="translate(0 2)" fill="{lip}" stroke="{lip}" stroke-width="1.6"/>
<path d="{p}" fill="{fill}"/>{g}
<path d="{notch(x, y, X, Y, r, 1.4)}" fill="none" stroke="#120804" stroke-opacity="0.55" stroke-width="1.2"/>
<path d="{notch(x, y, X, Y, r, 3.4)}" fill="none" stroke="{hairline}" stroke-opacity="{hair_opacity}" stroke-width="0.8"/>
<path d="{p}" fill="none" stroke="url(#{name}E)" stroke-width="1.6"/>''')


BRASS = ("#e5cd9a", "#a88753", "#5d4524")
button("Primary", ("#f6e0a4", "#d7ab59", "#9e7129"), ("#fff5d9", "#d6ae65", "#7c5720"), "#5a380e", 0.55, "#4a300e")
button("Secondary", ("#4d3221", "#311e13", "#1e110a"), BRASS, "#e5cd9a", 0.36, "#0e0704", grain=True)
button("Destructive", ("#a82633", "#7f1823", "#580e16"), ("#f7b0b0", "#d46e6e", "#7a2c2c"), "#ffd2d2", 0.38, "#2c0609")
# Nút lớn nhất ở Menu chính (Đấu hạng, Thế ngày): cùng khuôn, nền nhung đỏ rượu.
button("Velvet", None, BRASS, "#e5cd9a", 0.36, "#1c0509",
       radial='<radialGradient id="VelvetF" cx="0.5" cy="0.3" r="0.85"><stop offset="0" stop-color="#8a2c3a"/><stop offset="0.6" stop-color="#5e1a26"/><stop offset="1" stop-color="#34090f"/></radialGradient>')


def panel(name, w, h, r, fill, grain=False):
    """Khung tĩnh, không bấm được: một đường viền trầm, không chỉ trong, không ánh sáng, để lùi làm nền."""
    p = notch(1.5, 1.5, w - 1.5, h - 3.5, r)
    g = f'<path d="{p}" fill="url(#mnGrain)"/>' if grain else ""
    add(f"Plates/{name}.png", w, h, f'''<path d="{p}" transform="translate(0 2)" fill="#0c0304" fill-opacity="0.6"/>
<path d="{p}" fill="url(#{fill})"/>{g}<path d="{p}" fill="url(#mnVig)" stroke="{LINE}" stroke-width="0.9"/>''')


def card(name, stroke, edge):
    """Thẻ bấm được (thế bi, bài học, cây cơ): khuôn thẻ riêng, không phải nút hành động."""
    w, h, r = 132, 152, 12
    x, y, X, Y = 3, 3, w - 3, h - 8
    p = notch(x, y, X, Y, r)
    l, t = x + 8, y + h * 0.28
    add(f"Plates/{name}.png", w, h, f'''
<path d="{p}" transform="translate(0 5)" fill="#14060a" stroke="#3e2710" stroke-width="{edge}"/>
<path d="{p}" fill="url(#mnWood)" stroke="{stroke}" stroke-width="{edge}"/><path d="{p}" fill="url(#mnGrain)"/>
<path d="{p}" fill="url(#mnVig)"/>
<path d="M{x+r+6} {y+7} H{X-r-6} Q{X-10} {y+7} {X-8} {f(t)} Q{w/2} {f(t+h*.08)} {l} {f(t)} Q{x+10} {y+7} {x+r+6} {y+7} Z" fill="url(#mnGloss)"/>
<path d="{notch(x,y,X,Y,r,6)}" fill="none" stroke="#1a0508" stroke-width="1.6" opacity="0.7"/>
<path d="{notch(x,y,X,Y,r,7.2)}" fill="none" stroke="#f0d49c" stroke-width="0.8" opacity="0.5"/>''')


panel("T_UI_Plate_Wine", 160, 112, 13, "mnWine")
panel("T_UI_Plate_WineSmall", 120, 72, 9, "mnWine")
panel("T_UI_Plate_Wood", 160, 72, 9, "mnWood", grain=True)
card("T_UI_Plate_WoodCard", "url(#mnEdge)", 2.5)
card("T_UI_Plate_WoodCardSelected", "#fff0c2", 4)

# Vệt sáng chạy qua nút, đặt trong object có Mask
add("Plates/T_UI_Shine.png", 80, 16, '<rect width="80" height="16" fill="url(#mnShine)"/>')


# ---------- Viên thuốc, thanh kéo ----------
def pill(name, w, h, fill, stroke, sw=1.5, top=None, r=None):
    i = 1 + sw / 2
    r = r or (h - 2 * i) / 2
    hl = (f'<rect x="{i+sw}" y="{i+sw}" width="{w-2*i-2*sw}" height="{h-2*i-2*sw}" rx="{r-sw}" fill="none" '
          f'stroke="{top[0]}" stroke-opacity="{top[1]}" stroke-width="1"/>') if top else ""
    add(f"Pills/{name}.png", w, h, f'<rect x="{i}" y="{i}" width="{w-2*i}" height="{h-2*i}" rx="{f(r)}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>{hl}')


pill("T_UI_Pill_Wine", 64, 36, "url(#mnPillWine)", LINE, 1)
pill("T_UI_Bar_Track", 32, 12, "#1e0609", "#c99b4f", 1.2)
pill("T_UI_Bar_Fill", 32, 12, "url(#mnFill)", "none", 0)
pill("T_UI_Power_Track", 46, 80, "url(#mnTrack)", "#c99b4f", 2, top=("#fff0c8", 0.25), r=14)


# ---------- Segmented control: máng gỗ đồng lõm, mục đang chọn là tấm đồng nổi ----------
add("Segments/T_UI_Segment_Track.png", 40, 44.8, f'''<defs>{vgrad("sgT", ("#160d08", "#24160e"))}
<linearGradient id="sgIn" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0.65"/><stop offset="0.22" stop-color="#000" stop-opacity="0"/></linearGradient></defs>
<rect x="0.8" y="0.8" width="38.4" height="43.2" rx="4.4" fill="url(#sgT)"/><rect x="0.8" y="0.8" width="38.4" height="43.2" rx="4.4" fill="url(#sgIn)"/>
<rect x="0.8" y="0.8" width="38.4" height="43.2" rx="4.4" fill="none" stroke="#7d643d" stroke-width="0.9"/>''')
add("Segments/T_UI_Segment_Tile.png", 40, 40, f'''<defs>{vgrad("sgO", ("#f3dc9d", "#d5a958", "#b18234"))}</defs>
<rect x="0.8" y="1.8" width="38.4" height="37.4" rx="4" fill="#000" fill-opacity="0.6"/>
<rect x="0.8" y="0.8" width="38.4" height="37" rx="4" fill="url(#sgO)" stroke="#fff0c7" stroke-width="0.8"/>''')
# Huy hiệu trạng thái không bấm được (Equipped ở màn Cây cơ).
add("Segments/T_UI_Badge.png", 40, 40, f'<rect x="0.8" y="0.8" width="38.4" height="38.4" rx="4.4" fill="#5e212b" stroke="{LINE}" stroke-width="0.9"/>')


# ---------- Đồng xu, quả bi ----------
# Nút tròn dùng chung: lòng đỏ rượu, vành đồng đôi có rãnh ở giữa.
add("Coins/T_UI_Coin_Wine.png", 64, 64, '''<defs><radialGradient id="icF" cx="0.5" cy="0.32" r="0.72"><stop offset="0" stop-color="#7b2232"/><stop offset="0.6" stop-color="#4d121d"/><stop offset="1" stop-color="#340b12"/></radialGradient></defs>
<circle cx="50" cy="50" r="49" fill="#e6c989"/><circle cx="50" cy="50" r="45.6" fill="#5c4019"/><circle cx="50" cy="50" r="43.4" fill="#e6c989"/>
<circle cx="50" cy="50" r="41.2" fill="url(#icF)" stroke="#1a0508" stroke-width="1"/>''', "0 0 100 100")
add("Coins/T_UI_Coin_Gold.png", 64, 64, '''<circle cx="50" cy="50" r="48" fill="url(#mnCoin)" stroke="#4a2f10" stroke-width="2"/>
<circle cx="50" cy="50" r="43" fill="none" stroke="#fff3cc" stroke-width="1.2" opacity="0.6"/><circle cx="50" cy="50" r="38" fill="url(#mnCoin)" stroke="#5e3f16" stroke-width="1.5"/>
<path d="M22 34 Q50 10 78 34" fill="none" stroke="#fff" stroke-width="3" opacity="0.18" stroke-linecap="round"/>''', "0 0 100 100")
# Viên bi trắng làm nền icon ở bốn nút Menu chính và màn Tạm dừng.
add("Coins/T_UI_Coin_White.png", 64, 64, '''<defs><radialGradient id="cwBall" cx="0.38" cy="0.3" r="0.8"><stop offset="0" stop-color="#fff"/><stop offset="0.42" stop-color="#f8f3e7"/><stop offset="0.78" stop-color="#d3c8b2"/><stop offset="1" stop-color="#82786a"/></radialGradient>
<radialGradient id="cwEdge"><stop offset="0.8" stop-color="#3a2a1c" stop-opacity="0"/><stop offset="1" stop-color="#3a2a1c" stop-opacity="0.45"/></radialGradient></defs>
<circle cx="50" cy="50" r="48" fill="url(#cwBall)"/><circle cx="50" cy="50" r="48" fill="url(#cwEdge)"/><ellipse cx="33" cy="20" rx="13" ry="7" transform="rotate(-28 33 20)" fill="#fff" opacity="0.9"/>''', "0 0 100 100")
add("Coins/T_UI_Coin_Money.png", 32, 32, '''<circle cx="12" cy="12" r="10.8" fill="url(#mnCoin)" stroke="#4a2f10" stroke-width="1.2"/>
<circle cx="12" cy="12" r="6.8" fill="none" stroke="#6b4a1c" stroke-width="1.2"/><path d="M12 8.5v7" stroke="#6b4a1c" stroke-width="1.6" stroke-linecap="round"/>''', "0 0 24 24")
for n, g in (("White", "tbW"), ("Yellow", "tbY"), ("Red", "tbR")):
    add(f"Coins/T_UI_Ball_{n}.png", 32, 32, f'<circle cx="16" cy="16" r="15.4" fill="url(#{g})"/><ellipse cx="11" cy="9.6" rx="3.6" ry="2.8" fill="#fff" opacity="0.85"/>')
    # Bản lớn cho khung xem hai bi trong trận: bi sát mép ảnh để hai bi chạm nhau đúng tỉ lệ.
    add(f"Coins/T_UI_BallLarge_{n}.png", 80, 80, f'<circle cx="16" cy="16" r="15.9" fill="url(#{g})"/><ellipse cx="11" cy="9.6" rx="3.6" ry="2.8" fill="#fff" opacity="0.85"/>', "0 0 32 32")
add("Coins/T_UI_Spin_Ball.png", 106, 106, '''<circle cx="53" cy="53" r="52.6" fill="url(#spRim)"/><circle cx="53" cy="53" r="47" fill="url(#spCue)"/>
<circle cx="53" cy="53" r="24.3" fill="none" stroke="#5a4024" stroke-opacity="0.55" stroke-width="1.5" stroke-dasharray="4 3.6"/>
<path d="M53 6 V100 M6 53 H100" stroke="#5a4024" stroke-opacity="0.25" stroke-width="1"/>''')
add("Coins/T_UI_Mini_Table.png", 112, 48, '''<rect x="0.5" y="0.5" width="111" height="47" rx="6" fill="#4a2c20"/>
<rect x="4" y="4" width="104" height="40" rx="2" fill="url(#tbFelt)" stroke="#123a29" stroke-width="1"/>''')


# ---------- Cây cơ trên thanh lực: đầu cơ ở trên ----------
def power_cue():
    L, hw = 330.0, lambda u: 4.6 - (4.6 - 1.75) * u
    parts = [(0, .03, "#111"), (.03, .04, "#d4a85a"), (.04, .22, "#2a160a"), (.22, .24, "#d4a85a"), (.24, .47, "#4f2f18"),
             (.47, .49, "#d4a85a"), (.49, .97, "#e3c9a0"), (.97, .99, "#f4efe2"), (.99, 1, "#2f4560")]
    quad = lambda a, b, c: f'<polygon points="{f(a*L)},{f(-hw(a))} {f(b*L)},{f(-hw(b))} {f(b*L)},{f(hw(b))} {f(a*L)},{f(hw(a))}" fill="{c}"/>'
    s = "".join(quad(*p) for p in parts)
    s += '<path d="M79.2 -3.92 L148.5 0 L79.2 3.92 Z" fill="#140c08"/><path d="M79.2 -2.15 L115.5 0 L79.2 2.15 Z" fill="#4f2f18" opacity="0.55"/>'
    add("Pills/T_UI_Power_Cue.png", 12, 332, f'<g transform="translate(6 331) rotate(-90)">{s}{quad(0, 1, "url(#cueShade)")}</g>')


power_cue()

# ---------- Icon nét, màu trắng: tô màu bằng Image.color ----------
ICONS = {
    "Settings": "M9 12a3 3 0 1 0 6 0a3 3 0 1 0-6 0M5 12a7 7 0 1 0 14 0a7 7 0 1 0-14 0M12 2v3M12 19v3M2 12h3M19 12h3M4.9 4.9 7 7M17 17l2.1 2.1M4.9 19.1 7 17M17 7l2.1-2.1",
    "Back": "M15 5l-7 7 7 7M8 12h12",
    "Close": "M6 6l12 12M18 6 6 18",
    "Next": "M9 5l7 7-7 7",
    "Play": "M8 5v14l11-7z",
    "Restart": "M20 12a8 8 0 1 1-2.3-5.7M20 4v5h-5",
    "Home": "M4 11l8-7 8 7M6 9.5V20h12V9.5",
    "Replay": "M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0M10 8.5v7l6-3.5z",
    "Hint": "M9 18h6M10 21h4M12 3a6 6 0 0 0-3.5 10.9c.6.5 1 1.2 1 2.1h5c0-.9.4-1.6 1-2.1A6 6 0 0 0 12 3z",
    "Sound": "M4 9h4l5-4v14l-5-4H4zM17 9a4 4 0 0 1 0 6M19.5 6.5a8 8 0 0 1 0 11",
    "SoundOff": "M4 9h4l5-4v14l-5-4H4zM17 9.5l5 5M22 9.5l-5 5",
    "Music": "M9 18V6l10-2v12M4 18a2.5 2.5 0 1 0 5 0a2.5 2.5 0 1 0-5 0M14 16a2.5 2.5 0 1 0 5 0a2.5 2.5 0 1 0-5 0",
    "Trail": "M3 20c3-1 4-4 6-6M11 12c1-1 2-2 3.5-3M15 6a3 3 0 1 0 6 0a3 3 0 1 0-6 0",
    "Language": "M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0M3 12h18M12 3c2.8 3 2.8 15 0 18M12 3c-2.8 3-2.8 15 0 18",
    "Phone": "M2 8a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2zM17 10v4",
    "Daily": "M3 7a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2zM3 10h18M8 3v4M16 3v4M9.5 15.5a2.5 2.5 0 1 0 5 0a2.5 2.5 0 1 0-5 0",
    "Puzzles": "M3.5 17a2.5 2.5 0 1 0 5 0a2.5 2.5 0 1 0-5 0M15.5 17a2.5 2.5 0 1 0 5 0a2.5 2.5 0 1 0-5 0M9.5 6a2.5 2.5 0 1 0 5 0a2.5 2.5 0 1 0-5 0M7.2 14.8l3.3-6.3M16.8 14.8l-3.3-6.3",
    "Lessons": "M5 4h11a3 3 0 0 1 3 3v13H8a3 3 0 0 1-3-3zM5 17a3 3 0 0 1 3-3h11M9 8h6",
    "Cues": "M3 21L17.5 6.5M16 5l3 3M18.2 3.8l2 2M5 16.5l2.5 2.5",
    "Check": "M5 12.5l4.5 4.5L19 7.5",
    "Menu": "M4 6.5h16M4 12h16M4 17.5h16",
    "Leave": "M10 4H5v16h5M14.5 8l4 4-4 4M18.5 12H10",
    "Lock": "M6 11h12v9H6zM8.5 11V8a3.5 3.5 0 0 1 7 0v3M12 14.5v2",
}
FILLED = {
    "Pause": "M7 5h3v14H7zM14 5h3v14h-3z",
    "Streak": "M12 3c1 4 5 5.5 5 10a5 5 0 0 1-10 0c0-2.2 1-3.7 2.2-4.7.4 1.9 1.4 2.9 2.4 3.2-.4-3 .1-5.8.4-8.5z",
    "Diamond": "M12 3l8 9-8 9-8-9z",
}
STROKE = 'stroke="#fff" stroke-linecap="round" stroke-linejoin="round"'
for n, d in ICONS.items():
    add(f"Icons/T_UI_Icon_{n}.png", 51.2, 51.2, f'<path d="{d}" fill="none" {STROKE} stroke-width="2.2"/>', "0 0 24 24")
for n, d in FILLED.items():
    add(f"Icons/T_UI_Icon_{n}.png", 51.2, 51.2, f'<path d="{d}" fill="#fff" {STROKE} stroke-width="1.2"/>', "0 0 24 24")
add("Icons/T_UI_Icon_DiamondEmpty.png", 51.2, 51.2, f'<path d="{FILLED["Diamond"]}" fill="none" {STROKE} stroke-width="2"/>', "0 0 24 24")
add("Icons/T_UI_Icon_Ranked.png", 51.2, 51.2, f'''<g {STROKE} stroke-width="2"><path fill="none" d="M7 3.5h10v5a5 5 0 0 1-10 0Z M7 5.5H4.5v1.5a3.5 3.5 0 0 0 3.3 3.5 M17 5.5h2.5v1.5a3.5 3.5 0 0 1-3.3 3.5 M12 13.5v3.5 M9.5 17h5l1 3.5h-7Z"/>
<path d="M12 5.6l.75 1.5 1.65.25-1.2 1.15.3 1.65-1.5-.8-1.5.8.3-1.65-1.2-1.15 1.65-.25Z" fill="#fff" stroke-width="0.6"/></g>''', "0 0 24 24")

# ---------- Mảnh cơ (task 65): cây cơ gãy đôi, có màu sẵn, đừng tô bằng Image.color ----------
def cue_shard():
    # Vẽ nằm ngang quanh trục y = 0 rồi xoay chéo. Hai vết gãy khớp răng cưa với nhau, hở một khe sáng.
    butt = "M-23 -7.2 H1.5 L-1.8 -3.6 L4.6 -0.6 L-0.8 2.6 L2.6 7.2 H-23 Q-25.6 7.2 -25.6 4.6 V-4.6 Q-25.6 -7.2 -23 -7.2Z"
    tip = "M8 -6.4 L4.6 -3.4 L10.4 -0.2 L5.4 3 L8.8 6.4 L25 5.4 V-5.4Z"
    chips = "M1.6 -14.2 L5.2 -11.4 L2.4 -9.4Z M6.6 9.6 L10.8 12.2 L6 14.6Z"
    edge = 'stroke="#2a0d08" stroke-width="2.6" stroke-linejoin="round"'
    body = f'''<defs><clipPath id="csButt"><path d="{butt}"/></clipPath><clipPath id="csTip"><path d="{tip}"/></clipPath>
<linearGradient id="csGem" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8ff0c0"/><stop offset="0.45" stop-color="#2fa873"/><stop offset="1" stop-color="#0f4a33"/></linearGradient>
<linearGradient id="csWood" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff3d2"/><stop offset="0.5" stop-color="#ecc98c"/><stop offset="1" stop-color="#a8763c"/></linearGradient></defs>
<g transform="translate(32 32) rotate(-45)"><path d="{butt} {tip} {chips}" fill="#2a0d08" {edge}/>
<g clip-path="url(#csButt)"><rect x="-26" y="-8" width="34" height="16" fill="url(#csGem)"/><rect x="-26" y="-8" width="5.4" height="16" fill="#1b1210"/>
<rect x="-20.6" y="-8" width="4" height="16" fill="url(#mnEdge)"/><rect x="-7" y="-8" width="3.4" height="16" fill="url(#mnEdge)"/>
<path d="M1.5 -7.2 L-1.8 -3.6 L4.6 -0.6 L-0.8 2.6 L2.6 7.2" fill="none" stroke="#fff0c8" stroke-width="2.4"/><rect x="-26" y="-5.6" width="34" height="2.2" fill="#fff" opacity="0.45"/></g>
<g clip-path="url(#csTip)"><rect x="4" y="-8" width="22" height="16" fill="url(#csWood)"/><rect x="18" y="-8" width="4" height="16" fill="url(#mnEdge)"/>
<path d="M8 -6.4 L4.6 -3.4 L10.4 -0.2 L5.4 3 L8.8 6.4" fill="none" stroke="#fffbe8" stroke-width="2.4"/><rect x="4" y="-5" width="22" height="1.8" fill="#fff" opacity="0.5"/></g>
<path d="{chips}" fill="#ffe3a3"/></g>'''
    add("Icons/T_UI_Icon_CueShard.png", 51.2, 51.2, body, "8 8 48 48")


cue_shard()

# ---------- Nút Vòng quay ở Menu (task 63): các lớp chồng lên nhau, cùng tâm, để đĩa và đèn tự chạy ----------
def prize_wheel(n=8, bulbs=16):
    def at(r, deg):
        return f"{f(50 + r * math.sin(math.radians(deg)))} {f(50 - r * math.cos(math.radians(deg)))}"

    def bulb(deg, body):
        x, y = at(39.9, deg).split()
        return "".join(f'<circle cx="{x}" cy="{y}" {c}/>' for c in body)

    step = 360 / n
    disc = '''<defs>
<radialGradient id="pwRed" gradientUnits="userSpaceOnUse" cx="50" cy="50" r="36"><stop offset="0" stop-color="#7d1220"/><stop offset="0.65" stop-color="#c0202e"/><stop offset="1" stop-color="#8e1522"/></radialGradient>
<radialGradient id="pwGold" gradientUnits="userSpaceOnUse" cx="50" cy="50" r="36"><stop offset="0" stop-color="#d9861a"/><stop offset="0.65" stop-color="#ffcf4d"/><stop offset="1" stop-color="#e29a24"/></radialGradient></defs>'''
    for i in range(n):
        disc += (f'<path d="M50 50L{at(36, (i - 0.5) * step)}A36 36 0 0 1 {at(36, (i + 0.5) * step)}Z" '
                 f'fill="url(#{"pwGold" if i % 2 else "pwRed"})" stroke="#4a0c14" stroke-width="0.8"/>')
    ring = lambda r, r2: f"M{f(50 - r)} 50a{r} {r} 0 1 0 {f(2 * r)} 0a{r} {r} 0 1 0-{f(2 * r)} 0M{f(50 - r2)} 50a{r2} {r2} 0 1 0 {f(2 * r2)} 0a{r2} {r2} 0 1 0-{f(2 * r2)} 0"
    frame = "".join(f'<path d="{ring(r, r2)}" fill="{c}" fill-rule="evenodd"/>' for r, r2, c in
                    [(46, 44.5, "#2a070c"), (45, 42.5, "url(#mnEdge)"), (43, 36, "#6e1522"), (36.8, 35, "url(#mnEdge)")])
    frame += "".join(bulb(i * 360 / bulbs, ['r="2.4" fill="#3a0a10"', 'r="1.9" fill="#d39a52"']) for i in range(bulbs))
    # Nửa số bóng đang sáng; code xoay lớp này từng nấc một bóng cho đèn chạy quanh viền.
    lit = '<defs><radialGradient id="pwBulb"><stop offset="0" stop-color="#fff3c4"/><stop offset="0.35" stop-color="#ffc861" stop-opacity="0.75"/><stop offset="1" stop-color="#ff9a2e" stop-opacity="0"/></radialGradient></defs>'
    lit += "".join(bulb(i * 360 / bulbs, ['r="6" fill="url(#pwBulb)"', 'r="2.2" fill="#fffbe8"']) for i in range(0, bulbs, 2))
    # Núm vàng phay tròn: SVG không có conic-gradient nên nhờ CSS.
    top = '''<circle cx="50" cy="50" r="15" fill="#1c0a10"/><circle cx="50" cy="50" r="12.4" fill="url(#mnEdge)"/>
<foreignObject x="38.8" y="38.8" width="22.4" height="22.4"><div xmlns="http://www.w3.org/1999/xhtml" style="width:22.4px;height:22.4px;border-radius:50%;background:conic-gradient(from -35deg,#ffe9a6,#e0ac45 35deg,#b67c22 90deg,#e0ac45 145deg,#ffe9a6 180deg,#e0ac45 215deg,#a8701c 270deg,#e0ac45 325deg,#ffe9a6)"></div></foreignObject>
<circle cx="50" cy="50" r="11.2" fill="none" stroke="#7a4f14" stroke-opacity="0.55" stroke-width="0.4"/>
<path d="M41.5 3.5h17L50 23z" fill="url(#mnEdge)" stroke="#2a070c" stroke-width="2" stroke-linejoin="round"/>'''
    rays = '''<defs><radialGradient id="pwHalo"><stop offset="0.55" stop-color="#ffc45a" stop-opacity="0.7"/><stop offset="0.7" stop-color="#ffa03a" stop-opacity="0.25"/><stop offset="0.82" stop-color="#ff8a2a" stop-opacity="0.07"/><stop offset="0.95" stop-color="#ff7a2a" stop-opacity="0"/></radialGradient>
<radialGradient id="pwRay" gradientUnits="userSpaceOnUse" cx="50" cy="50" r="50"><stop offset="0.55" stop-color="#ffe3a0" stop-opacity="0.8"/><stop offset="0.75" stop-color="#ffc56a" stop-opacity="0.32"/><stop offset="0.88" stop-color="#ffb04a" stop-opacity="0.08"/><stop offset="0.97" stop-color="#ff9a3a" stop-opacity="0"/></radialGradient></defs><circle cx="50" cy="50" r="50" fill="url(#pwHalo)"/>'''
    for i in range(12):
        w = 6 if i % 2 else 3.5
        rays += f'<path d="M50 50L{at(50, i * 30 - w)}L{at(50, i * 30 + w)}Z" fill="url(#pwRay)"/>'
    for name, size, body in [("Rays", 153.6, rays), ("Disc", 128, disc), ("Frame", 128, frame), ("Bulbs", 128, lit), ("Top", 128, top)]:
        add(f"PrizeWheel/T_UI_PrizeWheel_{name}.png", size, size, body, "0 0 100 100")


prize_wheel()

# ---------- Huy hiệu rank: lấy SVG đã xuất, 248 x 304 px ----------
# Lá cờ và cây cơ treo (_Banner, _Rod) xuất gấp đôi, vì màn thăng hạng vẽ cao tới 454 đơn vị.
for p in sorted(glob.glob(os.path.join(RANK_SVG, "*.svg"))):
    b = os.path.basename(p)[:-4]
    s = open(p, encoding="utf-8").read()
    s = s[s.index("<svg"):]
    s = re.sub(r'(<svg[^>]*?) width="[^"]*"', r"\1", s, count=1)
    s = re.sub(r'(<svg[^>]*?) height="[^"]*"', r"\1", s, count=1)
    # Nhiều SVG chung một trang: thêm tiền tố để id gradient không đè nhau.
    s = re.sub(r'\bid="', f'id="{b}-', s)
    s = re.sub(r"url\(#", f"url(#{b}-", s)
    s = re.sub(r'href="#', f'href="#{b}-', s)
    k = 2 if b.endswith(("_Banner", "_Rod")) else 1
    ITEMS.append((f"Ranks/{b}.png", 99.2 * k, 121.6 * k, s.replace("<svg", f'<svg width="{f(99.2 * k)}" height="{f(121.6 * k)}"', 1)))


def browser():
    for c in (os.environ.get("BROWSER"), shutil.which("msedge"), shutil.which("google-chrome"), shutil.which("chrome"),
              r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
              r"C:\Program Files\Google\Chrome\Application\chrome.exe"):
        if c and os.path.exists(c):
            return c
    sys.exit("Không thấy Edge hay Chrome, đặt biến BROWSER.")


def plate_glow():
    """Quầng sáng quanh tấm gỗ của người đang đánh (Ranked), theo đúng hình tấm gỗ và rộng hơn 40 px mỗi bên. Trắng, tô màu trong game."""
    wood = Image.open(os.path.join(OUT, "Plates/T_UI_Plate_Wood.png")).getchannel("A").point(lambda a: 255 if a > 200 else 0)
    solid = Image.new("L", (wood.width + 80, wood.height + 80))
    solid.paste(wood, (40, 40))
    edge = solid.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(0.8))
    halo = solid.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(12)).point(lambda a: a * 0.75)
    im = Image.new("RGBA", solid.size, (255, 255, 255, 0))
    im.putalpha(ImageChops.lighter(edge, halo))
    im.save(os.path.join(OUT, "Ranked/T_UI_PlateGlow.png"), optimize=True)


def main():
    W, x, y, row = 1400, 4, 4, 0
    html, pos = [], []
    for path, w, h, svg in [i for i in ITEMS if len(sys.argv) < 2 or any(a in i[0] for a in sys.argv[1:])]:
        if x + w + 4 > W:
            x, y, row = 4, y + row + 4, 0
        html.append(f'<div style="position:absolute;left:{x}px;top:{y}px;line-height:0">{svg}</div>')
        pos.append((path, x, y, w, h))
        x += (int(w) // 2 + 3) * 2          # toạ độ chẵn để nhân 2,5 ra số nguyên
        row = max(row, (int(h) // 2 + 3) * 2)
    H = y + row + 4
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        page, shot = os.path.join(tmp, "s.html"), os.path.join(tmp, "s.png")
        open(page, "w", encoding="utf-8").write(f'<!doctype html><meta charset="utf-8"><body style="margin:0">{DEFS}{"".join(html)}')
        subprocess.run([browser(), "--headless", "--disable-gpu", "--hide-scrollbars", f"--force-device-scale-factor={K}",
                        "--default-background-color=00000000", f"--user-data-dir={os.path.join(tmp, 'p')}",
                        f"--window-size={W},{H}", f"--screenshot={shot}", "file:///" + page.replace("\\", "/")],
                       check=True, stderr=subprocess.DEVNULL, stdout=subprocess.DEVNULL)
        sheet = Image.open(shot).convert("RGBA")
        assert sheet.size == (int(W * K), int(H * K)), sheet.size
    for path, x, y, w, h in pos:
        im = sheet.crop((int(x * K), int(y * K), int(x * K) + round(w * K), int(y * K) + round(h * K)))
        assert im.getbbox(), path
        dst = os.path.join(OUT, path)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        im.save(dst, optimize=True)
    if any(p[0] == "Plates/T_UI_Plate_Wood.png" for p in pos):
        plate_glow()
    print(len(pos), "sprite ->", os.path.relpath(OUT, ROOT))


main()
