using TMPro;
using UnityEngine;

namespace PearlHunters.UI
{
    /// <summary>Small always-on label above the wrist slots: objective, treasures found and time.</summary>
    public class WristHud : MonoBehaviour
    {
        TextMeshProUGUI label;
        float next;

        void Start()
        {
            var canvas = UIFactory.WorldCanvas("WristHud", transform, new Vector2(360, 120));
            canvas.transform.localPosition = new Vector3(0f, 0.035f, 0f);
            canvas.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            canvas.transform.localScale = Vector3.one * 0.0005f;
            var bg = UIFactory.Panel(canvas.transform, new Vector2(360, 120), ThemeRole.PanelBackground, false);
            UIFactory.Stretch((RectTransform)bg.transform);
            label = UIFactory.Label(canvas.transform, "", 26, ThemeRole.Body);
            UIFactory.Stretch(label.rectTransform, 8);
        }

        public static string Objective(GameState s, int clues, bool combined) => s switch
        {
            GameState.Scan => "Scan the floor",
            GameState.Riddle => "Listen to the guide",
            GameState.Hunt when clues < 3 => $"Find the treasures {clues}/3",
            GameState.Hunt when !combined => "Join the shell and map",
            GameState.Puzzle => "Order the pearling season",
            GameState.PortalOpen => "Walk into the portal",
            GameState.Departure => "Go out of the door to the boat",
            GameState.Voyage => JourneyDirector.VoyageObjective,
            GameState.Underwater => $"Find the pearl chest\n<size=20>Moments {Environment.MomentTracker.Count}/{Environment.MomentTracker.Total}  -  Pearls {Environment.LoosePearl.Collected}/{Environment.LoosePearl.Total}</size>",
            GameState.Chest => "The pearl is yours!",
            GameState.Ascent => "Back to the rope: tug it twice",
            GameState.Homecoming => "Sailing home",
            _ => ""
        };

        void Update()
        {
            if (label == null || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.25f;
            var gm = GameManager.Instance;
            if (gm == null) return;
            string obj = Objective(gm.State, gm.CluesFound, gm.PearlMapMade);
            bool show = !string.IsNullOrEmpty(obj);
            label.transform.parent.gameObject.SetActive(show);
            if (show) label.text = $"<b>{obj}</b>\n<size=22>{ScoreCalculator.FormatTime(gm.ElapsedSeconds)}  -  hints {gm.HintsUsed}</size>";
        }
    }
}
