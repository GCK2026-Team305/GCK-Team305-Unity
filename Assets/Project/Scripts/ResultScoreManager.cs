using UnityEngine;
using UnityEngine.UI; // UIを操作するために必要

/// <summary>
/// リザルト画面でのスコア（スタンプ表示）を管理するクラス
/// </summary>
public class ResultScoreManager : MonoBehaviour
{
    // インスペクターから、スタンプ用のImageオブジェクトを3つ登録します。
    // デザイナーからテクスチャが届くまでは、オブジェクト自体の表示/非表示（SetActive）で対応する想定です。
    [SerializeField, Tooltip("スタンプを表示するUIのImage配列（3つセットする）")]
    private Image[] _stampImages;

    /// <summary>
    /// 撃破数と全敵数を受け取り、スタンプの数を計算してUIに反映する
    /// </summary>
    /// <param name="defeatedCount">倒した敵の数</param>
    /// <param name="totalEnemyCount">ステージ内の全敵数</param>
    public void ShowResultScore(int defeatedCount, int totalEnemyCount)
    {
        if (totalEnemyCount <= 0)
        {
            Debug.LogWarning("全敵数が0以下になっています。スタンプの計算ができません。");
            return;
        }

        float killRate = (float)defeatedCount / totalEnemyCount;
        int earnedStamps = CalculateStampCount(killRate);

        // 変更箇所：一気に表示するのではなく、時間差で表示するコルーチンを呼び出す
        StartCoroutine(ShowStampsRoutine(earnedStamps));
    }

    /// <summary>
    /// スタンプを順番に（ポン、ポンと）表示していく演出
    /// </summary>
    private System.Collections.IEnumerator ShowStampsRoutine(int stampCount)
    {
        if (_stampImages == null) yield break;

        for (int i = 0; i < _stampImages.Length; i++)
        {
            // もしループの回数が、獲得したスタンプ数に達していたら演出終了
            if (i >= stampCount)
            {
                break;
            }

            // スタンプを表示する
            _stampImages[i].gameObject.SetActive(true);
            SoundManager.Instance?.PlaySe(SoundCueType.UiSelect);

            // 次のスタンプを出すまで 0.3秒 待つ（好きな速度に変更してください）
            yield return new WaitForSeconds(0.3f);
        }
    }

    // ※ 以前書いた private void UpdateStampUI(...) はもう使わないので消してしまってOKです！


    /// <summary>
    /// 撃破率からスタンプの獲得数を計算する
    /// </summary>
    private int CalculateStampCount(float rate)
    {
        // 撃破率が7割以上：スタンプ3個
        if (rate >= 0.7f)
        {
            return 3;
        }
        // 撃破率が5割以上、7割未満：スタンプ2個
        else if (rate >= 0.5f)
        {
            return 2;
        }
        // 撃破率が3割以上、5割未満：スタンプ1個
        // (1f / 3f) とすることで、0.3333... のような正確な1/3を表現します
        else if (rate >= 1f / 3f)
        {
            return 1;
        }
        // 撃破率が3割未満：スタンプ0個
        else
        {
            return 0;
        }
    }

    /// <summary>
    /// すべてのスタンプを非表示にする
    /// </summary>
    public void HideStamps()
    {
        if (_stampImages == null) return;

        for (int i = 0; i < _stampImages.Length; i++)
        {
            _stampImages[i].gameObject.SetActive(false);
        }
    }
}
