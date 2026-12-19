"""Tổng hợp tiếng bấm nút: đầu cơ (da) gõ nhẹ vào bi (nhựa phenolic). Không dùng mẫu thu âm.

Chạy:  python -I tools/sfx/ui_click.py [thư_mục_ra]
Ra:    ui_cue_tap_01.wav, ui_cue_tap_02.wav (mono, 44 100 Hz, 16 bit), mặc định vào
       Assets/App/Resources/Audio/. Hai bản hơi khác nhau để bấm liên tục không nghe y hệt.

Thành phần:
- "tách": bi cứng rung rất ngắn ở 3-5 kHz (vài ms), là phần nghe rõ nhất.
- "cộc": đầu cơ da mềm, dải 900-1500 Hz, tắt trong ~15 ms, làm tiếng tròn, không chói.
- thân: chút trầm ~220 Hz cho có lực, và một chút vang phòng rất ngắn.
Hạt giống cố định nên chạy lại ra đúng file cũ.
"""

import sys
import wave
from pathlib import Path

import numpy as np

SR = 44100
LENGTH = 0.22


def tap(rng, tone_hz, click_hz, tip_hz):
    n = int(SR * LENGTH)
    t = np.arange(n) / SR

    # Bi: vài mode rung cao, tắt rất nhanh.
    ball = np.zeros(n)
    for ratio, amp, decay in ((1.0, 1.0, 0.0035), (1.52, 0.6, 0.0025), (2.31, 0.3, 0.0015)):
        ball += amp * np.sin(2 * np.pi * click_hz * ratio * t + rng.uniform(0, 6.28)) * np.exp(-t / decay)

    # Đầu cơ: tiếng "cộc" tròn.
    tip = np.sin(2 * np.pi * tip_hz * t) * np.exp(-t / 0.012)

    # Thân: trầm nhẹ, hơi tụt cao độ như va chạm thật.
    body = np.sin(2 * np.pi * (tone_hz + 60 * np.exp(-t / 0.01)) * t) * np.exp(-t / 0.03)

    # Nhiễu va chạm rất ngắn ở đầu.
    burst = rng.standard_normal(n) * np.exp(-t / 0.0007)

    sig = 0.55 * ball + 0.7 * tip + 0.35 * body + 0.25 * burst

    # Vang phòng rất ngắn (nhiễu tắt dần, lọc mềm) để không khô như tiếng máy.
    ir_n = int(SR * 0.12)
    ir_t = np.arange(ir_n) / SR
    ir = rng.standard_normal(ir_n) * np.exp(-ir_t / 0.025)
    ir = np.convolve(ir, np.ones(8) / 8, mode="same")
    ir /= np.sqrt(np.sum(ir ** 2))
    wet = np.convolve(sig, ir)[:n]
    sig = 0.85 * sig + 0.15 * wet

    # Cửa sổ đầu 0.3 ms để không bị bụp, cuối tắt mượt về 0.
    a = int(SR * 0.0003)
    sig[:a] *= np.linspace(0, 1, a)
    f = int(SR * 0.04)
    sig[-f:] *= np.linspace(1, 0, f)
    return sig / np.abs(sig).max() * 0.89  # đỉnh -1 dBFS; âm lượng thật chỉnh trong UiClickSound


def main():
    out_dir = Path(sys.argv[1]) if len(sys.argv) > 1 else (
        Path(__file__).resolve().parents[2] / "Assets/App/Resources/Audio")
    out_dir.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(7)
    variants = [(220, 3900, 1150), (205, 4250, 1050)]
    for i, (tone, click, tip_hz) in enumerate(variants, start=1):
        pcm = np.round(tap(rng, tone, click, tip_hz) * 32767).astype("<i2")
        path = out_dir / f"ui_cue_tap_{i:02d}.wav"
        with wave.open(str(path), "wb") as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(SR)
            w.writeframes(pcm.tobytes())
        print(path)


if __name__ == "__main__":
    main()
