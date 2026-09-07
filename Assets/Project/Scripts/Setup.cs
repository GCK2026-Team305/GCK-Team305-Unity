using EditorAttributes;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Setup : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField, SceneDropdown] string _stageScene;
    void Start()
    {
        string selectedStageScene = PlayerPrefs.GetString(StageSelect.SelectedStageKey, _stageScene);
        if (selectedStageScene == "Stage_Proto" || selectedStageScene == "Stage_Proto_Savanna")
        {
            selectedStageScene = _stageScene;
            PlayerPrefs.SetString(StageSelect.SelectedStageKey, selectedStageScene);
            PlayerPrefs.Save();
        }

        if (!StageProgressStorage.IsUnlocked(selectedStageScene))
        {
            Debug.LogWarning($"Selected stage is locked. Falling back to default stage: {selectedStageScene}");
            selectedStageScene = _stageScene;
            PlayerPrefs.SetString(StageSelect.SelectedStageKey, selectedStageScene);
            PlayerPrefs.Save();
        }

        SceneManager.LoadScene(selectedStageScene, LoadSceneMode.Additive);
    }

    // Update is called once per frame
    void Update()
    {

    }
}
