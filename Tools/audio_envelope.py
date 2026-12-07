"""Prints a coarse loudness envelope (0.5 s windows) to find usable segments: python audio_envelope.py <wav>"""
import sys
import numpy as np
import soundfile as sf

data, sr = sf.read(sys.argv[1], always_2d=True)
mono = data.mean(axis=1)
win = int(sr * 0.5)
n = len(mono) // win
rms = np.sqrt((mono[: n * win].reshape(n, win) ** 2).mean(axis=1))
top = rms.max() or 1
for i, r in enumerate(rms):
    print(f"{i * 0.5:6.1f}s {'#' * int(40 * r / top)}")
