"""Prints duration / sample rate / channels / loudest moment of WAV files (used to curate Sonniss sounds)."""
import sys
import numpy as np
import soundfile as sf

for path in sys.argv[1:]:
    info = sf.info(path)
    data, sr = sf.read(path, frames=min(info.frames, sr_frames := int(info.samplerate * 120)), always_2d=True)
    mono = data.mean(axis=1)
    win = max(1, sr // 10)
    n = len(mono) // win
    rms = np.sqrt((mono[: n * win].reshape(n, win) ** 2).mean(axis=1)) if n else np.array([0.0])
    peak_t = rms.argmax() * 0.1
    print(f"{info.duration:7.1f}s {info.samplerate}Hz {info.channels}ch peak@{peak_t:5.1f}s rms_max={rms.max():.3f}  {path.split('/')[-1]}")
