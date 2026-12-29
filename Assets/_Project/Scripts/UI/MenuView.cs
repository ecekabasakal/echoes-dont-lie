using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Echoes.UI
{
    // A vertical keyboard/gamepad menu, styled like the title concept: entries 44 px tall, 4 px apart, labels in
    // the heading font, 16 px left padding; the selected entry is drawn inverted (white box, text in the live
    // background color). Disabled entries are dimmed and skipped by navigation. Up/down/submit/cancel come from
    // the Input System UI module; no mouse needed (a click on an entry also chooses it). Cancel (Esc) calls
    // Cancelled, if set. The menu opens on its default entry (SetDefault), else on its first usable one.
    public sealed class MenuView : MonoBehaviour
    {
        public const float ItemHeight = 44f;
        public const float ItemGap = 4f;
        public const int FontSize = 24;     // Silkscreen, multiple of 8
        public const int NoteFontSize = 25; // VT323 grid

        readonly List<MenuEntry> items = new List<MenuEntry>();
        RectTransform list;
        float width;
        MenuEntry preferred;

        public IReadOnlyList<MenuEntry> Items => items;

        public Action Cancelled { get; set; }

        public void SetDefault(MenuEntry entry) => preferred = entry;

        internal void Cancel() => Cancelled?.Invoke();

        public static MenuView Create(Transform parent, Vector2 anchor, Vector2 offset, float itemWidth)
        {
            var rt = UIFactory.CreateRect("Menu", parent);
            UIFactory.Place(rt, anchor, offset, new Vector2(itemWidth, 0f));
            var view = rt.gameObject.AddComponent<MenuView>();
            view.list = rt;
            view.width = itemWidth;
            return view;
        }

        public MenuEntry Add(string label, Action onSubmit, string note = null, bool interactable = true)
        {
            var rt = UIFactory.CreateRect("Item " + label, list);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, -items.Count * (ItemHeight + ItemGap));
            rt.sizeDelta = new Vector2(width, ItemHeight);
            list.sizeDelta = new Vector2(width, (items.Count + 1) * (ItemHeight + ItemGap) - ItemGap);

            var bg = rt.gameObject.AddComponent<Image>();
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = bg;
            button.interactable = interactable;
            button.onClick.AddListener(() =>
            {
                Echoes.Audio.GameSfx.PlayUi(Echoes.Audio.SfxSound.UiConfirm);
                onSubmit?.Invoke();
            });

            var labelText = UIFactory.CreateText("Label", rt, label, FontSize, TextAnchor.MiddleLeft, UIFactory.HeadingFont);
            UIFactory.Stretch(labelText.rectTransform);
            labelText.rectTransform.offsetMin = new Vector2(16f, 0f);

            Text noteText = null;
            if (!string.IsNullOrEmpty(note))
            {
                noteText = UIFactory.CreateText("Note", rt, note, NoteFontSize, TextAnchor.MiddleRight, UIFactory.BodyFont);
                UIFactory.Stretch(noteText.rectTransform);
                noteText.rectTransform.offsetMax = new Vector2(-16f, 0f);
            }

            var item = rt.gameObject.AddComponent<MenuEntry>();
            item.Init(this, button, bg, labelText, noteText);
            items.Add(item);
            RebuildNavigation();
            return item;
        }

        public void RebuildNavigation()
        {
            MenuEntry prev = null;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (!it.gameObject.activeSelf || !it.Button.interactable) continue;
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                if (prev != null)
                {
                    nav.selectOnUp = prev.Button;
                    var prevNav = prev.Button.navigation;
                    prevNav.selectOnDown = it.Button;
                    prev.Button.navigation = prevNav;
                }
                it.Button.navigation = nav;
                prev = it;
            }
        }

        // The default entry if usable, else the first usable one.
        public void SelectFirst()
        {
            if (Usable(preferred)) { Select(preferred); return; }
            foreach (var it in items)
                if (Usable(it)) { Select(it); return; }
        }

        public void Select(MenuEntry entry)
        {
            var es = EventSystem.current;
            if (es == null || !Usable(entry)) return;
            es.SetSelectedGameObject(null);
            es.SetSelectedGameObject(entry.gameObject);
        }

        static bool Usable(MenuEntry it) => it != null && it.gameObject.activeInHierarchy && it.Button.interactable;

        void OnEnable() => SelectFirst();

        // Keeps keyboard/gamepad navigation alive if the selection is lost (e.g. a stray mouse click).
        void Update()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var selected = es.currentSelectedGameObject;
            if (selected == null || !selected.activeInHierarchy || selected.GetComponent<MenuEntry>() == null) SelectFirst();
        }
    }
}
