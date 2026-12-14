using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VesperTwilightCourier
{
    // Pointer, keyboard and controller have a single visible focus indicator.
    public sealed class SealButton : Button
    {
        public Image frame, plate, gem;
        public Text caption;
        public bool quiet, chosen;
        public System.Action onFocus;

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            onFocus?.Invoke();
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            // Enabling or resizing a page under a stationary mouse is not a hover gesture.
            if (eventData.delta.sqrMagnitude < .01f) return;
            if (!IsInteractable() || !EventSystem.current || EventSystem.current.alreadySelecting) return;
            if (EventSystem.current.currentSelectedGameObject != gameObject)
            {
                Select();
                AudioManager.Instance?.PlayUiHover();
            }
        }

        public void Refresh() => DoStateTransition(currentSelectionState, true);

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (!plate || !frame) return;
            bool disabled = state == SelectionState.Disabled;
            bool pressed = state == SelectionState.Pressed;
            bool focus = state == SelectionState.Selected || pressed ||
                (state == SelectionState.Highlighted && (!EventSystem.current ||
                    !EventSystem.current.currentSelectedGameObject));
            frame.color = focus ? PostOffice.Gold : chosen ? PostOffice.Ice :
                quiet ? Color.clear : new Color(.57f, .65f, .79f, disabled ? .16f : .4f);
            plate.color = pressed ? new Color(.44f, .34f, .24f, 1) :
                focus ? new Color(.15f, .195f, .32f, 1) :
                quiet ? Color.clear : new Color(.033f, .057f, .122f, .97f);
            if (caption) caption.color = disabled ? new Color(.53f, .58f, .68f) : focus ? PostOffice.Gold : PostOffice.Paper;
            if (gem) gem.color = focus ? PostOffice.Gold : chosen ? PostOffice.Ice : Color.clear;
        }
    }
}
