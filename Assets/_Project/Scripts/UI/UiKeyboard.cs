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
    }

    /// <summary>Enter / Submit invokes the host Button — works without UI focus.</summary>
    public class KeyboardSubmitListener : MonoBehaviour
    {
        Button _button;
        System.Func<bool> _canSubmit;

        public void Init(Button button, System.Func<bool> canSubmit = null)
        {
            _button = button;
            _canSubmit = canSubmit;
        }

        void Awake()
        {
            if (_button == null)
                _button = GetComponent<Button>();
        }

        void Update()
        {
            if (_button == null || !_button.interactable)
                return;
            if (_canSubmit != null && !_canSubmit())
                return;
            if (!UiKeyboard.SubmitPressedThisFrame())
                return;
            _button.onClick.Invoke();
        }
    }
}
