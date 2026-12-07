using System.Collections.Generic;

namespace PearlHunters
{
    /// <summary>The single source of truth for where the player is in the story.</summary>
    public enum GameState
    {
        Boot,
        Menu,
        Tutorial,
        Scan,
        Riddle,
        Hunt,
        Puzzle,
        PortalOpen,     // passthrough (MR) route: a portal opens in the real room
        Departure,      // virtual-room route: the door opens, walk down to the jetty and board
        Voyage,         // sailing out to the oyster bank, then gearing up on deck
        Underwater,
        Chest,
        Ascent,         // the pearl is found: back to the rope, two tugs
        Homecoming,     // hauled up, the boat sails home (Al-Qafal)
        Results
    }

    public enum ClueType
    {
        MapPiece,
        Shell,
        Key,
        PearlMap
    }

    /// <summary>Pure transition table so the flow can be unit-tested without a scene.</summary>
    public static class GameFlow
    {
        static readonly Dictionary<GameState, GameState[]> Allowed = new Dictionary<GameState, GameState[]>
        {
            { GameState.Boot,       new[] { GameState.Menu } },
            { GameState.Menu,       new[] { GameState.Tutorial, GameState.Scan } },
            { GameState.Tutorial,   new[] { GameState.Scan, GameState.Menu } },
            { GameState.Scan,       new[] { GameState.Riddle, GameState.Hunt, GameState.Puzzle } },
            { GameState.Riddle,     new[] { GameState.Hunt } },
            { GameState.Hunt,       new[] { GameState.Puzzle } },
            { GameState.Puzzle,     new[] { GameState.PortalOpen, GameState.Departure } },
            { GameState.PortalOpen, new[] { GameState.Underwater } },
            { GameState.Departure,  new[] { GameState.Voyage } },
            { GameState.Voyage,     new[] { GameState.Underwater } },
            { GameState.Underwater, new[] { GameState.Chest } },
            { GameState.Chest,      new[] { GameState.Ascent, GameState.Results } },
            { GameState.Ascent,     new[] { GameState.Homecoming } },
            { GameState.Homecoming, new[] { GameState.Results } },
            { GameState.Results,    new[] { GameState.Scan } },
        };

        public static bool CanTransition(GameState from, GameState to)
        {
            if (from == to) return false;
            // Returning to the menu is always allowed (quit from the wrist menu).
            if (to == GameState.Menu && from != GameState.Boot) return true;
            return Allowed.TryGetValue(from, out var next) && System.Array.IndexOf(next, to) >= 0;
        }

        /// <summary>States during which the run timer counts. The walk to the boat, the voyage, the ascent and
        /// the homecoming are story, not challenge, so they do not cost the player time.</summary>
        public static bool IsTimed(GameState s) =>
            (s >= GameState.Riddle && s <= GameState.PortalOpen) || s == GameState.Underwater || s == GameState.Chest;

        /// <summary>States where the player is on the journey outdoors or at sea (not in the room).</summary>
        public static bool IsJourney(GameState s) => s == GameState.Departure || s == GameState.Voyage || s == GameState.Ascent || s == GameState.Homecoming;

        /// <summary>Where a saved run resumes. Anything past the puzzle resumes at the puzzle,
        /// because the portal has to be re-opened in the player's current room.</summary>
        public static GameState ResumePoint(GameState saved)
        {
            if (saved >= GameState.Puzzle) return GameState.Puzzle;
            if (saved >= GameState.Riddle) return GameState.Hunt;
            return GameState.Riddle;
        }
    }
}
