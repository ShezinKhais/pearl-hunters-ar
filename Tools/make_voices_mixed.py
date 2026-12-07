"""Voices ALL of Bu Saeed's lines (English and the Arabic phrases) with one multilingual neural voice, saying every Arabic term
(names, places, tools, songs) from Arabic script so it keeps a native Arabic pronunciation.

Each line is split at the Arabic terms; English pieces and Arabic pieces are synthesised by the
SAME speaker (en-US-AndrewMultilingualNeural speaks both), trimmed and joined with natural pauses.
Output: Resources/PearlHunters/Voice/<id>.ogg. Old clips with the same id (any extension) are moved
to Tools/voice_backup/ first, so the previous take can be restored.

Usage: python make_voices_mixed.py [--only id1,id2] [--voice en-US-AndrewMultilingualNeural]"""
import asyncio, io, os, re, shutil, sys
import numpy as np
import soundfile as sf
import edge_tts

STORY = r"C:/Users/User/388 Project/Assets/PearlHunters/Scripts/Core/StoryLines.cs"
OUT = r"C:/Users/User/388 Project/Assets/PearlHunters/Resources/PearlHunters/Voice"
BACKUP = r"C:/Users/User/388 Project/Tools/voice_backup"

args = sys.argv[1:]
# One speaker for everything: an Emirati voice reads the English too, so Bu Saeed has one natural Gulf accent
# and his Arabic words are never a different man "ad-libbing".
VOICE = args[args.index("--voice") + 1] if "--voice" in args else "en-US-AndrewMultilingualNeural"
RATE, PITCH = "-6%", "-6Hz"   # unhurried and a little deeper: an elder
# Arabic (the ar_* phrases and every Arabic term inside an English line) is spoken by a native Emirati voice,
# so names, tools and greetings keep a true Gulf pronunciation instead of an English accent.
AR_VOICE = args[args.index("--ar-voice") + 1] if "--ar-voice" in args else "ar-AE-HamdanNeural"
AR_RATE, AR_PITCH = "-8%", "-4Hz"
only = args[args.index("--only") + 1].split(",") if "--only" in args else None

# Arabic terms as they appear in the English script -> Arabic script spoken in their place.
TERMS = {
    # fully vowelled, like the ar_* phrases, so the voice says each word exactly as Bu Saeed's marhaba
    "bagarat al-bahr": "بَقَرَةْ البَحَرْ",
    "Al-Qamar": "القَمَرْ",
    "Al-Qafal": "القَفَّالْ",
    "Bu Rashid": "بُو رَاشِدْ",
    "Bu Saeed": "بُو سَعِيدْ",
    "nakhuda": "نُوخِذَة",
    "nahham": "نَهَّامْ",
    "nahma": "نَهْمَة",
    "sambuk": "سَنْبُوكْ",
    "shamal": "شَمَالْ",
    "Mariam": "مَرْيَمْ",
    "fattam": "فَطَّامْ",
    "ghais": "غَيْصْ",
    "majlis": "مَجْلِسْ",
    "Gahwa": "قَهْوَة",
    "gahwa": "قَهْوَة",
    "dallah": "دَلَّة",
    "finjan": "فِنْجَانْ",
    "seib": "سِيبْ",
    "dana": "دَانَة",
    "al-dasha": "الدَّشَّة",
    "khabat": "خَبَطْ",
    "Khabat": "خَبَطْ",
    "dayeen": "دِيِّينْ",
    "hajar": "حَجَرْ",
    "ghawasa": "غَوَّاصَة",
    "hayrat": "هَيْرَاتْ",
    "hayr": "هَيْرْ",
    "mandoos": "مَنْدُوسْ",
    "attar": "عِطْرْ",
}
TERM_RE = re.compile(r"\b(" + "|".join(re.escape(t) for t in sorted(TERMS, key=len, reverse=True)) + r")\b")


# Terms the (single, multilingual) voice says IN ARABIC inside an English sentence: the word is written in Arabic
# script in the text sent to the voice, so it keeps its Gulf pronunciation without a second speaker or a splice.
# every Arabic term, except gahwa: from Arabic script the voice says classical "qahwa", while the Gulf word (and the
# subtitle) is "gahwa", which the plain spelling already gives
INLINE_AR = set(TERMS) - {"Gahwa", "gahwa"}
INLINE_RE = re.compile(r"(" + "|".join(re.escape(t) for t in sorted(INLINE_AR, key=len, reverse=True)) + r")")

SPLICE = "--splice" in args     # old behaviour: cut each line at the Arabic terms (choppy, so off by default)

def segments(text):
    if not SPLICE:
        spoken = INLINE_RE.sub(lambda m: TERMS[m.group(1)], text)
        return [[spoken, bool(re.search(r"[؀-ۿ]", text)), ""]]
    """List of [spoken_text, is_arabic, punctuation_after]. Pure-punctuation pieces become the
    previous piece's trailing punctuation, which only decides the pause length."""
    raw, pos = [], 0
    for m in TERM_RE.finditer(text):
        if m.start() > pos:
            raw.append([text[pos:m.start()], False])
        raw.append([TERMS[m.group(1)], True])
        pos = m.end()
    if pos < len(text):
        raw.append([text[pos:], False])
    out = []
    for t, ar in raw:
        if not ar and re.search(r"[؀-ۿ]", t):
            ar = True   # a whole line written in Arabic script
        if not ar and not re.search(r"\w", t):
            if out:
                out[-1][2] += t
            continue
        if not ar:
            # leading punctuation of an English piece belongs to the pause before it
            lead = re.match(r"^[\s,.:;!?]*", t).group(0)
            if lead.strip() and out:
                out[-1][2] += lead
            t = t[len(lead):]
        out.append([t, ar, ""])
    return out


async def tts_once(text):
    voice, rate, pitch = VOICE, RATE, PITCH
    buf = bytearray()
    async for chunk in edge_tts.Communicate(text, voice, rate=rate, pitch=pitch).stream():
        if chunk["type"] == "audio":
            buf.extend(chunk["data"])
    data, sr = sf.read(io.BytesIO(bytes(buf)), always_2d=True)
    return data.mean(axis=1), sr


async def tts(text):
    """The service sometimes returns no audio for a lone short word; retry, then try equivalent spellings."""
    variants = [text]
    if re.search(r"[؀-ۿ]", text):
        variants += [text + ".", text.replace("ة", "ه"), "ال" + text if not text.startswith("ال") else text + "!"]
    last = None
    for v in variants:
        for attempt in range(3):
            try:
                return await tts_once(v)
            except edge_tts.exceptions.NoAudioReceived as e:
                last = e
                await asyncio.sleep(1.5)
    raise last


def trim(x, sr, thr_ratio=0.02, pad=0.03):
    if len(x) == 0:
        return x
    env = np.abs(x)
    thr = env.max() * thr_ratio
    idx = np.where(env > thr)[0]
    if len(idx) == 0:
        return x[:0]
    a = max(0, idx[0] - int(pad * sr)); b = min(len(x), idx[-1] + int(pad * sr))
    return x[a:b]


def pause_after(text):
    t = text.rstrip()
    if t.endswith((".", "!", "?")):
        return 0.32
    if t.endswith((",", ":", ";")):
        return 0.18
    return 0.05   # mid-phrase join (e.g. "wear the" + fattam)


async def voice_line(lid, text):
    parts = segments(text)
    audio, sr = [], None
    for i, (t, ar, trailing) in enumerate(parts):
        spoken = t.strip()
        if not spoken:
            continue
        x, sr = await tts(spoken)
        x = trim(x, sr)
        rms = np.sqrt(np.mean(x ** 2)) if len(x) else 0.0
        if rms > 1e-5:
            x = x * (0.12 / rms)   # level every piece, so the switch between the two voices never jumps in volume
        audio.append(x)
        gap = pause_after(t + trailing) if i < len(parts) - 1 else 0.0
        if gap:
            audio.append(np.zeros(int(gap * sr)))
    lead = np.zeros(int(0.12 * sr)); tail = np.zeros(int(0.2 * sr))
    y = np.concatenate([lead] + audio + [tail])
    y = y / max(1e-6, np.abs(y).max()) * 0.89   # consistent peak level across lines
    for f in os.listdir(OUT):
        base, ext = os.path.splitext(f)
        if ext == ".meta":
            base, ext = os.path.splitext(base)
        if base == lid:
            os.makedirs(BACKUP, exist_ok=True)
            shutil.move(os.path.join(OUT, f), os.path.join(BACKUP, f))
    path = os.path.join(OUT, lid + ".ogg")
    sf.write(path, y.astype(np.float32), sr, format="OGG", subtype="VORBIS")
    return len(y) / sr, sum(1 for p in parts if p[1])


async def main():
    src = open(STORY, encoding="utf-8").read()
    lines = [(k, v.replace("\\n", " ").replace('\\"', '"'))
             for k, v in re.findall(r'\["([a-z0-9_]+)"\] = "((?:[^"\\]|\\.)*)"', src) if not k.startswith("ar_")]
    # The Arabic phrases (StoryLines.ArabicScript) use the same speaker, pace and pitch, so Bu Saeed's
    # Arabic and English sound like one man code-switching, not two different people.
    lines += re.findall(r'\{"(ar_[a-z0-9_]+)", "([^"]+)"\}', src)
    for lid, text in lines:
        if only and lid not in only:
            continue
        for attempt in range(3):
            try:
                secs, n_ar = await voice_line(lid, text)
                print(f"{lid:16s} {secs:5.1f}s  arabic terms: {n_ar}")
                break
            except Exception as e:
                print(f"{lid}: retry after {e}")
                await asyncio.sleep(2)


asyncio.run(main())
