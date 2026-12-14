using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Echoes.UI
{
    // One entry of a MenuView. Selected = inverted (white box, background-colored text).
    public sealed class MenuEntry : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        Image background;
        Text label;
        Text note;
        bool selected;

        public Button Button { get; private set; }
        public string Label => label.text;

        internal void Init(Button button, Image bg, Text labelText, Text noteText)
        {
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
        }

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
            bool on = selected && Button.interactable;
            background.color = on ? UIFactory.TextColor : Color.clear;
            label.color = on ? UIFactory.BackgroundColor : Button.interactable ? UIFactory.TextColor : UIFactory.TextDimColor;
            if (note != null) note.color = on ? UIFactory.BackgroundColor : UIFactory.TextDimColor;
        }
    }
}
