"""Curates Sonniss GDC bundle recordings into game-ready clips for Pearl Hunters.
Trims, mixes to mono (for 3D spatial sound), resamples to 44.1 kHz 16-bit, normalises,
fades one-shots and cross-fades loops. Licence: Sonniss #GameAudioGDC (royalty-free, no attribution).
Usage: python Tools/curate_sonniss.py"""
import os
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly
from math import gcd

MUSIC = r"C:/Users/User/Music"
OUT = r"C:/Users/User/388 Project/Assets/PearlHunters/Audio/Sonniss"
SR = 44100

# name: (file name to find, start s, length s or None, kind 'shot'|'loop', target peak)
CLIPS = {
    "underwater_bed_loop": ("UWM027.wav", 2.0, 36.0, "loop", 0.6),
    "bubbles_loop":        ("WATRUndwtr_Evolving Underwater Bubbles_JSE_WIM.wav", 30.0, 26.0, "loop", 0.6),
    "wreck_creak_loop":    ("DOORGate_Wooden Metal Hinge Creaks_Jake Fielding_Squeaky Gates.wav", 0.0, 20.0, "loop", 0.5),
    "shore_loop":          ("WATRLap_Lake Small Sandy Beach Loop_Cascadia Shore Waves.wav", 20.0, 32.0, "loop", 0.5),
    "plunge":              ("WATRImpt_Impact20_InMotionAudio_Submerge.wav", 0.0, None, "shot", 0.9),
    "water_rise":          ("Bluezone_BC0298_designed_water_transition_impact_017.wav", 0.0, None, "shot", 0.85),
    "water_swish":         ("Bluezone_BC0298_designed_water_texture_014.wav", 0.0, None, "shot", 0.7),
    "water_burst":         ("Bluezone_BC0298_designed_water_impact_006.wav", 0.0, 2.2, "shot", 0.8),
    "latch":               ("Closing Latches 4.wav", 0.0, None, "shot", 0.9),
    "coins":               ("falling_coins_rotation_1.wav", 0.0, None, "shot", 0.8),
    "shell_snap":          ("WOODBrk_Snap09_InMotionAudio_Wood.wav", 0.35, 0.9, "shot", 0.8),
    "rope_scrape":         ("WOODFric_Scrapes09_InMotionAudio_Wood.wav", 0.0, None, "shot", 0.7),
    "rope_run":            ("BOATMech_EXT Small yacht, rope moving through metal_RogueWaves_YachtMarina.wav", 1.0, 3.2, "shot", 0.8),
    "chest_creak":         ("DOORCreak_Wooden Door, Opening and Closing 09_RogueWaves_CreakingDoor.wav", 3.0, 4.0, "shot", 0.75),
    "page_turn":           ("PAPRHndl_Large Book Squeak Page Turn_ 01_MWSFX_CDAP.wav", 0.0, None, "shot", 0.8),
    "breath_in":           ("HMNBrth_Human, Adult, Male, Breathe, Mouth, Slow,_UberDuo_INHL.wav", 5.3, 2.4, "shot", 0.7),
    "gasp":                ("HMNBrth_Human, Adult, Male, Breath, Surprise, Gasp_UberDuo_INHL_17.wav", 0.0, None, "shot", 0.75),
    "ui_click":            ("UIClick_Select Middle 29_RSCPC_USIN.wav", 0.0, None, "shot", 0.6),
    "wood_knock":          ("WOODImpt_Drops20_InMotionAudio_Wood.wav", 0.0, None, "shot", 0.8),
}


def find(name):
    for root, _, files in os.walk(MUSIC):
        if name in files:
            return os.path.join(root, name)
    raise FileNotFoundError(name)


def process(src, start, length, kind, peak):
    info = sf.info(src)
    sr = info.samplerate
    s0 = int(start * sr)
    frames = int(length * sr) if length else info.frames - s0
    data, _ = sf.read(src, start=s0, frames=frames, always_2d=True, dtype="float64")
    mono = data.mean(axis=1)
    mono -= mono.mean()
    if sr != SR:
        g = gcd(sr, SR)
        mono = resample_poly(mono, SR // g, sr // g)
    if kind == "loop":
        x = min(len(mono) // 4, int(1.5 * SR))
        body = mono[: len(mono) - x].copy()
        ramp = np.linspace(0.0, 1.0, x)
        body[:x] = body[:x] * ramp + mono[len(mono) - x:] * (1.0 - ramp)
        mono = body
    else:
        fi, fo = int(0.003 * SR), min(int(0.08 * SR), len(mono) // 3)
        mono[:fi] *= np.linspace(0, 1, fi)
        mono[-fo:] *= np.linspace(1, 0, fo)
    m = np.abs(mono).max()
    if m > 1e-6:
        mono *= peak / m
    return mono


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, (file, start, length, kind, peak) in CLIPS.items():
        src = find(file)
        audio = process(src, start, length, kind, peak)
        dst = os.path.join(OUT, name + ".wav")
        sf.write(dst, audio, SR, subtype="PCM_16")
        print(f"{name:22s} {len(audio) / SR:6.2f}s  <- {file}")


if __name__ == "__main__":
    main()
