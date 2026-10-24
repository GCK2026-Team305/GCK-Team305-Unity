using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

public sealed class SettingsMenuInput : MonoBehaviour
{
    InputSystemUIInputModule _module;
    InputActionReference _previousSubmit, _previousCancel;
    InputActionReference _submit, _cancel;
    InputActionAsset _actions;

    void OnEnable() { if (UIControlManager.Instance != null) Install(); }
    void Start() => Install();

    void Install()
    {
        if (_actions != null || EventSystem.current == null) return;
        _module = EventSystem.current.GetComponent<InputSystemUIInputModule>();
        if (_module == null) return;
        _previousSubmit = _module.submit;
        _previousCancel = _module.cancel;
        _actions = ScriptableObject.CreateInstance<InputActionAsset>();
        var map = _actions.AddActionMap("SettingsMenu");
        var confirm = map.AddAction("Submit", InputActionType.Button);
        var cancel = map.AddAction("Cancel", InputActionType.Button);
        CopyBindings(confirm, UIControlManager.Instance?.ConfirmAction, "<Keyboard>/space", "<Gamepad>/buttonEast");
        CopyBindings(cancel, UIControlManager.Instance?.CancelAction, "<Keyboard>/escape", "<Gamepad>/buttonSouth");
        confirm.AddBinding("<Keyboard>/enter");
        _submit = InputActionReference.Create(confirm);
        _cancel = InputActionReference.Create(cancel);
        _module.submit = _submit;
        _module.cancel = _cancel;
    }

    static void CopyBindings(InputAction destination, InputAction source, string keyboard, string gamepad)
    {
        if (source != null)
        {
            foreach (var binding in source.bindings) destination.AddBinding(binding);
        }
        else
        {
            destination.AddBinding(keyboard);
            destination.AddBinding(gamepad);
        }
    }

    void OnDisable()
    {
        if (_actions == null) return;
        if (_module != null)
        {
            if (_module.submit == _submit) _module.submit = _previousSubmit;
            if (_module.cancel == _cancel) _module.cancel = _previousCancel;
        }
        _actions.Disable();
        Destroy(_submit);
        Destroy(_cancel);
        Destroy(_actions);
        _actions = null;
    }
}
