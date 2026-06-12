using UnityEngine;
using UnityEngine.SceneManagement;

public class Setup : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SceneManager.LoadScene("Stage_Proto", LoadSceneMode.Additive);
    }

    // Update is called once per frame
    void Update()
    {

    }
}
