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
        SceneManager.LoadScene(selectedStageScene, LoadSceneMode.Additive);
    }

    // Update is called once per frame
    void Update()
    {

    }
}
