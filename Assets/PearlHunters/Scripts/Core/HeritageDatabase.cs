using System.Collections.Generic;
using System.Linq;

namespace PearlHunters
{
    public readonly struct HeritageFact
    {
        public readonly string id;
        public readonly string title;
        public readonly string arabic;
        public readonly string body;

        public HeritageFact(string id, string title, string arabic, string body)
        {
            this.id = id;
            this.title = title;
            this.arabic = arabic;
            this.body = body;
        }
    }

    /// <summary>Heritage codex. Each fact is unlocked by a specific moment in play and shown in the gallery.</summary>
    public static class HeritageDatabase
    {
        public static readonly IReadOnlyList<HeritageFact> All = new List<HeritageFact>
        {
            new HeritageFact("dhow", "The Pearling Dhow", "Sambuk",
                "Pearling crews sailed wooden dhows such as the sambuk and the jalibut. The great diving season, al-ghaws al-kabir, kept them at sea for about four months, from early summer to autumn."),
            new HeritageFact("nakhuda", "The Captain", "Nakhuda",
                "The nakhuda commanded the boat. He knew the oyster beds (hayrat) of the Gulf by heart and chose where the crew would dive each day."),
            new HeritageFact("oyster", "Opening the Oysters", "Mahar",
                "Oysters were piled on deck and opened the next morning. Only a small share held a pearl, so a single good pearl could decide a whole season."),
            new HeritageFact("fattam", "The Nose Clip", "Fattam",
                "Divers pinched their nose shut with a fattam, a clip carved from turtle shell or bone, so they could stay down longer on one breath."),
            new HeritageFact("hajar", "The Stone Weight", "Hajar",
                "A stone weight called the hajar, tied to a rope, carried the diver quickly down to the oyster beds, often 10 to 20 metres below."),
            new HeritageFact("dayeen", "The Diver's Basket", "Dayeen",
                "Oysters were gathered into the dayeen, a net basket hung around the diver's neck while he worked the seabed."),
            new HeritageFact("seib", "The Puller", "Seib",
                "On deck the seib held the diver's rope. When the diver tugged, the seib hauled him back to the surface as fast as he could."),
            new HeritageFact("ghais", "The Diver", "Ghais",
                "The ghais made dozens of dives a day, each lasting around a minute, resting between dives by holding on to the boat's ropes."),
            new HeritageFact("nahham", "The Ship's Singer", "Nahham",
                "The nahham led the crew's work songs. His singing set the rhythm for rowing and hauling and kept spirits up through long, hard days."),
            new HeritageFact("tawawish", "The Pearl Merchants", "Tawawish",
                "Pearl merchants, the tawawish, graded pearls by size, shape and lustre. Gulf pearls were traded as far as India and Europe."),
            new HeritageFact("marawah", "An Ancient Pearl", "Marawah",
                "A natural pearl found on Marawah Island in Abu Dhabi is around 8,000 years old, one of the oldest pearls ever discovered."),
            new HeritageFact("shamal", "The Shamal Wind", "Shamal",
                "The shamal is a strong north-westerly wind that sweeps across the Gulf. Its sudden storms made pearling dangerous, and some boats never came home."),
            new HeritageFact("salaf", "Advances and Debt", "Salaf",
                "Before a season, captains and merchants often gave divers advances to support their families. Repaying them from the catch could bind a diver to the same boat for years."),
            new HeritageFact("qafal", "The Homecoming", "Al-Qafal",
                "At the end of the season the pearling fleet sailed home together. Families gathered on the shore with songs and celebrations to welcome the crews back."),
            new HeritageFact("yamal", "Songs of the Sea", "Fann al-Bahr",
                "Pearling crews sang sea songs, led by the nahham, with the refrain \"ya mal\". Clapping and drums kept the rhythm as the crew rowed and hauled the ropes."),
            new HeritageFact("gahwa", "Arabic Coffee", "Gahwa",
                "Gahwa is poured from a dallah into small finjan cups and offered to every guest in the majlis. Serving it is recognised by UNESCO as intangible cultural heritage of the UAE."),
            new HeritageFact("dugong", "The Sea Cow", "Bagarat al-Bahr",
                "The waters of the UAE are home to one of the largest dugong populations in the world. These gentle sea cows graze on seagrass meadows."),
            new HeritageFact("dana", "The Finest Pearls", "Dana",
                "The largest, roundest and most lustrous pearls were called dana. A single dana could change a diver's fortune."),
            new HeritageFact("mandoos", "The Treasure Chest", "Mandoos",
                "The mandoos is a wooden chest decorated with brass studs and plates. Emirati families kept their most precious things in it: jewellery, perfume and fine clothes."),
            new HeritageFact("barjeel", "The Wind Tower", "Barjeel",
                "Wind towers, barjeel, caught the breeze above old Gulf houses and funnelled it down into the rooms below, cooling homes long before air conditioning."),
            new HeritageFact("khabat", "Finger Guards", "Khabat",
                "Divers slipped khabat, sleeves of leather, over their fingertips so the razor edges of the oysters and the rocks would not cut their hands."),
            new HeritageFact("dasha", "The Departure", "Al-Dasha",
                "The day the pearling fleet sailed was called al-dasha. Families gathered on the shore, drums beat and the crews sang as the boats rowed out to sea."),
            new HeritageFact("noura", "The White Hull", "Noura",
                "Below the waterline, Gulf dhows were coated with noura, a paste of lime and fish or shark oil. It kept shipworms and weed out of the teak."),
            new HeritageFact("decline", "The End of an Era", "Nihayat al-Ghaws",
                "In the 1930s, cultured pearls and a global depression collapsed the natural pearl trade. Pearling lives on today in festivals, museums and songs."),
        };

        public static int Count => All.Count;

        public static bool TryGet(string id, out HeritageFact fact)
        {
            foreach (var f in All)
            {
                if (f.id == id) { fact = f; return true; }
            }
            fact = default;
            return false;
        }

        /// <summary>Fact unlocked the first time each clue is picked up.</summary>
        public static string FactForClue(ClueType t) => t switch
        {
            ClueType.MapPiece => "nakhuda",
            ClueType.Shell => "oyster",
            ClueType.Key => "tawawish",
            ClueType.PearlMap => "dhow",
            _ => null
        };

        /// <summary>Fact unlocked when the clue is first stored in its wrist socket.</summary>
        public static string FactForSocket(ClueType t) => t switch
        {
            ClueType.MapPiece => "fattam",
            ClueType.Shell => "dayeen",
            ClueType.Key => "hajar",
            _ => null
        };

        /// <summary>Picks a fact for the results screen, preferring one unlocked this run.</summary>
        public static HeritageFact PickResultsFact(IEnumerable<string> unlockedThisRun, int seed)
        {
            var list = unlockedThisRun?.Where(id => TryGet(id, out _)).ToList() ?? new List<string>();
            if (list.Count == 0) list = All.Select(f => f.id).ToList();
            var rng = new System.Random(seed);
            TryGet(list[rng.Next(list.Count)], out var fact);
            return fact;
        }
    }
}
