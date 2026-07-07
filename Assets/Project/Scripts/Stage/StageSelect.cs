using UnityEngine;
using UnityEngine.SceneManagement;

public class StageSelect : MonoBehaviour
{
    public const string SelectedStageKey = "SelectedStageScene";

    [SerializeField] string gameSceneName = "Game";

    public void SelectStage(string stageSceneName)
    {
        if (string.IsNullOrEmpty(stageSceneName))
        {
            Debug.LogWarning("Stage scene name is empty.");
            return;
        }

        PlayerPrefs.SetString(SelectedStageKey, stageSceneName);
        PlayerPrefs.Save();
        SceneManager.LoadScene(gameSceneName);
    }
}
