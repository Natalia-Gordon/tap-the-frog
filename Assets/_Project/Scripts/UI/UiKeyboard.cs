using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TapTheFrog.UI
{
    public static class UiKeyboard
    {
        public static bool SubmitPressedThisFrame()
        {
            return Input.GetKeyDown(KeyCode.Return)
                   || Input.GetKeyDown(KeyCode.KeypadEnter)
                   || Input.GetButtonDown("Submit");
        }

        public static void FocusSelectable(Selectable selectable)
        {
            if (selectable == null)
                return;
            var es = EventSystem.current;
            if (es == null)
                return;
            es.SetSelectedGameObject(selectable.gameObject);
        }

        public static bool HasSelectedButton()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null)
                return false;
            var btn = es.currentSelectedGameObject.GetComponent<Button>();
            return btn != null && btn.isActiveAndEnabled && btn.interactable;
        }

        /// <summary>Attach Enter/Submit support. Primary buttons also fire when nothing else is focused.</summary>
        public static KeyboardSubmitListener WireSubmit(Button button, bool activateWhenUnfocused = false,
            System.Func<bool> canSubmit = null)
        {
            if (button == null)
                return null;
            var kb = button.GetComponent<KeyboardSubmitListener>()
                     ?? button.gameObject.AddComponent<KeyboardSubmitListener>();
            kb.Init(button, activateWhenUnfocused, canSubmit);
            return kb;
        }
    }

    /// <summary>
    /// Enter activates this button when it is EventSystem-selected.
    /// Primary buttons also activate when no other button is selected
    /// (StandaloneInputModule handles the selected case to avoid double-fire).
    /// </summary>
    public class KeyboardSubmitListener : MonoBehaviour
    {
        Button _button;
        System.Func<bool> _canSubmit;
        bool _activateWhenUnfocused;

        public void Init(Button button, bool activateWhenUnfocused = false, System.Func<bool> canSubmit = null)
        {
            _button = button;
            _activateWhenUnfocused = activateWhenUnfocused;
            _canSubmit = canSubmit;
        }

        void Awake()
        {
            if (_button == null)
                _button = GetComponent<Button>();
        }

        void Update()
        {
            if (_button == null || !_button.interactable || !_button.isActiveAndEnabled)
                return;
            if (_canSubmit != null && !_canSubmit())
                return;
            if (!UiKeyboard.SubmitPressedThisFrame())
                return;

            var es = EventSystem.current;
            var selected = es != null ? es.currentSelectedGameObject : null;

            // Selected button is submitted by StandaloneInputModule — do not double-invoke.
            if (selected == gameObject)
                return;

            // Another control has focus — leave Enter to that control / InputModule.
            if (selected != null && selected.GetComponent<Selectable>() != null)
                return;

            if (!_activateWhenUnfocused)
                return;

            _button.onClick.Invoke();
        }
    }
}
