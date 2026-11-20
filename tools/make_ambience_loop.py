# Cuts a seamless mono loop from a long 16-bit PCM WAV (for the day-time ambience).
# Takes <seconds> from <start>, downmixes to mono, resamples to 22050 Hz (linear) and
# crossfades the last 2 s into the start so the clip loops without a click.
# Usage: python3 -E -P tools/make_ambience_loop.py <in.wav> <out.wav> <start_s> <seconds>
import sys, wave
import numpy as np

src, dst, start, length = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4])
with wave.open(src, "rb") as w:
    ch, sw, rate = w.getnchannels(), w.getsampwidth(), w.getframerate()
    assert sw == 2, "16-bit PCM expected"
    w.setpos(int(start * rate))
    raw = w.readframes(int((length + 2.0) * rate))
x = np.frombuffer(raw, dtype="<i2").astype(np.float32).reshape(-1, ch).mean(axis=1)
out_rate = 22050
t_out = np.arange(int(len(x) * out_rate / rate)) * (rate / out_rate)
y = np.interp(t_out, np.arange(len(x)), x)
fade = int(2.0 * out_rate)
body, tail = y[:-fade].copy(), y[-fade:]
ramp = np.linspace(0.0, 1.0, fade)
body[:fade] = body[:fade] * ramp + tail * (1.0 - ramp)
pcm = np.clip(body, -32768, 32767).astype("<i2")
with wave.open(dst, "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(out_rate)
    w.writeframes(pcm.tobytes())
print("HLAMB wrote", dst, "%.1f s" % (len(pcm) / out_rate))
