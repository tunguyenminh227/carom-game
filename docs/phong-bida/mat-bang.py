# Mặt bằng phòng bida (task 34). Toạ độ Unity: X dọc bàn, Z ngang bàn, mét.
# Bàn chính tâm (0, 0). Camera mặc định ở (0, 2.932, -2.226), nên +Z là phía sau bàn.
import sys, os

OUT = sys.argv[1]

TABLE = (3.08, 1.66)          # mặt ngoài bàn, đo từ model
CLEAR = 1.5                   # khoảng trống quanh bàn chính
ROOM = (-5.0, 5.0, -3.3, 9.2) # xmin, xmax, zmin, zmax
CEIL = 3.4

def rect(cx, cz, w, d): return (cx - w/2, cx + w/2, cz - d/2, cz + d/2)

items = [  # tên, (xmin,xmax,zmin,zmax), loại
    ("Bàn chính", rect(0, 0, *TABLE), "table"),
    ("Bàn phụ 1", rect(-2.29, 4.66, *TABLE), "table2"),
    ("Bàn phụ 2", rect(2.29, 4.66, *TABLE), "table2"),
    ("Ghế cao", (-3.6, 3.6, 6.69, 7.14), "stool"),
    ("Quầy bar", (-3.8, 3.8, 7.14, 7.74), "bar"),
    ("Lối pha chế", (-3.8, 3.8, 7.74, 8.69), "aisle"),
    ("Kệ chai", (-3.8, 3.8, 8.69, 9.2), "shelf"),
    ("Sofa", (-3.5, 3.5, -3.3, -2.5), "sofa"),
    ("Giá cơ", (-5.0, -4.92, -0.65, 0.25), "wall"),
    ("Bảng điểm", (-5.0, -4.9, 1.5, 2.7), "wall"),
    ("Phi tiêu", (4.4, 5.0, -2.43, -0.57), "wall"),
    ("Cửa", (4.9, 5.0, 6.0, 7.2), "door"),
]

# Kiểm tra bằng số
tbl = items[0][1]
clear = (tbl[0]-CLEAR, tbl[1]+CLEAR, tbl[2]-CLEAR, tbl[3]+CLEAR)
def overlap(a, b): return a[0] < b[1] and b[0] < a[1] and a[2] < b[3] and b[2] < a[3]
bad = [n for n, r, k in items[1:] if overlap(r, clear) and k != "door"]
assert not bad, bad
assert clear[0] >= ROOM[0] and clear[1] <= ROOM[1] and clear[2] >= ROOM[2] and clear[3] <= ROOM[3]
gaps = {n: min(abs(r[0]-tbl[1]), abs(tbl[0]-r[1]), abs(r[2]-tbl[3]), abs(tbl[2]-r[3]))
        for n, r, k in items[1:]}
print("vùng trống bàn chính", [round(v, 3) for v in clear])
print("phòng", ROOM[1]-ROOM[0], "x", round(ROOM[3]-ROOM[2], 2), "trần", CEIL)
t1, t2 = items[1][1], items[2][1]
print("khe giữa 2 bàn phụ", round(t2[0]-t1[1], 3), "| bàn phụ tới ghế cao", round(6.69-t1[3], 3),
      "| bàn phụ tới tường X", round(t1[0]-ROOM[0], 3), "| bàn chính tới bàn phụ", round(t1[2]-tbl[3], 3))

# Đèn bàn chính: 3 chụp tại X = -1, 0, 1, đáy chụp cao 1.76 (1.0 m trên mặt vải), bán kính 0.25
cam = (2.932, -2.226)  # (y, z)
for zs in (-0.25, 0.25):
    y0, z0 = 1.76, zs
    zhit = cam[1] + (z0-cam[1]) * (cam[0]-0.79) / (cam[0]-y0)
    print(f"tia camera qua mép chụp z={zs}: chạm mặt bi ở z={zhit:.2f} (mép băng xa 0.71)")
    assert zhit > 0.71

# SVG
S = 60; PAD = 70
W = (ROOM[1]-ROOM[0])*S + 2*PAD; H = (ROOM[3]-ROOM[2])*S + 2*PAD + 40
def X(x): return PAD + (x-ROOM[0])*S
def Z(z): return PAD + (ROOM[3]-z)*S   # +Z lên trên hình
fill = {"table": "#2f6e3a", "table2": "#4f7a58", "stool": "#6b5a4e", "bar": "#3a2a20",
        "aisle": "#4b4c50", "shelf": "#7a5a3a", "sofa": "#221e1c", "wall": "#888",
        "door": "#c9a227"}
o = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W:.0f}" height="{H:.0f}" font-family="Segoe UI,Arial" font-size="13">',
     f'<rect width="100%" height="100%" fill="#fff"/>',
     f'<rect x="{X(ROOM[0])}" y="{Z(ROOM[3])}" width="{(ROOM[1]-ROOM[0])*S}" height="{(ROOM[3]-ROOM[2])*S}" fill="#5c1e28" fill-opacity="0.18" stroke="#222" stroke-width="6"/>',
     f'<rect x="{X(-3.8)}" y="{Z(9.2)}" width="{7.6*S}" height="{(9.2-6.4)*S}" fill="#46474a" fill-opacity="0.25"/>',
     f'<rect x="{X(clear[0])}" y="{Z(clear[3])}" width="{(clear[1]-clear[0])*S}" height="{(clear[3]-clear[2])*S}" fill="none" stroke="#d33" stroke-dasharray="8 5" stroke-width="2"/>',
     f'<text x="{X(clear[0])+4}" y="{Z(clear[3])+16}" fill="#d33">vùng trống 1,5 m quanh bàn chính</text>']
for n, r, k in items:
    o.append(f'<rect x="{X(r[0])}" y="{Z(r[3])}" width="{(r[1]-r[0])*S}" height="{(r[3]-r[2])*S}" fill="{fill[k]}" stroke="#111"/>')
    cx, cz = (r[0]+r[1])/2, (r[2]+r[3])/2
    big = (r[1]-r[0]) > 1.2 and (r[3]-r[2]) > 0.35
    col = "#fff" if k in ("table", "table2", "bar", "sofa", "aisle", "shelf", "stool") else "#111"
    if big:
        o.append(f'<text x="{X(cx)}" y="{Z(cz)+5}" text-anchor="middle" fill="{col}">{n}</text>')
    else:
        tx = X(r[0]) - 6 if r[0] > 0 else X(r[1]) + 6
        anc = "end" if r[0] > 0 else "start"
        o.append(f'<text x="{tx}" y="{Z(cz)+5}" text-anchor="{anc}">{n}</text>')
for lx in (-1, 0, 1):  # chụp đèn bàn chính
    o.append(f'<circle cx="{X(lx)}" cy="{Z(0)}" r="{0.25*S}" fill="none" stroke="#f2c14e" stroke-width="3"/>')
for t in (items[1][1], items[2][1]):
    for lx in (-0.9, 0, 0.9):
        cx = (t[0]+t[1])/2 + lx
        o.append(f'<circle cx="{X(cx)}" cy="{Z(4.66)}" r="{0.25*S}" fill="none" stroke="#f2c14e" stroke-width="2" stroke-opacity="0.7"/>')
for bx in (-3.0, -1.5, 0, 1.5, 3.0):  # đèn chùm quầy bar
    o.append(f'<circle cx="{X(bx)}" cy="{Z(7.44)}" r="{0.22*S}" fill="#f2c14e" fill-opacity="0.35" stroke="#b08d57"/>')
# camera
o.append(f'<polygon points="{X(0)},{Z(-2.226)-10} {X(0)-9},{Z(-2.226)+8} {X(0)+9},{Z(-2.226)+8}" fill="#1565c0"/>')
o.append(f'<text x="{X(0)+14}" y="{Z(-2.226)+5}" fill="#1565c0">Camera (0; 2,93; −2,23)</text>')
# kích thước
def dim_h(x0, x1, z, label, off):
    y = Z(z) + off
    o.append(f'<line x1="{X(x0)}" y1="{y}" x2="{X(x1)}" y2="{y}" stroke="#000" marker-start="url(#a)" marker-end="url(#a)"/>')
    o.append(f'<text x="{(X(x0)+X(x1))/2}" y="{y-5}" text-anchor="middle">{label}</text>')
def dim_v(z0, z1, x, label, off):
    xx = X(x) + off
    o.append(f'<line x1="{xx}" y1="{Z(z0)}" x2="{xx}" y2="{Z(z1)}" stroke="#000" marker-start="url(#a)" marker-end="url(#a)"/>')
    o.append(f'<text x="{xx-6}" y="{(Z(z0)+Z(z1))/2}" text-anchor="middle" transform="rotate(-90 {xx-6} {(Z(z0)+Z(z1))/2})">{label}</text>')
o.insert(1, '<defs><marker id="a" viewBox="0 0 10 10" refX="5" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse"><path d="M0,2 L10,5 L0,8 z"/></marker></defs>')
dim_h(ROOM[0], ROOM[1], ROOM[3], "10,00 m", -30)
dim_v(ROOM[2], ROOM[3], ROOM[0], "12,50 m", -30)
dim_h(-1.54, 1.54, 0, "3,08", 70)
dim_h(1.54, 3.04, 0, "1,50", 0)
dim_v(0.83, 2.33, -0.3, "1,50", 0)
dim_v(-2.33, -0.83, -0.3, "1,50", 0)
dim_v(3.83, 2.33, 0, "1,50", 0)
dim_h(-0.75, 0.75, 4.66, "1,50", 0)
dim_v(5.49, 6.69, -2.29, "1,20", 0)
# trục
ax, az = X(-4.6), Z(-2.9)
o += [f'<line x1="{ax}" y1="{az}" x2="{ax+50}" y2="{az}" stroke="#c62828" stroke-width="2" marker-end="url(#a)"/>',
      f'<text x="{ax+54}" y="{az+5}" fill="#c62828">X</text>',
      f'<line x1="{ax}" y1="{az}" x2="{ax}" y2="{az-50}" stroke="#2e7d32" stroke-width="2" marker-end="url(#a)"/>',
      f'<text x="{ax-4}" y="{az-56}" fill="#2e7d32">Z</text>',
      f'<text x="{PAD}" y="{H-18}">Nhìn từ trên xuống, toạ độ Unity, mét. Gốc (0,0) ở tâm bàn chính. Trần cao {CEIL:.1f} m. Vòng vàng: chụp đèn.</text>',
      '</svg>']
open(os.path.join(OUT, "mat-bang.svg"), "w", encoding="utf-8").write("\n".join(o))

# Bảng màu
pal = [("Gạch tường nhấn", "#9A4A2C", "Tường sau quầy bar và tường X"),
       ("Xám than", "#2E2F33", "Tường còn lại, cột, chân tường"),
       ("Trần", "#1C1B20", "Trần, ống, dầm"),
       ("Thảm đỏ đô", "#5C1E28", "Sàn khu bàn"),
       ("Sàn gạch xám", "#46474A", "Sàn khu bar"),
       ("Gỗ tối", "#3A2A20", "Mặt quầy, bàn nhỏ, khung bảng điểm"),
       ("Da đen", "#221E1C", "Sofa, ghế cao"),
       ("Đồng thau", "#B08D57", "Tay vịn quầy, khung đèn chùm"),
       ("Gối đỏ", "#A3242B", "Điểm nhấn"),
       ("Gối vàng", "#D9A62E", "Điểm nhấn"),
       ("Gối navy", "#1F2A4A", "Điểm nhấn")]
lights = [("Đèn bàn", "4500 K", "#FFDDB8"), ("Đèn quầy", "2700 K", "#FFB46B"), ("Đèn hắt gạch", "2400 K", "#FFA154")]
rows = len(pal) + len(lights) + 2
p = [f'<svg xmlns="http://www.w3.org/2000/svg" width="620" height="{rows*44+20}" font-family="Segoe UI,Arial" font-size="14"><rect width="100%" height="100%" fill="#fff"/>',
     '<text x="20" y="30" font-weight="bold">Màu vật liệu (BaseColor, sRGB)</text>']
y = 44
for n, h, u in pal:
    p += [f'<rect x="20" y="{y}" width="60" height="34" fill="{h}" stroke="#999"/>',
          f'<text x="95" y="{y+22}">{n}</text><text x="250" y="{y+22}" font-family="Consolas,monospace">{h}</text><text x="340" y="{y+22}" fill="#555">{u}</text>']
    y += 44
p.append(f'<text x="20" y="{y+20}" font-weight="bold">Màu đèn</text>'); y += 34
for n, k, h in lights:
    p += [f'<rect x="20" y="{y}" width="60" height="34" fill="{h}" stroke="#999"/>',
          f'<text x="95" y="{y+22}">{n}</text><text x="250" y="{y+22}" font-family="Consolas,monospace">{k}</text>']
    y += 44
p.append('</svg>')
open(os.path.join(OUT, "bang-mau.svg"), "w", encoding="utf-8").write("\n".join(p))
print("ok")
