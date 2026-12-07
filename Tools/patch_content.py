"""One-off patch: facts, lines, Arabic phrases and quiz questions for the world-building update."""
import os

ROOT = os.path.join(os.path.dirname(__file__), "..", "Assets", "PearlHunters", "Scripts")


def patch(rel, pairs):
    p = os.path.join(ROOT, rel)
    s = open(p, encoding="utf-8").read()
    for a, b in pairs:
        if a not in s:
            raise SystemExit(f"missing in {rel}: {a[:80]}")
        s = s.replace(a, b, 1)
    open(p, "w", encoding="utf-8").write(s)


patch("Core/HeritageDatabase.cs", [(
    '            new HeritageFact("decline", "The End of an Era", "",',
    '''            new HeritageFact("gahwa", "Arabic Coffee", "Gahwa",
                "Gahwa is poured from a dallah into small finjan cups and offered to every guest in the majlis. Serving it is recognised by UNESCO as intangible cultural heritage of the UAE."),
            new HeritageFact("dugong", "The Sea Cow", "Bagarat al-Bahr",
                "The waters of the UAE are home to one of the largest dugong populations in the world. These gentle sea cows graze on seagrass meadows."),
            new HeritageFact("dana", "The Finest Pearls", "Dana",
                "The largest, roundest and most lustrous pearls were called dana. A single dana could change a diver's fortune."),
            new HeritageFact("mandoos", "The Treasure Chest", "Mandoos",
                "The mandoos is a wooden chest decorated with brass studs and plates. Emirati families kept their most precious things in it: jewellery, perfume and fine clothes."),
            new HeritageFact("barjeel", "The Wind Tower", "Barjeel",
                "Wind towers, barjeel, caught the breeze above old Gulf houses and funnelled it down into the rooms below, cooling homes long before air conditioning."),
            new HeritageFact("decline", "The End of an Era", "",''')])

patch("Core/HeritageQuiz.cs", [(
    '            new QuizQuestion("ghais",',
    '''            new QuizQuestion("gahwa", "What is gahwa poured from?", "A dallah", "A jahla", "A mabkhara"),
            new QuizQuestion("dugong", "What do dugongs eat?", "Seagrass", "Oysters", "Small fish"),
            new QuizQuestion("dana", "What was a dana?", "A large, perfect pearl", "A diving rope", "A type of boat"),
            new QuizQuestion("mandoos", "What was kept in a mandoos?", "Precious things like jewellery and perfume", "Drinking water", "Fishing nets"),
            new QuizQuestion("barjeel", "What did a barjeel do?", "Cooled a house with the breeze", "Stored grain", "Guided ships at night"),
            new QuizQuestion("ghais",''')])

patch("Core/StoryLines.cs", [
    ('            ["moments_all"] = "You have lived a diver\'s day. Now, to my chest.",',
     '''            ["moments_all"] = "You have lived a diver's day. Now, to my chest.",

            // World-building moments
            ["gahwa_offer"] = "Welcome to my majlis. Pour yourself some gahwa: tilt the dallah over a finjan.",
            ["gahwa_poured"] = "Gahwa! When you have had enough, shake the cup gently. That is how we say thank you.",
            ["dugong_seen"] = "Look, a bagarat al-bahr, a dugong! They graze on the seagrass, just as they did in my day.",
            ["pearl_loose"] = "A loose pearl! My crew dropped a few on the beds. Five are hidden around here.",
            ["pearls_all"] = "All five! The finest pearls were called dana. One dana could change a diver's life.",'''),
    ('            ["ar_yamal"] = "\\"Ya mal, ya mal...\\"  (The refrain of the pearl divers\' sea songs.)",',
     '''            ["ar_yamal"] = "\\"Ya mal, ya mal...\\"  (The refrain of the pearl divers' sea songs.)",
            ["ar_tafaddal"] = "\\"Tafaddal!\\"  (Please, help yourself!)",
            ["ar_subhanallah"] = "\\"Subhan Allah!\\"  (Glory be to God: said in wonder.)",'''),
    ('            {"ar_yamal", "يا مال، يا مال..."},',
     '''            {"ar_yamal", "يا مال، يا مال..."},
            {"ar_tafaddal", "تفضّل!"},
            {"ar_subhanallah", "سبحان الله!"},'''),
    ('            "drum_song" => "ar_yamal",',
     '''            "drum_song" => "ar_yamal",
            "gahwa_offer" => "ar_tafaddal",
            "dugong_seen" => "ar_subhanallah",'''),
])
print("content patched")
