using System;
using UnityEngine;

namespace Echoes.UI
{
    // A full-screen overlay with a heading and a menu (temporary look until the style pass). Used for the
    // pause menu and the "end of demo" screen. Hidden until Show().
    public sealed class OverlayScreen : MonoBehaviour
    {
        public MenuView Menu { get; private set; }
        public bool IsShown => gameObject.activeSelf;

        public static OverlayScreen Create(Transform parent, string name, string heading, Color background, int sortingOrder)
        {
            var canvas = UIFactory.CreateCanvas(name, sortingOrder, parent);
            var screen = canvas.gameObject.AddComponent<OverlayScreen>();
            UIFactory.CreatePanel("Background", canvas.transform, background);

            var title = UIFactory.CreateText("Heading", canvas.transform, heading, 56, TextAnchor.MiddleCenter);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1000f, 80f));

            screen.Menu = MenuView.Create(canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), 360f);
            screen.Menu.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            canvas.gameObject.SetActive(false);
            return screen;
        }

        public MenuEntry Add(string label, Action onSubmit) => Menu.Add(label, onSubmit);

        public void Show()
        {
            UIFactory.EnsureEventSystem();
            gameObject.SetActive(true);
            Menu.SelectFirst();
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
