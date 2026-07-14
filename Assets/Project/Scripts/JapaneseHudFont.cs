using UnityEngine;

public static class JapaneseHudFont
{
    static readonly string[] _preferredWindowsFonts =
    {
        "Yu Gothic UI",
        "Yu Gothic",
        "Meiryo UI",
        "Meiryo",
        "MS Gothic"
    };

    static Font _runtimeFont;
    static bool _hasFailureBeenLogged;

    public static Font GetOrCreate()
    {
        if (_runtimeFont != null)
        {
            return _runtimeFont;
        }

        _runtimeFont = Font.CreateDynamicFontFromOSFont(_preferredWindowsFonts, 32);
        if (_runtimeFont == null)
        {
            if (!_hasFailureBeenLogged)
            {
                Debug.LogError(
                    "JapaneseHudFont: no supported Japanese Windows font was found. " +
                    "Dynamic HUD status text cannot be rendered."
                );
                _hasFailureBeenLogged = true;
            }

            return null;
        }

        _runtimeFont.name = "Gameplay HUD Japanese Runtime Font";
        _runtimeFont.hideFlags = HideFlags.HideAndDontSave;
        return _runtimeFont;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRuntimeState()
    {
        if (_runtimeFont != null)
        {
            Object.Destroy(_runtimeFont);
        }

        _runtimeFont = null;
        _hasFailureBeenLogged = false;
    }
}
