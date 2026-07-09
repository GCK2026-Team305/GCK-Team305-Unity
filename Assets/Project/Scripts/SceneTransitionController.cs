using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// ボタンクリックなどでシーンを遷移させる汎用コントローラー
/// </summary>
public class SceneTransitionController : MonoBehaviour
{
    /// <summary>
    /// 指定した名前のシーンへ遷移する
    /// </summary>
    public void LoadTargetScene(string sceneName)
    {
        PauseManager.ResetPauseState();

        // 遷移する前に、GameManagerがあれば撃破数をリセットしておく
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetBattleCounts();
        }

        // シーン遷移を実行
        SceneManager.LoadScene(sceneName);
    }
}
