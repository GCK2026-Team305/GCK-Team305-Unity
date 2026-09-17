using UnityEngine;
using UnityEngine.UI; // Imageコンポーネントを使うために必要

public class ResultSpeedUIManager : MonoBehaviour
{
    [Header("UI設定")]
    [Tooltip("0から9までの数字のスプライト(テクスチャ)を順番にセットしてください")]
    [SerializeField] private Sprite[] _numberSprites;

    [Tooltip("各桁のImageを上の桁から順番にセットしてください\n(例: [0]=100の位, [1]=10の位, [2]=1の位, [3]=小数第1位)")]
    [SerializeField] private Image[] _digitImages;

    /// <summary>
    /// スピードの数値を画像に反映する
    /// </summary>
    /// <param name="speed">表示したいスピード(float)</param>
    public void UpdateSpeedDisplay(float speed)
    {
        // 1. 小数点第1位まで表示するため、10倍して整数に変換する
        // 例: 536.4f -> 5364
        int speedInt = Mathf.RoundToInt(speed * 10f);

        // 2. 下の桁（配列の後ろ）から順番に数字を割り当てていく
        for (int i = _digitImages.Length - 1; i >= 0; i--)
        {
            // 10で割った余りを取得して、一番下の桁の数字を取り出す
            int digit = speedInt % 10;

            // 対応する数字のスプライトをImageにセット
            _digitImages[i].sprite = _numberSprites[digit];

            // 次の上の桁を計算するために10で割る
            speedInt /= 10;
        }
    }
}
