using UnityEngine;

/// <summary>
/// スタンプのデータを保持・保存するクラス
/// （PlayerPrefs を使用してゲームを閉じてもデータを保持する）
/// </summary>
public static class StampDataManager
{
    /// <summary>
    /// スタンプ数の保存（記録更新時のみ上書き）
    /// </summary>
    public static void SaveStamp(string stageName, int count)
    {
        // 過去に保存されているスタンプ数を取得（記録がなければ0）
        int savedCount = PlayerPrefs.GetInt("StageProgress.Stamp." + stageName, 0);

        // 今回のスタンプ数が、過去の記録よりも多ければ更新する
        if (count > savedCount)
        {
            // ステージ名をキーにしてスタンプ数を保存
            PlayerPrefs.SetInt("StageProgress.Stamp." + stageName, count);

            // 端末のディスクに確実にデータを書き込む
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// 指定したステージのスタンプ数を取得する
    /// </summary>
    public static int GetStamp(string stageName)
    {
        int stageStamp = PlayerPrefs.GetInt("StageProgress.Stamp." + stageName, 0);
        if (stageStamp == 0) PlayerPrefs.SetInt("StageProgress.Stamp." + stageName, 0);
        // ステージ名をキーにしてスタンプ数を読み込む（記録がなければ0を返す）
        return stageStamp;
    }
}
