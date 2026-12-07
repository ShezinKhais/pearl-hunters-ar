"""Generates Bu Saeed's voice lines with EasyVoice (MCP endpoint) into the Unity Resources folder.
Usage: python make_voices.py <keyfile> [--count] [--only id1,id2] [--voice am_michael] [--speed 0.92]"""
import json, os, re, sys, time, urllib.request

STORY = r"C:/Users/User/388 Project/Assets/PearlHunters/Scripts/Core/StoryLines.cs"
OUT = r"C:/Users/User/388 Project/Assets/PearlHunters/Resources/PearlHunters/Voice"
URL = "https://easyvoice.ae/api/mcp"

src = open(STORY, encoding="utf-8").read()
lines = dict(re.findall(r'\["([a-z0-9_]+)"\] = "((?:[^"\\]|\\.)*)"', src))
# Arabic phrases are spoken from their Arabic script (StoryLines.ArabicScript) with the native Arabic voice.
for k, v in re.findall(r'\{"(ar_[a-z0-9_]+)", "([^"]+)"\}', src):
    lines[k] = v

args = sys.argv[1:]
key = open(args[0]).read().strip()
voice = args[args.index("--voice") + 1] if "--voice" in args else "am_michael"
speed = float(args[args.index("--speed") + 1]) if "--speed" in args else 0.92
only = args[args.index("--only") + 1].split(",") if "--only" in args else None

if "--count" in args:
    print(len(lines), "lines,", sum(len(v) for v in lines.values()), "characters")
    sys.exit(0)


def call(name, arguments):
    body = json.dumps({"jsonrpc": "2.0", "id": 1, "method": "tools/call",
                       "params": {"name": name, "arguments": arguments}}).encode()
    req = urllib.request.Request(URL, data=body, headers={
        "Authorization": "Bearer " + key, "Content-Type": "application/json",
        "Accept": "application/json, text/event-stream", "User-Agent": "pearl-hunters-build"})
    with urllib.request.urlopen(req, timeout=120) as r:
        d = json.loads(r.read())
    res = d.get("result", {})
    text = res.get("content", [{}])[0].get("text", "")
    if res.get("isError") or "error" in d:
        raise RuntimeError(text or json.dumps(d.get("error")))
    return text


os.makedirs(OUT, exist_ok=True)
todo = [(k, v) for k, v in lines.items() if (only is None or k in only)]
done = 0
for lid, text in todo:
    path = os.path.join(OUT, lid + ".mp3")
    if os.path.exists(path) and only is None:
        continue
    spoken = text.replace("\\n", " ")
    for attempt in range(4):
        try:
            is_ar = lid.startswith("ar_")
            res = call("text_to_speech", {"text": spoken, "voice": "ar_m1" if is_ar else voice,
                                          "speed": 0.9 if is_ar else speed, "format": "mp3"})
            m = re.search(r"https://easyvoice\.ae/api/tts/audio/[^\s\"']+", res)
            if not m:
                raise RuntimeError("no audio url in: " + res[:200])
            req = urllib.request.Request(m.group(0), headers={"User-Agent": "pearl-hunters-build"})
            with urllib.request.urlopen(req, timeout=120) as r:
                open(path, "wb").write(r.read())
            done += 1
            print("ok", lid, len(spoken))
            break
        except Exception as e:
            msg = str(e)
            print("retry", lid, msg[:160])
            if "quota" in msg.lower():
                sys.exit("daily quota reached")
            time.sleep(4 * (attempt + 1))
    time.sleep(3.2)  # stay under 20 requests/minute
print("generated", done)
try:
    print(call("get_usage", {})[:300])
except Exception as e:
    print("usage check failed", e)
