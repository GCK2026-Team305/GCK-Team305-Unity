using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ボタンクリックなどでシーンを遷移させる汎用コントローラー
/// </summary>
public class SceneTransitionController : MonoBehaviour
{
    private bool _LoadingStageSelect;
    private bool _isLoading;

    [SerializeField, Min(0f)] float _loadFadeDuration = 0.6f;

    /// <summary>
    /// 指定した名前のシーンへ遷移する
    /// </summary>
    public void LoadTargetScene(string sceneName)
    {
        if (_isLoading)
        {
            return;
        }

        if (sceneName == "StageSelectScene")
        {
            if (_LoadingStageSelect) return;
            _LoadingStageSelect = true;
        }

        PauseManager.ResetPauseState();

        // 遷移する前に、GameManagerがあれば撃破数をリセットしておく
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetBattleCounts();
        }

        StartCoroutine(LoadTargetSceneRoutine(sceneName));
    }

    IEnumerator LoadTargetSceneRoutine(string sceneName)
    {
        _isLoading = true;

        if (sceneName != "StageSelectScene")
        {
            yield return SceneLoadFade.FadeIn(_loadFadeDuration);
        }

        // シーン遷移を実行
        SceneManager.LoadScene(sceneName);
    }
}
