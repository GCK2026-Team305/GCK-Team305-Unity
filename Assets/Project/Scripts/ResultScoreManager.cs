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

    [Header("スタンプの画像設定")]
    [SerializeField, Tooltip("獲得した時のスタンプ（オレンジ）")]
    private Sprite _earnedStampSprite;

    [SerializeField, Tooltip("獲得できなかった時のスタンプ（グレー）")]
    private Sprite _unearnedStampSprite;

    [Header("スタンプの回転速度")]
    [SerializeField, Tooltip("スタンプの回転速度（度/秒）")]
    private float _rotationSpeed = -360.0f;

    /// <summary>
    /// 撃破数と全敵数を受け取り、スタンプの数を計算してUIに反映する
    /// </summary>
    /// <param name="defeatedCount">倒した敵の数</param>
    /// <param name="totalEnemyCount">ステージ内の全敵数</param>
    public void ShowResultScore(int defeatedCount, int totalEnemyCount)
    {
        int earnedStamps = 0; // 最初は獲得数0としておく

        // 全敵数が1以上の時だけ、きちんと計算する（0の時は計算せず、0個のままにする）
        if (totalEnemyCount > 0)
        {
            float killRate = (float)defeatedCount / totalEnemyCount;
            earnedStamps = CalculateStampCount(killRate);
        }
        else
        {
            // 全敵数が0の場合はここを通る（テスト中や敵がいないステージなど）
            Debug.Log("全敵数が0のため、獲得スタンプを0とします。");
        }

        // スタンプ保存処理
        SaveStampResult(earnedStamps);

        // コルーチンを呼び出してスタンプ演出を開始（獲得数0個なら、全部グレーで表示される）
        StartCoroutine(ShowStampsRoutine(earnedStamps));
    }


    /// <summary>
    /// 最初にグレーの枠を出し、その後オレンジのスタンプを押していく演出
    /// </summary>
    private System.Collections.IEnumerator ShowStampsRoutine(int stampCount)
    {
        if (_stampImages == null) yield break;
        // 【ステップ1】まずは全てのスタンプを「グレー（未獲得）」の状態で一気に画面に出す
        for (int i = 0; i < _stampImages.Length; i++)
        {
            _stampImages[i].sprite = _unearnedStampSprite;
            _stampImages[i].gameObject.SetActive(true);
        }
        // グレーの枠が出たのを見せるために少しだけ待機（例：0.5秒）
        yield return new WaitForSeconds(0.5f);
        // 【ステップ2】獲得した数だけ、順番に「オレンジ（獲得済）」の画像に差し替えていく
        for (int i = 0; i < stampCount; i++)
        {
            _stampImages[i].sprite = _earnedStampSprite;
            SoundManager.Instance?.PlaySe(SoundCueType.UiSelect);

            // ポン、ポンとスタンプを押す間隔（例：0.3秒待つ）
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

    /// <summary>
    /// 獲得したスタンプ数をPlayerPrefsに保存する
    /// （過去の最高記録を上回った場合のみ更新）
    /// </summary>
    /// <param name="earnedStamps">今回獲得したスタンプ数</param>
    private void SaveStampResult(int earnedStamps)
    {
        // PlayerPrefsに記録されている「選択したステージ名」を取得する
        string currentStageName = PlayerPrefs.GetString("SelectedStageScene", "");

        // StampDataManager に保存をお願いする
        StampDataManager.SaveStamp(currentStageName, earnedStamps);

        UnityEngine.Debug.Log($"{currentStageName}のスタンプ記録を更新しました！: {earnedStamps}個");
    }
    public void UpdateStamp(int defeatedCount, int totalEnemyCount)
    {
        int earnedStamps = 0;
        if (totalEnemyCount > 0)
        {
            float killRate = (float)defeatedCount / totalEnemyCount;
            earnedStamps = CalculateStampCount(killRate);
        }
        for (int i = 0; i < earnedStamps; i++)
        {
            _stampImages[i].rectTransform.Rotate(0, 0, _rotationSpeed * Time.deltaTime);            
        }
    }
}
