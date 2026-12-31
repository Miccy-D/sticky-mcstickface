#!/usr/bin/env python3
"""Makes the narrated lab videos from the app's own animations and the captions in LABS.md.

1. pip install kokoro-onnx soundfile, and install ffmpeg.
2. Download kokoro-v1.0.onnx and voices-v1.0.bin from https://github.com/thewh1teagle/kokoro-onnx/releases
3. dotnet run --project src -- --explainers FRAMES      (about 400 pictures for each lab)
4. python docs/video/narrate.py FRAMES kokoro-v1.0.onnx voices-v1.0.bin [lab ...]

The voices are computer-generated, in British English: Kokoro's "George" for odd-numbered labs and "Emma" for even ones.
"""
import pathlib, re, subprocess, sys, tempfile
import numpy as np, soundfile as sf
from kokoro_onnx import Kokoro

HERE = pathlib.Path(__file__).resolve().parent
FPS, VOICES, SPEED = 20, ("bm_george", "bf_emma"), 0.95
SAY = {"passkey": "pass key"}  # words to read differently from how they are written. Add any the voices get wrong


def sounds(k, text):
    """British sounds, with a long A in words such as path, last and answer."""
    for word, say in SAY.items():
        text = re.sub(rf"\b{word}\b", say, text, flags=re.I)
    plain, rp = (k.tokenizer.phonemize(text, x).split() for x in ("en-gb", "en-gb-x-rp"))
    assert len(plain) == len(rp), text
    out = [re.sub("a(?!ɪ|ʊ)", "ɑː", p) if "ɑː" in r and "ɑː" not in p else p for p, r in zip(plain, rp)]
    return " ".join(out)


def captions():
    for part in re.split(r"(?m)^## ", (HERE.parents[1] / "LABS.md").read_text("utf-8")):
        key, watch = re.search(r"<!-- lesson: [^|]+\| (\w+) \|", part), re.search(r"\*\*Watch\*\*\n((?:\d+\. .+\n)+)", part)
        if key and watch:
            yield key[1], [re.sub(r"^\d+\. ", "", x) for x in watch[1].strip().split("\n")]


def shown(caption):  # must match Seconds() in src/UI/Explainer.cs
    return max(3.6, 1.6 + len(caption.split()) * 0.34)


def main(frames, model, voices, *only):
    k = Kokoro(model, voices)
    for number, (key, caps) in enumerate(captions()):
        if only and key not in only:
            continue
        audio, parts, at, sr = [], [], 0.0, 24000
        for i, c in enumerate(caps):
            x, sr = k.create(sounds(k, c), voice=VOICES[number % 2], speed=SPEED, lang="en-gb", is_phonemes=True, trim=False)
            x = np.squeeze(x)
            lead, d = (0.7 if i == 0 else 0.25), shown(c)
            need = np.ceil(max(d, lead + len(x) / sr + 0.25) * FPS) / FPS  # hold the picture if the voice needs longer
            y = np.zeros(round(need * sr), dtype=np.float32)
            o = int(lead * sr)
            y[o:o + len(x)] = x
            audio.append(y)
            parts.append((at, d, need))
            at += d
        a = np.concatenate(audio)
        # Some speakers sleep in silence and then miss the start of the next sentence. A very soft, low sound keeps them awake.
        w = np.fft.rfft(np.random.default_rng(1).standard_normal(len(a)))
        hum = np.fft.irfft(w * np.exp(-((np.fft.rfftfreq(len(a), 1 / sr) - 70) / 30) ** 2), len(a))
        a = a + (hum / hum.std() * 10 ** (-68 / 20)).astype(np.float32)
        cuts = "".join(f"[0:v]trim=start={s:.3f}:duration={d:.3f},setpts=PTS-STARTPTS,tpad=stop_mode=clone:stop_duration={n:.3f},"
                       f"trim=duration={n:.3f},setpts=PTS-STARTPTS[v{i}];" for i, (s, d, n) in enumerate(parts))
        cuts += "".join(f"[v{i}]" for i in range(len(parts))) + f"concat=n={len(parts)}:v=1[v]"
        with tempfile.TemporaryDirectory() as t:
            sf.write(f"{t}/a.wav", a, sr)
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", f"{frames}/{key}/%04d.png", "-i", f"{t}/a.wav",
                            "-filter_complex", cuts, "-map", "[v]", "-map", "1:a", "-c:v", "libx264", "-preset", "slow", "-pix_fmt", "yuv420p", "-crf", "24",
                            "-c:a", "aac", "-b:a", "96k", "-af", "loudnorm=I=-16:TP=-3,aresample=48000,alimiter=limit=0.7:level=false", "-ar", "48000", "-movflags", "+faststart", str(HERE / f"{key}.mp4")], check=True)
        print(number + 1, key, VOICES[number % 2], f"{len(a) / sr:.2f}s", flush=True)


if __name__ == "__main__":
    if len(sys.argv) < 4:
        sys.exit(__doc__)
    main(*sys.argv[1:])
