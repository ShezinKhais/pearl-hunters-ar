using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PearlHunters.UI
{
    public enum ThemeRole
    {
        PanelBackground,
        PanelBorder,
        Title,
        Body,
        Muted,
        PrimaryButton,
        PrimaryButtonText,
        SecondaryButton,
        SecondaryButtonText,
        Accent,
        Track,
        Fill,
        Danger
    }

    /// <summary>
    /// Two palettes: "Pearl & Sea" (navy panels, gold accents, pearl text) and a high-contrast
    /// palette for low vision (black, white, yellow). Switched live from settings.
    /// </summary>
    public static class UITheme
    {
        public static event Action Changed;
        public static bool HighContrast { get; private set; }

        public static void SetHighContrast(bool on)
        {
            if (HighContrast == on) return;
            HighContrast = on;
            Changed?.Invoke();
        }

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }

        public static Color Get(ThemeRole r)
        {
            if (HighContrast)
            {
                return r switch
                {
                    ThemeRole.PanelBackground => Hex("#000000F5"),
                    ThemeRole.PanelBorder => Hex("#FFFFFF"),
                    ThemeRole.Title => Hex("#FFD400"),
                    ThemeRole.Body => Hex("#FFFFFF"),
                    ThemeRole.Muted => Hex("#E6E6E6"),
                    ThemeRole.PrimaryButton => Hex("#FFD400"),
                    ThemeRole.PrimaryButtonText => Hex("#000000"),
                    ThemeRole.SecondaryButton => Hex("#1A1A1A"),
                    ThemeRole.SecondaryButtonText => Hex("#FFFFFF"),
                    ThemeRole.Accent => Hex("#00E5FF"),
                    ThemeRole.Track => Hex("#444444"),
                    ThemeRole.Fill => Hex("#FFD400"),
                    ThemeRole.Danger => Hex("#FF4D4D"),
                    _ => Color.white
                };
            }
            return r switch
            {
                ThemeRole.PanelBackground => Hex("#0B2233FA"),   // near-opaque: post-processing made the old one read see-through and brown
                ThemeRole.PanelBorder => Hex("#D9A441CC"),
                ThemeRole.Title => Hex("#F2D18B"),
                ThemeRole.Body => Hex("#F4EEDC"),
                ThemeRole.Muted => Hex("#9FB4BF"),
                ThemeRole.PrimaryButton => Hex("#D9A441"),
                ThemeRole.PrimaryButtonText => Hex("#10202B"),
                ThemeRole.SecondaryButton => Hex("#173447E6"),
                ThemeRole.SecondaryButtonText => Hex("#F4EEDC"),
                ThemeRole.Accent => Hex("#4FC3B8"),
                ThemeRole.Track => Hex("#21384A"),
                ThemeRole.Fill => Hex("#4FC3B8"),
                ThemeRole.Danger => Hex("#E0675A"),
                _ => Color.white
            };
        }
    }
}
