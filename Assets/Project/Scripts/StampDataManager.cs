using System.Collections.Generic;

/// <summary>
/// ゲーム起動中のみスタンプのデータを保持するクラス
/// （ゲームを閉じると自動的にリセットされます）
/// </summary>
public static class StampDataManager
{
    // ステージ名をキーにしてスタンプ数を一時保存する辞書（Dictionary）
    private static Dictionary<string, int> _stampData = new Dictionary<string, int>();

    /// <summary>
    /// スタンプ数を保存する（記録更新時のみ上書き）
    /// </summary>
    public static void SaveStamp(string stageName, int count)
    {
        // 既に保存されている場合は比較して上書き
        if (_stampData.ContainsKey(stageName))
        {
            if (count > _stampData[stageName])
            {
                _stampData[stageName] = count;
            }
        }
        else
        {
            // 初めてのステージならそのまま保存
            _stampData.Add(stageName, count);
        }
    }

    /// <summary>
    /// 指定したステージのスタンプ数を取得する
    /// </summary>
    public static int GetStamp(string stageName)
    {
        if (_stampData.ContainsKey(stageName))
        {
            return _stampData[stageName];
        }
        return 0; // まだ遊んでいない場合は0を返す
    }
}
