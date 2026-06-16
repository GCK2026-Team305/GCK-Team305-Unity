using EditorAttributes;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Setup : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField, SceneDropdown] string _stageScene;
    void Start()
    {
        SceneManager.LoadScene(_stageScene, LoadSceneMode.Additive);
    }

    // Update is called once per frame
    void Update()
    {

    }
}
