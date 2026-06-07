using UnityEngine;
using UnityEngine.UI; // UI(Imageなど)を扱うために必要

public class BoostUIManager : MonoBehaviour
{
    [Header("設定")]
    [Tooltip("プレイヤーのBikeBoostStackコンポーネントをアタッチします")]
    public BikeBoostStack boostStack;

    [Tooltip("エネルギーを示す3つのUI画像(Image)をアタッチします")]
    public Image[] boostIcons;

    [Header("見た目の設定")]
    public Color activeColor = Color.cyan;  // エネルギーがある時の色（水色など）
    public Color inactiveColor = new Color(0.2f, 0.2f, 0.2f, 0.5f); // 使用済みの時の色（半透明の黒など）

    void OnEnable()
    {
        // オブジェクトが有効になった時、通知を受け取るように登録（監視開始）
        if (boostStack != null)
        {
            boostStack.OnBoostStackChanged += UpdateUI;
        }
    }

    void OnDisable()
    {
        // オブジェクトが無効になった時、通知の受け取りを解除（エラー防止）
        if (boostStack != null)
        {
            boostStack.OnBoostStackChanged -= UpdateUI;
        }
        else
        {
            Debug.LogError("BoostUIManager: boostStack（プレイヤー）がインスペクターで設定されていません！");
        }
    }

    // BikeBoostStackから通知が来た時に自動で実行されるメソッド
    void UpdateUI(int currentStack)
    {
        // 3つのアイコンをループ処理で確認
        for (int i = 0; i < boostIcons.Length; i++)
        {
            if (i < currentStack)
            {
                // 現在のスタック数より小さければ「オン」の色にする
                boostIcons[i].color = activeColor;
            }
            else
            {
                // 現在のスタック数以上なら「オフ（使用済み）」の色にする
                boostIcons[i].color = inactiveColor;
            }
        }
    }
}