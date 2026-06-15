using UnityEngine;
using UnityEngine.UI; // UI(Imageなど)を扱うために必要
using System.Collections.Generic; // Listを使うために必要

public class BoostUIManager : MonoBehaviour
{
    [Header("設定")]
    [Tooltip("プレイヤーのBikeBoostStackコンポーネントをアタッチします")]
    public BikeBoostStack boostStack;

    [Tooltip("動的生成するブーストアイコンのプレハブをアタッチします")]
    public GameObject boostIconPrefab;

    [Header("見た目の設定")]
    public Color activeColor = Color.cyan;  // エネルギーがある時の色（水色など）
    public Color inactiveColor = new Color(0.2f, 0.2f, 0.2f, 0.5f); // 使用済みの時の色（半透明の黒など）

    private List<Image> generatedIcons = new List<Image>();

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
    }

    private void Start()
    {
        if (boostStack != null && boostIconPrefab != null)
        {
            // ①最大スタック数に合わせてUIを自動生成
            InitializeUI();
            // ②現在のスタック数を初期反映
            UpdateUI(boostStack.CurrentBoostStack);
        }
    }

    // 最大スタック数（MaxBoostStack）の数だけアイコンを生成する
    void InitializeUI()
    {
        // 念のため、既存の古い子オブジェクトがあれば削除（二重生成防止）
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }
        generatedIcons.Clear();

        // プレイヤーの最大スタック数ぶんだけループして生成
        for (int i = 0; i < boostStack.MaxBoostStack; i++)
        {
            // 自分自身（BoostUI_Container）の子オブジェクトとしてプレハブを生成
            GameObject iconObj = Instantiate(boostIconPrefab, transform);
            Image iconImage = iconObj.GetComponent<Image>();

            if (iconImage != null)
            {
                generatedIcons.Add(iconImage);
            }
            else
            {
                Debug.LogError("BoostUIManager: 指定されたプレハブにImageコンポーネントが付いていません！");
            }
        }
    }

    // BikeBoostStackから通知が来た時に自動で実行されるメソッド
    void UpdateUI(int currentStack)
    {
        if (generatedIcons == null || generatedIcons.Count == 0) return;

        // 3つのアイコンをループ処理で確認
        for (int i = 0; i < generatedIcons.Count; i++)
        {
            if (generatedIcons[i] == null) continue;

            if (i < currentStack)
            {
                // 現在のスタック数より小さければ「オン」の色にする
                generatedIcons[i].color = activeColor;
            }
            else
            {
                // 現在のスタック数以上なら「オフ（使用済み）」の色にする
                generatedIcons[i].color = inactiveColor;
            }
        }
    }
}