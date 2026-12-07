using System.Collections.Generic;

namespace PearlHunters
{
    /// <summary>One act of the story, shown as a title card when it begins.</summary>
    public readonly struct StoryChapter
    {
        public readonly int number;
        public readonly string title;
        public readonly string arabic;
        public readonly string tagline;

        public StoryChapter(int number, string title, string arabic, string tagline)
        {
            this.number = number;
            this.title = title;
            this.arabic = arabic;
            this.tagline = tagline;
        }

        public string Label => number == 0 ? "PROLOGUE" : number >= StoryLines.EpilogueNumber ? "EPILOGUE" : $"CHAPTER {number}";
    }

    /// <summary>
    /// "The Moon of Bu Saeed": the full script. Bu Saeed, a pearl diver from the last great seasons,
    /// lost the finest pearl of his life, Al-Qamar (the Moon), when a shamal storm sank his dhow on the
    /// way home. The player follows his crew's clues, learns their way of life, dives to the wreck and
    /// brings the pearl home, completing the Qafal (homecoming) he never had.
    /// Each line id is also a voice-clip name in Resources/PearlHunters/Voice.
    /// Bu Saeed, Bu Rashid, Mariam and the pearl Al-Qamar are fictional; every practice, tool and
    /// term they mention is real and is explained in the heritage gallery.
    /// </summary>
    public static class StoryLines
    {
        public const string Speaker = "Bu Saeed, the pearl diver";
        public const int EpilogueNumber = 7;

        public static readonly IReadOnlyList<StoryChapter> Chapters = new List<StoryChapter>
        {
            new StoryChapter(0, "The Moon of Bu Saeed", "Qamar Bu Saeed", "A diver's last season, and a pearl the sea never gave back"),
            new StoryChapter(1, "The Captain's Map", "Kharitat al-Nakhuda", "How a crew found the oyster beds"),
            new StoryChapter(2, "House of the Pearl", "Bayt al-Lulu", "What lay inside the shells"),
            new StoryChapter(3, "The Merchant's Key", "Miftah al-Tawwash", "Debt, trade and the value of a pearl"),
            new StoryChapter(4, "The Great Season", "Al-Ghaws al-Kabir", "Four months at sea, every summer"),
            new StoryChapter(5, "The Departure", "Al-Dasha", "Out of the door and down to the sea"),
            new StoryChapter(6, "Beneath the Waves", "Taht al-Mawj", "The pearl beds and the wreck"),
            new StoryChapter(7, "The Homecoming", "Al-Qafal", "Bringing the Moon home"),
        };

        static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            // Scan
            ["scan"] = "Look around slowly, so the sea can find your floor.",

            // Prologue
            ["prologue_1"] = "I dived these waters long before towers rose from the sand.",   // greeting and name are in ar_marhaba
            ["prologue_2"] = "In my last great season I found the finest pearl of my life. My crew named her Al-Qamar. The Moon.",
            ["prologue_3"] = "On the voyage home, a shamal storm took our dhow. Al-Qamar sank in her chest, and my daughter Mariam waited on the shore for a homecoming that never came.",
            ["prologue_4"] = "The sea has scattered my crew's three treasures into your room. Find them, and help me bring the Moon home.",

            // Chapter 1: map
            ["riddle_map"] = "First riddle. I showed our captain the way to the oyster beds, yet I am only torn paper. Come very close and you will hear my chime.",
            ["found_map"] = "The captain's map! Our nakhuda, Bu Rashid, read the stars and the colour of the water like you read a book. Press the trigger to unfold it.",

            // Chapter 2: shell
            ["riddle_shell"] = "Next riddle. Rough as rock outside, moonlight within. I am the house of the pearl.",
            ["found_shell"] = "An oyster shell. Each morning we opened hundreds on deck, and most were empty. Touch it to the map and press the trigger to join them.",

            // Chapter 3: key
            ["riddle_key"] = "Last riddle. I lock away what the sea gives. The merchant waits for me, and so does the chest.",
            ["found_key"] = "My key! Before each season the merchants gave us advances to feed our families. Only the pearls could pay them back.",
            ["store_tip"] = "Place the key on your left wrist to keep it safe. You will need it beneath the waves.",

            ["combined"] = "The Pearl Map is whole again. See the golden mark? That is where my dhow rests.",
            ["need_combine"] = "Bring the shell to the map and press the trigger to join them.",
            ["hunt_tip"] = "Feel your hands, young diver. They tremble when a treasure is near.",

            // Chapter 4: puzzle
            ["puzzle"] = "Before the sea opens, show me you know our life. Put the pearling season in order, from the shore to the market.",
            ["puzzle_wrong"] = "Not quite. Think of a season at sea. What must happen before anyone can dive?",
            ["puzzle_hint"] = "First we prepare the dhow, then we dive, then we open the oysters, and last we trade the pearls.",
            ["puzzle_right"] = "Yes! That was our life, every summer for four long months. The sea remembers you. Walk into the portal.",
            ["puzzle_right_door"] = "Yes! That was our life, every summer for four long months. Now the door is open. Come, my boat waits at the jetty.",
            ["door_hint"] = "The door beside the window is open. Go down the steps to the sand, and follow the jetty out to my boat.",

            // Chapter 5: the departure and the voyage
            ["at_jetty"] = "There she is, a sambuk. Teak from India, nailed and caulked tight. See the white below her waterline? Lime and shark oil, to keep the worms out. Step aboard at the plank.",
            ["cast_off"] = "Welcome aboard. Bu Rashid gives the word, the crew pulls the anchor, and we sail.",
            ["sail_1"] = "We called the day the fleet sailed al-dasha. Our wives and children lined the shore, and the drums beat until our sails were out of sight.",
            ["sail_2"] = "Every man had his place. The nakhuda, our captain. Divers like me, the ghawasa. The seib who pulled us up. The nahham who sang. And the boys, learning the trade.",
            ["sail_3"] = "Bu Rashid found the oyster banks, the hayrat, by the stars, the colour of the water, and the mud on a weighted line.",
            ["arrive_bank"] = "We are over the hayr. Drop the anchor! Now, dress like a ghais. Your gear is on the mat by the rollers.",
            ["gear_fattam"] = "The fattam, cut from turtle shell. Bring it to your nose. It pinches, but the sea stays out.",
            ["gear_khabat"] = "Khabat, leather sleeves for your fingers. Bring them to your other hand. Oyster shells are sharp as knives.",
            ["gear_dayeen"] = "The dayeen, your basket of rope. Hang it at your chest to carry the oysters you gather.",
            ["gear_ready"] = "Ready, ghais. Now take hold of the stone on its rope, the hajar. Its weight carries you down fast.",
            ["descend"] = "One deep breath. Down we go!",
            ["gear_wait"] = "First the fattam, the khabat and the dayeen. A ghais never dives half dressed.",

            // Ascent and homecoming
            ["ascent_tip"] = "Now back to the rope, young diver. Two tugs, and my seib will haul us up.",
            ["surfaced"] = "Breathe! The Moon is safe in the chest at your feet. Raise the sail, we are going home.",
            ["home_shore"] = "Look at the shore. The lamps are lit in Mariam's house. For her, and for me, the Moon is home at last.",
            ["portal_seated"] = "If you are seated, point at the portal and press the trigger to step through.",

            // Chapter 5: underwater
            ["underwater"] = "Welcome to the pearl beds. We came down here on one breath. You may breathe as you like. Push your thumbstick forward to swim to the glowing rings.",
            ["wreck"] = "There she is, my sambuk. Point at the diver's tools around her to hear their stories.",
            ["wreck_memory"] = "While we hauled the ropes, our nahham sang. His voice was the heartbeat of the boat.",
            ["chest"] = "My chest. Touch the key to its lock, young diver.",

            // Epilogue
            ["chest_open"] = "Al-Qamar! After all these years, she shines again.",
            ["epilogue_1"] = "When the fleet came home, the whole town ran to the shore singing. We called it Al-Qafal, the homecoming.",
            ["epilogue_2"] = "Soon after, cultured pearls ended our trade. But our boats, our songs and our courage live on, now in you. Take the Moon home.",

            // Hints and system lines
            ["hint_map"] = "The map piece is torn paper, the colour of sand. Move your hands slowly, and listen closely for its chime.",
            ["hint_shell"] = "The shell is rough and grey, like a stone. Let your hands guide you.",
            ["hint_key"] = "The key is small and made of brass. Follow the trembling.",
            ["hint_generic"] = "Search slowly. Your hands tremble near a treasure, and up close you will hear its chime.",
            ["boundary"] = "Careful, diver. Stay inside your play space.",
            ["paused"] = "Rest a moment. The sea will wait for you.",

            // Underwater heritage moments
            ["moments_intro"] = "Down here, every tool has a story. Look for the golden glow, and try them yourself.",
            ["rope_tug"] = "Two tugs on the rope, and my seib on deck hauled me up like a fish! We trusted our pullers with our lives.",
            ["fattam_on"] = "Now you wear the fattam. Hold your breath, like a ghais. We stayed down a minute or more, many times a day.",
            ["fattam_off"] = "Breathe, diver! Now you know why we called the sea a hard master.",
            ["oyster_empty"] = "Empty. Most of them were. Try another. Patience is a diver's first tool.",
            ["oyster_pearl"] = "A pearl! Small, but real. Imagine a whole morning of shells for one of these.",
            ["drum_song"] = "That is the nahma! The nahham sang, the crew answered, and every rope moved as one.",
            ["moments_all"] = "You have lived a diver's day. Now, to my chest.",

            // World-building moments
            ["gahwa_offer"] = "Welcome to my majlis. Pour yourself some gahwa: tilt the dallah over a finjan.",
            ["gahwa_poured"] = "Gahwa! When you have had enough, shake the cup gently. That is how we say thank you.",
            ["gahwa_drink"] = "Small sips. Our gahwa is light and bitter, with cardamom and a little saffron. The host keeps pouring until you shake the cup.",
            ["gahwa_enough"] = "You shook the cup. Now every host in the Gulf knows you have had enough, and that you are grateful.",
            ["gahwa_given"] = "For me? A guest who serves the host. You have a generous heart, like my Mariam.",
            ["gahwa_given_again"] = "Another? You will make an old diver lazy. Thank you, my friend.",
            ["mandoos_open"] = "My wife's mandoos. Her gold, her attar, her best clothes, and every letter I sent her from the sea. A family's whole treasure fits in one chest.",
            // said before Bu Saeed picks up a line he was interrupted in (Narrator.Aside)
            ["resume_1"] = "As I was saying...",
            ["resume_2"] = "Now, where was I? Ah, yes.",
            ["dugong_seen"] = "Look, a bagarat al-bahr, a dugong! They graze on the seagrass, just as they did in my day.",
            ["pearl_loose"] = "A loose pearl! My crew dropped a few on the beds. Five are hidden around here.",
            ["pearls_all"] = "All five! The finest pearls were called dana. One dana could change a diver's life.",

            // Emirati Arabic phrases (spoken by the Arabic voice; the subtitle shows transliteration and meaning)
            ["ar_marhaba"] = "\"Marhaba al-sa', ya al-ghawwas! Ana Bu Saeed, ghais.\"  (A warm welcome, diver! I am Bu Saeed, a pearl diver.)",
            ["ar_shoof"] = "\"Shoof! Shoof!\"  (Look! Look!)",
            ["ar_zain"] = "\"Zain, zain!\"  (Good, good!)",
            ["ar_yizak"] = "\"Yizak Allah khair.\"  (God reward you: an Emirati thank-you.)",
            ["ar_tawakalna"] = "\"Tawakkalna 'ala Allah.\"  (We put our trust in God, as the boats set out.)",
            ["ar_yalla"] = "\"Yalla!\"  (Come on! The seib hauls.)",
            ["ar_mashallah"] = "\"Masha'Allah!\"  (What wonder God has willed!)",
            ["ar_salama"] = "\"Al-hamdulillah 'ala al-salama.\"  (Thank God you are home safe: the homecoming greeting.)",
            ["ar_yamal"] = "\"Ya mal, ya mal...\"  (The refrain of the pearl divers' sea songs.)",
            ["ar_tafaddal"] = "\"Tafaddal!\"  (Please, help yourself!)",
            ["ar_subhanallah"] = "\"Subhan Allah!\"  (Glory be to God: said in wonder.)",
            ["ar_bilhana"] = "\"Bil-hana wa al-shifa!\"  (To your health and wellbeing!)",
        };

        /// <summary>Arabic script for the ar_* lines; voiced by Tools/make_voices_mixed.py with the same speaker as the English lines.</summary>
        public static readonly IReadOnlyDictionary<string, string> ArabicScript = new Dictionary<string, string>
        {
            {"ar_marhaba", "مَرْحَبَا السَّاعْ، يَا الغَوَّاصْ! أَنَا بُو سَعِيدْ، غَيْصْ."},
            {"ar_shoof", "شُوفْ! شُوفْ!"},
            {"ar_zain", "زَيْنْ، زَيْنْ!"},
            {"ar_yizak", "يِزَاكْ اللهْ خَيْرْ."},
            {"ar_tawakalna", "تَوَكَّلْنَا عَلَى اللهْ."},
            {"ar_yalla", "يَلَّا!"},
            {"ar_mashallah", "مَا شَاءَ اللهْ!"},
            {"ar_salama", "الحَمْدُ لِلَّهْ عَلَى السَّلَامَة."},
            {"ar_yamal", "يَا مَالْ، يَا مَالْ..."},
            {"ar_tafaddal", "تْفَضَّلْ!"},
            {"ar_subhanallah", "سُبْحَانَ اللهْ!"},
            {"ar_bilhana", "بِالهَنَا وَالشِّفَا!"},
        };

        /// <summary>The Arabic phrase Bu Saeed says just before an English line (code-switching, as Emirati elders do).</summary>
        public static string ArabicPrelude(string id) => id switch
        {
            "prologue_1" => "ar_marhaba",
            "found_map" => "ar_shoof",
            "found_key" => "ar_zain",
            "puzzle_right" => "ar_yizak",
            "cast_off" => "ar_tawakalna",
            "puzzle_right_door" => "ar_yizak",
            "rope_tug" => "ar_yalla",
            "chest_open" => "ar_mashallah",
            "epilogue_1" => "ar_salama",
            "drum_song" => "ar_yamal",
            "gahwa_offer" => "ar_tafaddal",
            "dugong_seen" => "ar_subhanallah",
            "gahwa_drink" => "ar_bilhana",
            "gahwa_given" => "ar_yizak",
            _ => null
        };

        public static bool IsArabic(string id) => id != null && id.StartsWith("ar_");

        public static string Get(string id) => Lines.TryGetValue(id, out var s) ? s : id;
        public static bool Has(string id) => Lines.ContainsKey(id);
        public static IEnumerable<string> AllIds => Lines.Keys;

        public static StoryChapter Chapter(int n) => Chapters[UnityEngine.Mathf.Clamp(n, 0, Chapters.Count - 1)];

        public static string HintFor(ClueType t) => t switch
        {
            ClueType.MapPiece => "hint_map",
            ClueType.Shell => "hint_shell",
            ClueType.Key => "hint_key",
            _ => "hint_generic"
        };

        public static string FoundLine(ClueType t) => t switch
        {
            ClueType.MapPiece => "found_map",
            ClueType.Shell => "found_shell",
            ClueType.Key => "found_key",
            ClueType.PearlMap => "combined",
            _ => null
        };

        /// <summary>Chapter that a clue's riddle belongs to.</summary>
        public static int ChapterFor(ClueType t) => t switch
        {
            ClueType.MapPiece => 1,
            ClueType.Shell => 2,
            ClueType.Key => 3,
            _ => 1
        };

        /// <summary>Facts unlocked when a story line finishes (the story teaches, the gallery remembers).</summary>
        public static string FactForLine(string id) => id switch
        {
            "prologue_1" => "ghais",
            "prologue_3" => "shamal",
            "found_map" => "nakhuda",
            "found_key" => "salaf",
            "wreck_memory" => "nahham",
            "epilogue_1" => "qafal",
            "epilogue_2" => "decline",
            "drum_song" => "yamal",
            "at_jetty" => "noura",
            "cast_off" => "dhow",
            "sail_1" => "dasha",
            "sail_2" => "seib",
            "gear_fattam" => "fattam",
            "gear_khabat" => "khabat",
            "gear_dayeen" => "dayeen",
            "gear_ready" => "hajar",
            _ => null
        };
    }
}
