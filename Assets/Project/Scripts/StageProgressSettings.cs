using UnityEngine;

[CreateAssetMenu(fileName = "stage_progress_settings", menuName = "Team305/Stage Progress Settings")]
public sealed class StageProgressSettings : ScriptableObject
{
    public const string RESOURCE_PATH = "Data/stage_progress_settings";

    [SerializeField] string[] _initialUnlockedStageIds = { "Stage_01" };

    public bool IsInitiallyUnlocked(string stageId)
    {
        string normalizedStageId = StageProgressStorage.NormalizeStageId(stageId);
        if (string.IsNullOrEmpty(normalizedStageId) || _initialUnlockedStageIds == null)
        {
            return false;
        }

        for (int i = 0; i < _initialUnlockedStageIds.Length; i++)
        {
            if (StageProgressStorage.NormalizeStageId(_initialUnlockedStageIds[i]) == normalizedStageId)
            {
                return true;
            }
        }

        return false;
    }
}
