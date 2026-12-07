"""Builds Docs/Showcase/PearlHunters_Showcase.pdf from the shots in Docs/Showcase/v2: a title page with the game's
TL;DR, one page per screenshot with a caption, grouped by the journey's chapters, and a closing tech page.
Usage: python make_showcase_pdf.py"""
import os
from PIL import Image, ImageDraw, ImageFont

SHOTS = r"C:\Users\User\388 Project\Docs\Showcase\v2"
OUT = r"C:\Users\User\388 Project\Docs\Showcase\PearlHunters_Showcase.pdf"
W, H = 1920, 1200                      # 16:10 pages
BG, INK, MUTED, GOLD, NAVY = (11, 34, 51), (244, 238, 220), (159, 180, 191), (242, 209, 139), (23, 52, 71)

def font(size, bold=False):
    for name in (("segoeuib.ttf" if bold else "segoeui.ttf"), ("arialbd.ttf" if bold else "arial.ttf")):
        try:
            return ImageFont.truetype(os.path.join(r"C:\Windows\Fonts", name), size)
        except OSError:
            pass
    return ImageFont.load_default()

def wrap(draw, text, f, width):
    lines, line = [], ""
    for word in text.split():
        test = (line + " " + word).strip()
        if draw.textlength(test, font=f) <= width: line = test
        else: lines.append(line); line = word
    if line: lines.append(line)
    return lines

def page():
    img = Image.new("RGB", (W, H), BG)
    return img, ImageDraw.Draw(img)

def footer(d, n):
    d.text((80, H - 60), "Pearl Hunters AR  ·  CSCI388  ·  progress showcase", font=font(24), fill=MUTED)
    d.text((W - 80, H - 60), str(n), font=font(24), fill=MUTED, anchor="ra")

PAGES = [
    ("Welcome to the majlis", [
        ("01_main_menu.png", "Main menu", "Pearl-and-sea theme with a single gold call to action, grouped settings with switches, and control hints that match headset or keyboard play."),
        ("02_majlis.png", "Bu Saeed's majlis", "A sitting room with sadu cushions, lanterns, mabkhara smoke, a low table and the mandoos. It is built as a virtual room, or the game plays in the player's own room through passthrough."),
        ("03_bu_saeed.png", "Bu Saeed, the guide", "A pearl diver's spirit with lip-sync, blinking and hand gestures that follow the mood of each sentence. Subtitles stay readable wherever the player moves."),
        ("04_gahwa_tray.png", "Gahwa hospitality", "Pick up the dallah and pour into a finjan; shake the cup to say thank you. Interrupt him and he picks up where he left off."),
        ("05_mandoos.png", "The mandoos", "Lift the lid of the family chest and pick up Mariam's keepsakes: sadu cloth, a gold murtaesha, attar and letters from the sea."),
    ]),
    ("The treasure hunt", [
        ("11_clue_shell.png", "A crew treasure", "Three treasures (map, shell, key) are hidden around the room. They hum, glow and buzz the controllers more strongly as you get closer."),
        ("12_clue_map.png", "The torn map", "Riddles lead to each one; they are stored on wrist slots and combined into the pearl map."),
        ("13_puzzle.png", "The pearling season", "Put the season in order, from the shore to the market, to open the way to the sea."),
    ]),
    ("Out to sea", [
        ("07_shore_sea.png", "The shore", "Out through the carved door: a beach, a jetty and dhows at anchor on a calm Gulf at golden hour, with rolling swells, sun glitter and foam lapping at the sand."),
        ("06_jetty_sambuk.png", "Boarding", "A gangplank across a real gap of water to Bu Saeed's sambuk."),
        ("08_sambuk_wide.png", "The sambuk", "A traditional pearling dhow modelled in Blender: lateen rig, rollers for the dive ropes, oars and lime-white hull."),
        ("09_deck.png", "On deck", "Woven palm baskets, rope coils, the hajar stones, the mast partner and the diver's gear mat."),
        ("10_poop_deck.png", "The poop deck", "Steps up to the helm and the captain's brass-studded chest."),
        ("14_sailing.png", "Setting sail", "The boat carries the player to the pearl bank; the world, the boat and the subtitles move together."),
        ("15_dive_gear.png", "Gearing up", "Put on the fattam (nose clip), khabat (finger guards) and dayeen (basket), then take hold of the hajar to dive."),
    ]),
    ("The pearl beds", [
        ("16_reef_arrival.png", "Arrival", "Down the rope onto a reef of corals, seagrass and light shafts."),
        ("17_wreck.png", "The wreck", "The broken hull of Bu Saeed's dhow, lost in the shamal storm."),
        ("18_green_turtle.png", "Green turtle", "Scute shell, sculpted head and paddle flippers; swims a slow loop over the reef."),
        ("19_dugong.png", "Dugong (bagarat al-bahr)", "Grazes over the seagrass meadow, with a downturned muzzle and a beating fluke."),
        ("20_stingray.png", "Blue-spotted ray", "Wings ripple as it glides over the sand."),
        ("21_fish_school.png", "Schools of fish", "Snappers, surgeonfish, trevally and sardines swim as living schools, parting around the diver."),
        ("22_pearl_chest.png", "Al-Qamar", "The key opens the chest and the pearl Bu Saeed lost rises in its light."),
        ("23_results.png", "Homecoming and results", "Score, pearls found, a heritage fact and the Pearl Quiz."),
    ]),
]

TLDR = [
    "A Meta Quest 3 VR / mixed-reality game about the UAE's pearl-diving heritage, built in Unity.",
    "Bu Saeed, an old pearl diver, welcomes you into his majlis. A shamal storm sank his dhow and lost Al-Qamar, the finest pearl of his life. You help bring it home.",
    "Pour gahwa and open the mandoos; hunt three crew treasures with hot-and-cold hints; solve the pearling-season puzzle.",
    "Walk to the jetty, board a sambuk and sail to the pearl bank; put on the fattam, khabat and dayeen, and dive.",
    "Explore a reef with turtles, rays, a dugong and fish schools, find the wreck and open the chest with the pearl; sail home for your score and a quiz.",
    "About 80 voiced lines with Arabic phrases and pearling words, subtitles with meanings, unlockable heritage facts.",
]
TECH = [
    "Unity 6 (URP) with OpenXR and XR Interaction Toolkit: hands, ray pointer, grab, sockets, smooth locomotion with comfort options.",
    "Passthrough mixed reality in the player's real room, or a fully virtual majlis.",
    "Bu Saeed: rigged character with loudness-driven lip-sync, blinking, mood-matched gestures, and narration that resumes after interruptions.",
    "Custom shaders: Gerstner-wave sea with shore foam, and swimming animation for fish, rays, the dugong and seagrass.",
    "Models built procedurally in code and Blender (boat, turtle, dugong, fish, reef); optimised for Quest (about 220k triangles per scene).",
    "Keyboard and mouse play when no headset is connected; 99 automated EditMode tests.",
]

def bullets(d, items, x, y, width, f, gap=14):
    for t in items:
        lines = wrap(d, t, f, width - 40)
        d.ellipse((x, y + 14, x + 12, y + 26), fill=GOLD)
        for ln in lines:
            d.text((x + 34, y), ln, font=f, fill=INK); y += f.size + 10
        y += gap
    return y

pages = []
img, d = page()
d.text((W // 2, 150), "PEARL HUNTERS AR", font=font(96, True), fill=GOLD, anchor="mm")
d.text((W // 2, 235), "A Gulf pearl-diving heritage adventure  ·  progress showcase", font=font(36), fill=MUTED, anchor="mm")
d.line((W // 2 - 260, 290, W // 2 + 260, 290), fill=GOLD, width=3)
d.text((140, 340), "TL;DR", font=font(44, True), fill=GOLD)
bullets(d, TLDR, 140, 410, W - 280, font(34))
footer(d, 1); pages.append(img)

n = 2
for chapter, shots in PAGES:
    for fname, title, caption in shots:
        path = os.path.join(SHOTS, fname)
        if not os.path.exists(path): print("missing", fname); continue
        img, d = page()
        d.text((80, 50), chapter.upper(), font=font(28, True), fill=(79, 195, 184))
        d.text((80, 90), title, font=font(54, True), fill=GOLD)
        shot = Image.open(path).convert("RGB")
        box_w, box_h = W - 160, 820
        scale = min(box_w / shot.width, box_h / shot.height)
        shot = shot.resize((int(shot.width * scale), int(shot.height * scale)), Image.LANCZOS)
        x0 = (W - shot.width) // 2
        img.paste(shot, (x0, 170))
        d.rectangle((x0 - 2, 168, x0 + shot.width + 1, 170 + shot.height + 1), outline=GOLD, width=2)
        y = 170 + shot.height + 24
        for ln in wrap(d, caption, font(32), W - 160)[:3]:
            d.text((80, y), ln, font=font(32), fill=INK); y += 42
        footer(d, n); pages.append(img); n += 1

img, d = page()
d.text((140, 120), "Under the hood", font=font(60, True), fill=GOLD)
bullets(d, TECH, 140, 230, W - 280, font(34))
footer(d, n); pages.append(img)

pages[0].save(OUT, save_all=True, append_images=pages[1:], resolution=150)
print("wrote", OUT, len(pages), "pages")
