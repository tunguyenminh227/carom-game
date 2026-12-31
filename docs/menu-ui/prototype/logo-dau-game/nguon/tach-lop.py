"""Tách logo SVG thành từng lớp PNG trong suốt (cùng khổ), để logo ghép lại có chuyển động.
Cần Chrome, Pillow và mạng (font Playfair Display, Montserrat).
Chạy: python tach-lop.py <chrome.exe> <thư mục ra> [thư mục sprite Unity]
Có tham số thứ ba thì cắt sát mép bản V1 thành sprite cho Unity và in vị trí từng lớp (tâm so với tâm
logo, y lên trên) để chép vào LogoIntroBuilder.cs."""
import pathlib, subprocess, sys, tempfile
HERE = pathlib.Path(__file__).resolve().parent
SRC = HERE.parent.parent / "logo"
# (dòng đầu, dòng cuối) trong file SVG, đếm từ 1.
LAYERS = {
    1: dict(size=(1240, 696), defs=37, co_trai=(38, 52), co_phai=(53, 67), bang=(68, 82), bi_trang=(83, 92),
            bi_do=(93, 102), bi_vang=(103, 112), chu=(113, 125), ruy_bang=(126, 137)),
    2: dict(size=(1344, 696), defs=38, co_trai=(39, 53), co_phai=(54, 68), bang=(69, 83), bi_trang=(84, 93),
            bi_do=(94, 103), bi_vang=(104, 113), chu=(114, 129), ruy_bang=(130, 141)),
}
chrome, out = sys.argv[1], pathlib.Path(sys.argv[2]).resolve()
out.mkdir(parents=True, exist_ok=True)
for v, d in LAYERS.items():
    lines = (SRC / f"Carom_Logo_V{v}.svg").read_text(encoding="utf-8").splitlines()
    w, h = d["size"]
    for name, rng in d.items():
        if name in ("size", "defs"):
            continue
        svg = "\n".join(lines[:d["defs"]] + lines[rng[0] - 1:rng[1]] + ["</svg>"])
        html = ("<!DOCTYPE html><meta charset=utf-8><link rel=stylesheet href='https://fonts.googleapis.com/css2?"
                "family=Montserrat:wght@800&family=Playfair+Display:wght@900'>"
                f"<style>body{{margin:0}}svg{{display:block;width:{w}px;height:{h}px}}</style>" + svg)
        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as t:
            f = pathlib.Path(t) / "a.html"
            f.write_text(html, encoding="utf-8")
            subprocess.run([chrome, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={t}/p",
                            f"--window-size={w},{h}", "--default-background-color=00000000", "--virtual-time-budget=8000",
                            f"--screenshot={out / f'v{v}-{name}.png'}", f.as_uri()], check=True, capture_output=True)
        print(v, name)

UNITY = dict(co_trai="CueLeft", co_phai="CueRight", bang="Plate", bi_trang="BallWhite", bi_do="BallRed",
             bi_vang="BallYellow", chu="Letters", ruy_bang="Ribbon")
if len(sys.argv) > 3:
    from PIL import Image
    dst = pathlib.Path(sys.argv[3])
    w, h = LAYERS[1]["size"]
    for name, en in UNITY.items():
        im = Image.open(out / f"v1-{name}.png").convert("RGBA")
        x0, y0, x1, y1 = im.getbbox()
        x0, y0, x1, y1 = max(0, x0 - 2), max(0, y0 - 2), min(w, x1 + 2), min(h, y1 + 2)
        im.crop((x0, y0, x1, y1)).save(dst / f"T_UI_LogoIntro_{en}.png", optimize=True)
        print(f'{en}: {(x0 + x1) / 2 - w / 2}, {h / 2 - (y0 + y1) / 2}, {x1 - x0} x {y1 - y0}')
