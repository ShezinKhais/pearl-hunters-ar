using System.Collections.Generic;
using System.Linq;

namespace PearlHunters
{
    public readonly struct QuizQuestion
    {
        public readonly string factId;
        public readonly string question;
        public readonly string[] options;   // options[0] is always the correct answer; shuffle for display

        public QuizQuestion(string factId, string question, params string[] options)
        {
            this.factId = factId;
            this.question = question;
            this.options = options;
        }
    }

    /// <summary>
    /// The Pearl Quiz offered after the hunt: three questions drawn from facts the player met this run,
    /// so the experience ends by checking what was learned (GDD objective: teach heritage facts).
    /// </summary>
    public static class HeritageQuiz
    {
        public const int QuestionsPerRound = 3;

        public static readonly IReadOnlyList<QuizQuestion> All = new List<QuizQuestion>
        {
            new QuizQuestion("fattam", "What was the fattam used for?", "Pinching the nose shut", "Opening oysters", "Weighing pearls"),
            new QuizQuestion("hajar", "Why did a diver hold the hajar stone?", "To sink quickly to the seabed", "To crack oysters open", "To anchor the dhow"),
            new QuizQuestion("seib", "Who pulled the diver back to the surface?", "The seib", "The nakhuda", "The nahham"),
            new QuizQuestion("nahham", "What was the nahham's job?", "Leading the crew's work songs", "Steering the dhow", "Selling the pearls"),
            new QuizQuestion("dayeen", "Where did a diver put the oysters he gathered?", "In the dayeen, a net basket", "In a wooden chest", "In his pockets"),
            new QuizQuestion("dhow", "How long did the great diving season last?", "About four months", "About one week", "The whole year"),
            new QuizQuestion("oyster", "How common were pearls inside oysters?", "Only a small share", "Almost all of them", "Exactly half"),
            new QuizQuestion("tawawish", "Who were the tawawish?", "Pearl merchants", "Pearl divers", "Boat builders"),
            new QuizQuestion("marawah", "How old is the pearl found on Marawah Island?", "About 8,000 years", "About 80 years", "About 800 years"),
            new QuizQuestion("decline", "What ended the natural pearl trade in the 1930s?", "Cultured pearls and a global depression", "The oysters disappeared", "Diving was banned"),
            new QuizQuestion("qafal", "What was Al-Qafal?", "The fleet's homecoming", "A kind of dhow", "A diving tool"),
            new QuizQuestion("shamal", "What is the shamal?", "A strong north-westerly wind", "A grade of pearl", "A fishing net"),
            new QuizQuestion("nakhuda", "Who was the nakhuda?", "The captain", "The cook", "The merchant"),
            new QuizQuestion("salaf", "How were many divers supported before a season?", "With advances repaid from the catch", "With a fixed monthly salary", "They were never paid"),
            new QuizQuestion("yamal", "Which refrain was sung in the pearl divers' sea songs?", "\"Ya mal\"", "\"Ya salam\"", "\"Ya habibi\""),
            new QuizQuestion("gahwa", "What is gahwa poured from?", "A dallah", "A jahla", "A mabkhara"),
            new QuizQuestion("dugong", "What do dugongs eat?", "Seagrass", "Oysters", "Small fish"),
            new QuizQuestion("dana", "What was a dana?", "A large, perfect pearl", "A diving rope", "A type of boat"),
            new QuizQuestion("mandoos", "What was kept in a mandoos?", "Precious things like jewellery and perfume", "Drinking water", "Fishing nets"),
            new QuizQuestion("barjeel", "What did a barjeel do?", "Cooled a house with the breeze", "Stored grain", "Guided ships at night"),
            new QuizQuestion("ghais", "What was a ghais?", "A pearl diver", "A sail", "A pearl market"),
        };

        /// <summary>Picks questions, preferring facts the player unlocked this run, without repeats.</summary>
        public static List<QuizQuestion> PickRound(IEnumerable<string> preferredFacts, int seed, int count = QuestionsPerRound)
        {
            var rng = new System.Random(seed);
            var preferred = new HashSet<string>(preferredFacts ?? Enumerable.Empty<string>());
            var first = All.Where(q => preferred.Contains(q.factId)).OrderBy(_ => rng.Next()).ToList();
            var rest = All.Where(q => !preferred.Contains(q.factId)).OrderBy(_ => rng.Next()).ToList();
            return first.Concat(rest).Take(count).ToList();
        }

        /// <summary>Display order for a question's options; returns the index where the correct answer lands.</summary>
        public static int[] ShuffleOptions(QuizQuestion q, int seed, out int correctIndex)
        {
            var rng = new System.Random(seed);
            var order = Enumerable.Range(0, q.options.Length).OrderBy(_ => rng.Next()).ToArray();
            correctIndex = System.Array.IndexOf(order, 0);
            return order;
        }

        public static string Rank(int correct) => correct switch
        {
            3 => "Heritage Scholar",
            2 => "Seasoned Diver",
            1 => "Apprentice Diver",
            _ => "New Deckhand"
        };
    }
}
