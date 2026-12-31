using Echoes.Style;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Echoes.UI
{
    // One entry of a MenuView. Selected = inverted (white box, text in the live background color, as the
    // concept's color: {{bg}}); it follows the camera background (cycling on the title, fixed per room in
    // game), updating only when the visible color changes.
    public sealed class MenuEntry : MonoBehaviour, ISelectHandler, IDeselectHandler, ICancelHandler
    {
        MenuView view;
        Image background;
        Text label;
        Text note;
        bool selected;
        Color32 shownInk;

        public Button Button { get; private set; }
        public string Label => label.text;

        internal void Init(MenuView owner, Button button, Image bg, Text labelText, Text noteText)
        {
            view = owner;
            Button = button;
            background = bg;
            label = labelText;
            note = noteText;
            Refresh();
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
            Refresh();
            // Only a move by the player (keyboard / gamepad navigation), not a menu selecting its first entry.
            if (eventData is AxisEventData) Echoes.Audio.GameSfx.PlayUi(Echoes.Audio.SfxSound.UiMove);
        }

        // Esc / gamepad B while this entry is selected: the menu's Cancelled (MenuView).
        public void OnCancel(BaseEventData eventData) => view.Cancel();

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
            Refresh();
        }

        void OnDisable()
        {
            selected = false;
            Refresh();
        }

        void Refresh()
        {
            if (background == null) return;
            bool on = IsInverted;
            shownInk = BackgroundCycler.Current;
            background.color = on ? UIFactory.TextColor : Color.clear;
            label.color = on ? (Color)shownInk : Button.interactable ? UIFactory.TextColor : UIFactory.TextDimColor;
            if (note != null) note.color = on ? (Color)shownInk : UIFactory.TextDimColor;
        }

        bool IsInverted => selected && Button.interactable;

        void LateUpdate()
        {
            if (!IsInverted) return;
            Color32 ink = BackgroundCycler.Current;
            if (ink.r != shownInk.r || ink.g != shownInk.g || ink.b != shownInk.b) Refresh();
        }
    }
}
