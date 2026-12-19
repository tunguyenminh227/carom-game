"""Tổng hợp nhạc nền quán bida (task 44): jazz cổ, không dùng mẫu thu âm nào.

Chạy:  python -I tools/sfx/ambience.py [thư_mục_ra]
Ra:    hall_ambience_01.wav (Menu, 22 050 Hz) và hall_jazz_table_01.wav (bàn chơi, 16 000 Hz),
       mono 16 bit, mặc định ghi đè vào Assets/App/Resources/Audio/.

Mọi thứ đặt trên một vòng tròn dài LENGTH giây: tiếng vang tính bằng tích chập vòng (FFT), nốt
nào tràn quá cuối thì cộng vòng về đầu. Nhờ vậy file lặp liền, không có chỗ nối.
Hạt giống cố định nên chạy lại ra đúng file cũ (cùng phiên bản numpy).

Vòng 16 ô nhịp ii-V cung Si giáng, hai bản (xem VARIANTS). Làm cũ: dải tần hẹp như loa/đĩa than, méo nhẹ, tiếng rè lách
tách, cao độ chao nhẹ (wow). Tiếng vang như phát từ loa trong quán.

(Bản đầu có thêm rì rầm, tiếng bi bàn khác, ly chén; người dùng chọn chỉ giữ nhạc.)
"""

import sys
import wave
from pathlib import Path

import numpy as np

# Hai bản, cùng vòng hợp âm, mỗi bản đúng 2 lượt 16 ô nhịp để nhạc lặp tròn:
# - menu: swing 120 bpm, bass đi bộ, piano đệm, ride + chổi, lượt 2 có vibraphone (64 s).
# - table (bàn chơi, cần tập trung): 85 bpm, bass 2 nốt mỗi ô, piano thưa và dài, chỉ chổi gõ
#   nhẹ (không quét), không vibraphone, không ride (~90 s). Dải nhạc chỉ tới 4,2 kHz nên lấy mẫu 16 kHz cho nhẹ.
VARIANTS = {
    "menu": dict(file="hall_ambience_01.wav", tempo=120, sr=22050, seed=44),
    "table": dict(file="hall_jazz_table_01.wav", tempo=85, sr=16000, seed=85),
}
BARS = 32
VARIANT = SR = TEMPO = BEAT = LENGTH = N = rng = t_axis = None


def setup(name):
    global VARIANT, SR, TEMPO, BEAT, LENGTH, N, rng, t_axis
    v = VARIANTS[name]
    VARIANT, SR, TEMPO = name, v["sr"], v["tempo"]
    BEAT = 60 / TEMPO
    LENGTH = BARS * 4 * BEAT
    N = int(round(SR * LENGTH))
    rng = np.random.default_rng(v["seed"])
    t_axis = np.arange(N) / SR


def add_wrapped(buf, start, sig):
    """Cộng sig vào buf từ mẫu start, phần tràn cuối vòng về đầu."""
    idx = (start + np.arange(len(sig))) % N
    np.add.at(buf, idx, sig)


def spectrum_filter(sig, gain_fn):
    """Lọc tuyến tính pha 0 trên toàn vòng (giữ tính lặp)."""
    spec = np.fft.rfft(sig)
    f = np.fft.rfftfreq(len(sig), 1 / SR)
    return np.fft.irfft(spec * gain_fn(f), len(sig))


def lowpass(f, fc, order=2):
    return 1 / np.sqrt(1 + (f / fc) ** (2 * order))


def highpass(f, fc, order=1):
    fs = np.maximum(f, 1e-6)
    return 1 / np.sqrt(1 + (fc / fs) ** (2 * order))


def rms(x):
    return float(np.sqrt(np.mean(x ** 2)))


# ---------- nhạc jazz cổ ----------
QUAL = {"maj7": (0, 4, 7, 11), "m7": (0, 3, 7, 10), "7": (0, 4, 7, 10), "dim7": (0, 3, 6, 9)}
# Voicing không gốc kiểu piano jazz (nốt so với gốc).
VOICING = {"maj7": (4, 7, 11, 14), "m7": (3, 7, 10, 14), "7": (4, 9, 10, 14), "dim7": (3, 6, 9, 12)}
# 16 ô nhịp, mỗi ô 1 hoặc 2 hợp âm. Vòng ii-V thông dụng, không chép bài nào.
BB, C, D, EB, E, F, G, AB = 10, 0, 2, 3, 4, 5, 7, 8
FORM = [
    [(BB, "maj7"), (G, "7")], [(C, "m7"), (F, "7")], [(D, "m7"), (G, "7")], [(C, "m7"), (F, "7")],
    [(F, "m7"), (BB, "7")], [(EB, "maj7")], [(E, "dim7")], [(D, "m7"), (G, "7")],
    [(C, "m7")], [(F, "7")], [(D, "m7"), (G, "7")], [(C, "m7"), (F, "7")],
    [(BB, "maj7"), (BB, "7")], [(EB, "maj7"), (AB, "7")], [(D, "m7"), (G, "7")], [(C, "m7"), (F, "7")],
]


def chord_spans():
    """[(beat bắt đầu, số beat, gốc, loại)] cho cả BARS ô nhịp."""
    spans = []
    for bar in range(BARS):
        chords = FORM[bar % len(FORM)]
        per = 4 // len(chords)
        for k, (root, q) in enumerate(chords):
            spans.append((bar * 4 + k * per, per, root, q))
    return spans


def mfreq(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def swing_jitter():
    return rng.normal(0, 0.006)


def place(buf, beat, sig):
    add_wrapped(buf, int(round((beat * BEAT + swing_jitter()) * SR)) % N, sig)


def env_note(n, attack, dur, release):
    e = np.ones(n)
    a = max(1, int(attack * SR))
    e[:a] = np.linspace(0, 1, a)
    off = int(dur * SR)
    r = max(1, int(release * SR))
    if off < n:
        e[off:off + r] *= np.linspace(1, 0, min(r, n - off))
        e[off + r:] = 0
    return e


def bass_note(m, dur, vel):
    f0 = mfreq(m)
    n = int(SR * (dur + 0.1))
    tt = np.arange(n) / SR
    sig = np.zeros(n)
    for k, amp in enumerate((1, 0.7, 0.45, 0.28, 0.16, 0.09, 0.05), start=1):
        sig += amp * np.sin(2 * np.pi * f0 * k * tt) * np.exp(-tt * (1.2 + 1.8 * k))
    pluck = spectrum_filter(np.pad(rng.standard_normal(n), (0, 0)), lambda f: lowpass(f, 900, 2))
    sig += 0.25 * pluck * np.exp(-tt / 0.012)
    return vel * sig * env_note(n, 0.004, dur, 0.04)


def piano_note(m, dur, vel):
    f0 = mfreq(m)
    n = int(SR * (dur + 0.15))
    tt = np.arange(n) / SR
    sig = np.zeros(n)
    for k in range(1, 11):
        fk = k * f0 * np.sqrt(1 + 3e-4 * k * k)
        if fk > SR / 2 - 300:
            break
        sig += (1 / k ** 1.3) * np.sin(2 * np.pi * fk * tt + rng.uniform(0, 6.28)) * np.exp(-tt * (0.8 + 0.7 * k))
    sig += 0.04 * rng.standard_normal(n) * np.exp(-tt / 0.004)  # tiếng búa
    return vel * sig * env_note(n, 0.003, dur, 0.09)


def vibes_note(m, vel):
    f0 = mfreq(m)
    n = int(SR * 1.6)
    tt = np.arange(n) / SR
    sig = np.sin(2 * np.pi * f0 * tt) * np.exp(-tt / 0.9)
    sig += 0.22 * np.sin(2 * np.pi * f0 * 3.98 * tt) * np.exp(-tt / 0.25)
    if f0 * 9.2 < SR / 2 - 300:
        sig += 0.06 * np.sin(2 * np.pi * f0 * 9.2 * tt) * np.exp(-tt / 0.08)
    sig *= 1 + 0.3 * np.sin(2 * np.pi * 5.2 * tt)  # tremolo của vibraphone
    sig += 0.05 * rng.standard_normal(n) * np.exp(-tt / 0.003)
    return vel * sig * env_note(n, 0.002, 1.5, 0.1)


def nearest(m_target, pc, lo, hi):
    cands = [m for m in range(lo, hi + 1) if m % 12 == pc]
    return min(cands, key=lambda m: abs(m - m_target))


def walking_bass(spans):
    buf = np.zeros(N)
    prev = 34
    for i, (b0, nb, root, q) in enumerate(spans):
        nxt_root = spans[(i + 1) % len(spans)][2]
        r = nearest(prev, root, 28, 45)
        nxt = nearest(r, nxt_root, 28, 45)
        tones = [r + iv for iv in QUAL[q]]
        if VARIANT == "table":
            # Nhịp 2: gốc ở phách 1, nốt 5 hoặc nốt dẫn ở phách 3, ngân dài.
            line = [r, rng.choice([tones[2], nxt + rng.choice([-1, 1])])] if nb == 4 else [r]
            for k, m in enumerate(line):
                place(buf, b0 + 2 * k, bass_note(int(m), BEAT * 1.85, 1.0 if k == 0 else 0.85))
            prev = int(line[-1])
            continue
        if nb == 4:
            line = [r, rng.choice(tones[1:3]), rng.choice([tones[2], tones[1] + 12 if tones[1] + 12 <= 48 else tones[2]]),
                    nxt + rng.choice([-1, 1])]
        else:
            line = [r, nxt + rng.choice([-1, 1])]
        for k, m in enumerate(line):
            accent = 1.0 if k == 0 else rng.uniform(0.8, 0.95)
            place(buf, b0 + k, bass_note(int(m), BEAT * 0.92, accent))
        prev = int(line[-1])
    return buf


COMP_PATTERNS = [  # (beat trong ô, độ dài beat) – nhịp swing: "và" = +2/3
    [(0, 1.4)], [(0, 0.5), (1 + 2 / 3, 1.0)], [(2 / 3, 0.6), (2, 1.2)],
    [(1 + 2 / 3, 0.5), (3 + 2 / 3, 0.3)], [(0, 0.4), (2 + 2 / 3, 0.8)],
]


# Bàn chơi: mỗi hợp âm nhiều nhất một lần bấm, ngân dài, đôi khi bỏ trống.
SPARSE_PATTERNS = [[(0, 3.5)], [(0, 3.5)], [(2 / 3, 3.0)], [(1 + 2 / 3, 2.2)], []]
SPARSE_PATTERNS_2 = [[(0, 1.8)], [(0, 1.8)], [(2 / 3, 1.2)], []]


def piano_comp(spans):
    buf = np.zeros(N)
    sparse = VARIANT == "table"
    for b0, nb, root, q in spans:
        if sparse:
            pats = SPARSE_PATTERNS if nb == 4 else SPARSE_PATTERNS_2
        else:
            pats = COMP_PATTERNS if nb == 4 else [[(0, 0.8)], [(2 / 3, 0.6)], [(0, 0.4), (1 + 2 / 3, 0.3)]]
        for off, length in pats[rng.integers(len(pats))]:
            if off >= nb:
                continue
            base = nearest(52, root, 46, 58)
            notes = [base + iv for iv in VOICING[q]]
            vel = rng.uniform(0.45, 0.65) if sparse else rng.uniform(0.55, 0.85)
            roll = 0.03 if sparse else 0.008  # bàn chơi: rải hợp âm chậm hơn
            for k, m in enumerate(notes):
                place(buf, b0 + off + k * roll, piano_note(m, length * BEAT, vel * (0.8 if k else 1)))
    return buf


def vibes_solo(spans):
    """Lượt 2: vibraphone ứng tác từng câu ngắn theo hợp âm, móc đơn swing."""
    buf = np.zeros(N)
    start_beat = len(FORM) * 4
    end_beat = BARS * 4 - 2
    beat = start_beat + 1.0
    m = 72

    def chord_at(b):
        for b0, nb, root, q in spans:
            if b0 <= b < b0 + nb:
                return root, q
        return spans[-1][2], spans[-1][3]

    while beat < end_beat:
        n_notes = int(rng.integers(5, 12))
        direction = rng.choice([-1, 1])
        for i in range(n_notes):
            if beat >= end_beat:
                break
            root, q = chord_at(beat)
            pcs = {(root + iv) % 12 for iv in QUAL[q]} | ({(root + 2) % 12, (root + 9) % 12} if q != "dim7" else set())
            on_beat = abs(beat - round(beat)) < 1e-6
            if rng.random() < 0.25:
                direction = -direction
            step = direction * (rng.integers(1, 3) if rng.random() < 0.8 else rng.integers(3, 6))
            cand = m + step
            while cand % 12 not in pcs:
                cand += direction
            if cand > 84 or cand < 65:
                direction = -direction
                cand = m - step
                while cand % 12 not in pcs:
                    cand -= direction
            m = int(np.clip(cand, 65, 84))
            vel = rng.uniform(0.55, 0.75) if on_beat else rng.uniform(0.7, 0.9)  # nhấn phách nghịch
            place(buf, beat, vibes_note(m, vel))
            beat += 2 / 3 if on_beat else 1 / 3
        # Kết câu bằng nốt dài rồi nghỉ.
        beat = np.ceil(beat) + rng.integers(1, 4)
    return buf


def ride_hit(vel):
    n = int(SR * 0.9)
    tt = np.arange(n) / SR
    noise = spectrum_filter(rng.standard_normal(n), lambda f: highpass(f, 4000, 2))
    sig = 0.5 * noise * np.exp(-tt / 0.18)
    for fr, a in ((3170, 0.25), (4310, 0.2), (5480, 0.15), (6920, 0.1)):
        sig += a * np.sin(2 * np.pi * fr * tt + rng.uniform(0, 6.28)) * np.exp(-tt / 0.5)
    sig += 0.6 * rng.standard_normal(n) * np.exp(-tt / 0.002)
    return vel * sig


def brush(vel, decay=0.07, lo=900, hi=5000):
    n = int(SR * 0.4)
    tt = np.arange(n) / SR
    noise = spectrum_filter(rng.standard_normal(n), lambda f: highpass(f, lo, 2) * lowpass(f, hi, 2))
    return vel * noise * (1 - np.exp(-tt / 0.006)) * np.exp(-tt / decay)


def kick(vel):
    n = int(SR * 0.25)
    tt = np.arange(n) / SR
    return vel * np.sin(2 * np.pi * (55 + 40 * np.exp(-tt / 0.02)) * tt) * np.exp(-tt / 0.09)


def drums():
    buf = np.zeros(N)
    for bar in range(BARS):
        for beat in range(4):
            b = bar * 4 + beat
            if VARIANT == "table":
                # Chỉ chổi gõ ngắn phách 2 và 4, hi-hat chân rất nhỏ. Không quét vòng: ở tempo
                # chậm tiếng quét nối thành tiếng xè đều (người dùng thấy khó chịu).
                if beat % 2 == 1:
                    place(buf, b, brush(0.35, 0.06, 900, 3500))
                    place(buf, b, 0.25 * brush(0.9, 0.025, 1200, 3500))
                place(buf, b, kick(0.2))
                continue
            place(buf, b, ride_hit(0.55 if beat % 2 == 0 else 0.75))
            if beat % 2 == 1:
                place(buf, b + 2 / 3, ride_hit(0.4))       # "ding, ding-da-ding"
                place(buf, b, 0.5 * brush(0.9, 0.03, 1200, 4000))  # hi-hat chân
                place(buf, b, brush(0.55))                 # chổi trên trống snare
            place(buf, b, kick(0.35))                      # kick nhẹ 4 phách
            place(buf, b, brush(0.25, 0.35, 1500, 6000))   # chổi quét vòng
    return buf


def wow(x, depth_s=0.0012, freq=0.5):
    """Cao độ chao nhẹ như đĩa than. Tần số chia hết độ dài vòng nên vẫn lặp tròn."""
    freq = round(freq * LENGTH) / LENGTH
    pos = np.arange(N) + depth_s * SR * np.sin(2 * np.pi * freq * t_axis)
    i0 = np.floor(pos).astype(int)
    frac = pos - i0
    return x[i0 % N] * (1 - frac) + x[(i0 + 1) % N] * frac


def vinyl_noise():
    buf = np.zeros(N)
    n_clicks = int(LENGTH * 7)
    pos = rng.integers(0, N, n_clicks)
    buf[pos] = rng.standard_normal(n_clicks) * rng.exponential(0.3, n_clicks)
    n_pops = int(LENGTH * 0.4)
    buf[rng.integers(0, N, n_pops)] += rng.choice([-1, 1], n_pops) * rng.uniform(1, 2.5, n_pops)
    crackle = spectrum_filter(buf, lambda f: highpass(f, 1200, 1) * lowpass(f, 6000, 1))
    hiss = spectrum_filter(rng.standard_normal(N), lambda f: highpass(f, 2000, 1) * lowpass(f, 7000, 1))
    return crackle / max(np.abs(crackle).max(), 1e-9) + 0.04 * hiss / rms(hiss)


def jazz():
    spans = chord_spans()
    if VARIANT == "table":
        music = 1.0 * walking_bass(spans) + 0.6 * piano_comp(spans) + 0.22 * drums()
    else:
        music = (1.0 * walking_bass(spans) + 0.55 * piano_comp(spans)
                 + 0.6 * vibes_solo(spans) + 0.18 * drums())
    music /= rms(music)
    music = wow(music)
    music = np.tanh(1.2 * music / 3) * 3  # méo nhẹ kiểu ống điện tử
    music = spectrum_filter(music, lambda f: highpass(f, 110, 2) * lowpass(f, 4200, 3))  # dải đĩa cũ
    music /= rms(music)
    music += 0.06 * vinyl_noise()
    return music


# ---------- vang phòng ----------
def reverb(x, rt60=0.9, wet=0.35):
    ir_len = int(SR * rt60 * 1.2)
    tt = np.arange(ir_len) / SR
    ir = rng.standard_normal(ir_len) * np.exp(-6.9 * tt / rt60)
    ir = spectrum_filter(np.pad(ir, (0, N - ir_len)), lambda f: lowpass(f, 3000, 1))
    ir /= np.sqrt(np.sum(ir ** 2))
    wet_sig = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(ir), N)  # tích chập vòng
    return (1 - wet) * x + wet * wet_sig


def render(name, out_dir):
    setup(name)
    mix = reverb(jazz(), 0.9, 0.3)  # như phát từ loa trong quán
    mix -= mix.mean()

    # Mức cố định khoảng -24 dBFS RMS: âm lượng thật chỉnh ở HallAmbience và thanh Cài đặt.
    mix *= 10 ** (-24 / 20) / rms(mix)
    peak = np.abs(mix).max()
    if peak > 0.89:
        mix *= 0.89 / peak
    pcm = np.round(mix * 32767).astype("<i2")

    path = out_dir / VARIANTS[name]["file"]
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print(f"{path}  {LENGTH:.1f}s  rms {20 * np.log10(rms(mix)):.1f} dBFS  peak {20 * np.log10(np.abs(mix).max()):.1f} dBFS")


def main():
    out_dir = Path(sys.argv[1]) if len(sys.argv) > 1 else (
        Path(__file__).resolve().parents[2] / "Assets/App/Resources/Audio")
    out_dir.mkdir(parents=True, exist_ok=True)
    for name in VARIANTS:
        render(name, out_dir)


if __name__ == "__main__":
    main()
