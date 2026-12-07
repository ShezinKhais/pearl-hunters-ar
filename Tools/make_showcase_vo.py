"""Voice-over for the showcase video, made with the same tool as Bu Saeed's lines (make_voices_mixed.py: Edge neural TTS,
Arabic terms spoken from Arabic script) but a different speaker, so the narrator never sounds like the guide.

Output: Docs/Showcase/video/vo/<shot>.wav and vo/durations.json (seconds per shot, read by the showcase recorder).
Usage: python make_showcase_vo.py [--voice en-US-AvaMultilingualNeural] [--only id1,id2]"""
import asyncio, json, os, sys
import numpy as np
import soundfile as sf

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Docs", "Showcase", "video", "vo")

# Reuse the voice-line tool's synthesis, Arabic term table and trimming; only the speaker changes.
src = open(os.path.join(HERE, "make_voices_mixed.py"), encoding="utf-8").read()
src = src.replace("asyncio.run(main())", "")
tool = {"__name__": "voice_tool", "__file__": os.path.join(HERE, "make_voices_mixed.py")}
argv, sys.argv = sys.argv, [sys.argv[0]]
exec(compile(src, "make_voices_mixed.py", "exec"), tool)
sys.argv = argv
args = sys.argv[1:]
tool["VOICE"] = args[args.index("--voice") + 1] if "--voice" in args else "en-US-AvaMultilingualNeural"
tool["RATE"], tool["PITCH"] = "-2%", "+0Hz"
only = args[args.index("--only") + 1].split(",") if "--only" in args else None

# shot id -> narration. Shots the recorder plays without narration (Bu Saeed speaking) are not listed here.
SHOTS = [
    ("title", "Pearl Hunters. A virtual reality journey into the pearl-diving heritage of the United Arab Emirates, built in Unity 6 for Meta Quest 3."),
    ("majlis", "You begin in a traditional majlis, with a Sadu rug, brass lanterns, a dallah of gahwa, and a window looking out over the Gulf at golden hour."),
    ("guide", "This is Bu Saeed, a pearl diver from the last great seasons. His finest pearl, Al-Qamar, the Moon, was lost when a shamal storm sank his dhow. All of his lines are voiced, in English and Gulf Arabic, with subtitles."),
    ("gahwa", "Before the hunt, you do what every guest does. Tilt the dallah and pour Arabic coffee into a small finjan."),
    ("mandoos", "Objects around the room hold stories. Open the mandoos chest to find keepsakes. Every fact you discover is saved in the heritage gallery."),
    ("hunt", "Then the hunt begins. Each chapter opens with a riddle. The crew's lost treasures glow, hum, and make your controllers vibrate more strongly the closer you get."),
    ("grab", "Grab a treasure to inspect it. The thumbstick enlarges it or shrinks it, and your wrist inventory keeps it safe."),
    ("combine", "The map, the shell and the merchant's key each teach part of the pearling trade. Join the shell and the map, and the Pearl Map shows where the wreck lies."),
    ("puzzle", "Next, put the pearling season in order: prepare the dhow, dive, open the oysters, and trade the pearls."),
    ("departure", "The door opens onto the shore. Walk down to the jetty and board the sambuk, a traditional pearling boat."),
    ("voyage", "The crew sets sail for the pearl banks. Bu Saeed tells you about al-dasha, the day the whole fleet left together, and who did what on board."),
    ("gear", "At the oyster bank you gear up like a real ghais: the fattam nose clip, the khabat finger guards, and the dayeen basket. Then you take hold of the hajar, the stone that carries you down."),
    ("reef", "Then you dive. The seabed is alive with coral, kelp, turtles, rays, a grazing dugong and shoals of fish, under shafts of sunlight from the surface."),
    ("teleport", "Underwater, you move by teleporting between glowing anchors."),
    ("moments", "Four hands-on moments bring the history to life. Tug the rope to signal the seib. Hold your breath with the fattam. Prise open oysters, most of them empty. And strike the nahham's drum."),
    ("wreck", "At the wreck of his sambuk, the merchant's key opens Bu Saeed's chest."),
    ("homecoming", "Hauled up by the seib, you sail home for Al-Qafal, the homecoming."),
    ("results", "Your score depends on your time and the hints you used. Then the Pearl Quiz asks about the facts you met on this run."),
    ("credits", "Pearl Hunters. Bringing the Moon home. Thank you for watching."),
]


async def main():
    os.makedirs(OUT, exist_ok=True)
    dur_path = os.path.join(OUT, "durations.json")
    durations = json.load(open(dur_path)) if os.path.exists(dur_path) else {}
    for sid, text in SHOTS:
        if only and sid not in only:
            continue
        for attempt in range(3):
            try:
                parts = tool["segments"](text)
                spoken = parts[0][0]
                x, sr = await tool["tts"](spoken)
                x = tool["trim"](x, sr)
                x = x / max(1e-6, np.abs(x).max()) * 0.89
                sf.write(os.path.join(OUT, sid + ".wav"), x.astype(np.float32), sr)
                durations[sid] = round(len(x) / sr, 3)
                print(f"{sid:12s} {durations[sid]:5.1f}s")
                break
            except Exception as e:
                print(f"{sid}: retry after {e}")
                await asyncio.sleep(2)
    json.dump(durations, open(dur_path, "w"), indent=1)
    print("total narration", round(sum(durations.values()), 1), "s")


asyncio.run(main())
