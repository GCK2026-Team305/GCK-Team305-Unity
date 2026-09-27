using UnityEngine;

public static class StageProgressStorage
{
    const string StateKeyPrefix = "StageProgress.State.";
    const string DefaultInitialUnlockedStageId = "Stage_01";
    const string StagePrefix = "Stage_";

    static StageProgressSettings _settings;
    static bool _hasLoadedSettings;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache()
    {
        _settings = null;
        _hasLoadedSettings = false;
    }

    public static StageProgressState GetState(string stageId)
    {
        string normalizedStageId = NormalizeStageId(stageId);
        if (string.IsNullOrEmpty(normalizedStageId))
        {
            return StageProgressState.Locked;
        }

        StageProgressState defaultState = GetDefaultState(normalizedStageId);
        string key = GetStateKey(normalizedStageId);
        if (!PlayerPrefs.HasKey(key))
        {
            SetState(stageId, defaultState);    // keyなし => デフォルト値
            return defaultState;
        }


        int storedValue = PlayerPrefs.GetInt(key, (int)defaultState);
        if ((StageProgressState)storedValue < defaultState)
        {
            SetState(stageId, defaultState);  // 意図しないデフォルト解放ステージのロック対策
            storedValue = (int)defaultState;
        }
        return IsValidStateValue(storedValue)
            ? (StageProgressState)storedValue
            : defaultState;
    }

    public static void SetState(string stageId, StageProgressState state)
    {
        string normalizedStageId = NormalizeStageId(stageId);
        if (string.IsNullOrEmpty(normalizedStageId))
        {
            return;
        }

        if (!IsValidStateValue((int)state))
        {
            state = StageProgressState.Locked;
        }

        PlayerPrefs.SetInt(GetStateKey(normalizedStageId), (int)state);
        PlayerPrefs.Save();
    }

    public static void MarkUnlocked(string stageId)
    {
        if (GetState(stageId) == StageProgressState.Locked)
        {
            SetState(stageId, StageProgressState.Unlocked);
        }
    }

    public static void MarkCleared(string stageId)
    {
        SetState(stageId, StageProgressState.Cleared);
    }

    public static bool IsUnlocked(string stageId)
    {
        return GetState(stageId) != StageProgressState.Locked;
    }

    public static bool IsCleared(string stageId)
    {
        return GetState(stageId) == StageProgressState.Cleared;
    }

    public static string NormalizeStageId(string stageId)
    {
        if (string.IsNullOrWhiteSpace(stageId))
        {
            return string.Empty;
        }

        string trimmedStageId = stageId.Trim();
        if (!trimmedStageId.StartsWith(StagePrefix))
        {
            return trimmedStageId;
        }

        string suffix = trimmedStageId.Substring(StagePrefix.Length);
        if (suffix.Length == 0)
        {
            return trimmedStageId;
        }

        for (int i = 0; i < suffix.Length; i++)
        {
            if (!char.IsDigit(suffix[i]))
            {
                return trimmedStageId;
            }
        }

        return StagePrefix + suffix.PadLeft(2, '0');
    }

    static StageProgressState GetDefaultState(string normalizedStageId)
    {
        return IsInitiallyUnlocked(normalizedStageId)
            ? StageProgressState.Unlocked
            : StageProgressState.Locked;
    }

    static bool IsInitiallyUnlocked(string normalizedStageId)
    {
        StageProgressSettings settings = GetSettings();
        if (settings != null)
        {
            return settings.IsInitiallyUnlocked(normalizedStageId);
        }

        return normalizedStageId == DefaultInitialUnlockedStageId;
    }

    static StageProgressSettings GetSettings()
    {
        if (!_hasLoadedSettings)
        {
            _settings = Resources.Load<StageProgressSettings>(StageProgressSettings.RESOURCE_PATH);
            _hasLoadedSettings = true;
        }

        return _settings;
    }

    static string GetStateKey(string normalizedStageId)
    {
        return StateKeyPrefix + normalizedStageId;
    }

    static bool IsValidStateValue(int value)
    {
        return value >= (int)StageProgressState.Locked &&
            value <= (int)StageProgressState.Cleared;
    }
}
