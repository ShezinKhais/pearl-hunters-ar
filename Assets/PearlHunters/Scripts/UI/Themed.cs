using UnityEngine;
using UnityEngine.UI;

namespace PearlHunters.UI
{
    /// <summary>Recolours a Graphic when the theme changes.</summary>
    public class Themed : MonoBehaviour
    {
        public ThemeRole role;
        Graphic graphic;

        public static T Apply<T>(T g, ThemeRole role) where T : Graphic
        {
            var t = g.gameObject.GetComponent<Themed>();
            if (t == null) t = g.gameObject.AddComponent<Themed>();
            t.role = role;
            t.graphic = g;
            t.Refresh();
            return g;
        }

        void Awake() { if (graphic == null) graphic = GetComponent<Graphic>(); }
        void OnEnable() { UITheme.Changed += Refresh; Refresh(); }
        void OnDisable() => UITheme.Changed -= Refresh;

        public void Refresh()
        {
            if (graphic == null) graphic = GetComponent<Graphic>();
            if (graphic != null) graphic.color = UITheme.Get(role);
        }
    }
}
