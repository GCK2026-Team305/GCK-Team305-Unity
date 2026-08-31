using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 複数のステージのスタンプ表示を一括管理するクラス
/// （StageSelect全体を管理するオブジェクトなどに1つだけアタッチします）
/// </summary>
public class StageSelectStampUI : MonoBehaviour
{
    // 1つのステージの設定をまとめる「構造体（またはクラス）」
    [System.Serializable]
    public struct StageStampSetting
    {
        [Tooltip("対象のステージシーン名")]
        public string TargetStageName;

        [Tooltip("このステージ用のスタンプImage配列（3つ）")]
        public Image[] StampImages;
    }

    [Header("全ステージのスタンプ設定")]
    [SerializeField, Tooltip("Stage1, Stage2... と複数登録できます")]
    private StageStampSetting[] _stageSettings;

    [Header("スタンプの画像設定")]
    [SerializeField] private Sprite _earnedStampSprite;
    [SerializeField] private Sprite _unearnedStampSprite;
    
    [Header("スタンプの回転速度")]
    [SerializeField] private float _rotationSpeed = -360.0f;
    private void Start()
    {
        UpdateAllStampUI();
    }
    private void Update()
    { 
        // 回転処理をUpdate内に移動
        foreach (var setting in _stageSettings)
        {
            if (setting.StampImages == null || setting.StampImages.Length == 0) continue;

            int earnedStamps = StampDataManager.GetStamp(setting.TargetStageName);

            for (int i = 0; i < setting.StampImages.Length; i++)
            {
                if (i < earnedStamps)
                {
                    setting.StampImages[i].rectTransform.Rotate(0, 0, _rotationSpeed * Time.deltaTime);
                }
            }
        }
    }
    /// <summary>
    /// 登録された全ステージのスタンプを読み込み、UIに反映する
    /// </summary>
    private void UpdateAllStampUI()
    {
        // 登録されている全ステージの設定を順番に処理する
        foreach (var setting in _stageSettings)
        {
            if (setting.StampImages == null || setting.StampImages.Length == 0) continue;

            // PlayerPrefsから、そのステージのスタンプ数を読み込む
            int earnedStamps = StampDataManager.GetStamp(setting.TargetStageName);

            // 3つの画像に対して、獲得数に応じてオレンジかグレーを割り当てる
            for (int i = 0; i < setting.StampImages.Length; i++)
            {
                if (i < earnedStamps)
                {
                    setting.StampImages[i].sprite = _earnedStampSprite;
                }
                else
                {
                    setting.StampImages[i].sprite = _unearnedStampSprite;
                }
            }
        }
    }
}
