using System;
using UnityEngine;

namespace Echoes.UI
{
    // A full-screen overlay with a heading, an optional note line under it, and a menu (Style E fonts and menu;
    // no concept screen for it). Used for the pause menu and the "end of demo" screen. Hidden until Show().
    public sealed class OverlayScreen : MonoBehaviour
    {
        UnityEngine.UI.Text note;

        public MenuView Menu { get; private set; }
        public bool IsShown => gameObject.activeSelf;
        public string NoteText => note.text;
        public bool NoteVisible => note.gameObject.activeSelf;

        public static OverlayScreen Create(Transform parent, string name, string heading, Color background, int sortingOrder)
        {
            var canvas = UIFactory.CreateCanvas(name, sortingOrder, parent);
            var screen = canvas.gameObject.AddComponent<OverlayScreen>();
            UIFactory.CreatePanel("Background", canvas.transform, background);
            var frame = UIFactory.CreateFrame(canvas.transform);

            var title = UIFactory.CreateText("Heading", frame, heading, 56, TextAnchor.MiddleCenter, UIFactory.HeadingFont);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1000f, 80f));

            screen.note = UIFactory.CreateText("Note", frame, "", 25, TextAnchor.MiddleCenter);
            UIFactory.Place(screen.note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1000f, 40f));
            screen.note.gameObject.SetActive(false);

            screen.Menu = MenuView.Create(frame, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), 360f);
            screen.Menu.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            canvas.gameObject.SetActive(false);
            return screen;
        }

        // Text between the heading and the menu; null or empty hides it.
        public void SetNote(string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            note.text = show ? text : "";
            note.gameObject.SetActive(show);
        }

        // Moves the note and the menu's top to these frame pixels from the top (centred as before), for a screen
        // with more above them (the challenge summary).
        public void PlaceNoteAndMenu(float noteTop, float menuTop)
        {
            var size = note.rectTransform.sizeDelta;
            UIFactory.PlaceTopLeft(note.rectTransform, (UIFactory.ReferenceWidth - size.x) * 0.5f, noteTop, size.x, size.y);
            var menu = (RectTransform)Menu.transform;
            menu.anchorMin = menu.anchorMax = menu.pivot = new Vector2(0.5f, 1f);
            menu.anchoredPosition = new Vector2(0f, -menuTop);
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
