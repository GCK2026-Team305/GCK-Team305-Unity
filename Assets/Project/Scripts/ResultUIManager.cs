using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// リザルトシーンでのUI表示を管理するマネージャー
/// (BaseUIManager を継承しているため、ボタン配列やフェード機能が最初から備わっています)
/// </summary>
public class ResultUIManager : BaseUIManager
{
    [Header("UI参照")]
    [SerializeField] private TextMeshProUGUI _scoreText;
    [SerializeField] private TextMeshProUGUI _resultMessageText;

    [Header("クリア条件設定")]
    [SerializeField] private int _requiredClearCount = 5;

    [Header("スライドインさせるUI要素（上から順番に登録）")]
    [SerializeField] private RectTransform[] _slideElements;
    [SerializeField] private float _slideDuration = 0.5f;
    [SerializeField] private float _delayBetweenItems = 0.3f;
    [SerializeField] private float _startPosX = 1500f;

    // 元の位置を記憶しておくための配列
    private float[] _originalPosX;

    // ※ 親クラスに移動したため _menuButtons と _fadeImage, _fadeDuration は削除済

    [Header("次ステージ遷移・演出設定")]
    [SerializeField] private Button _nextStageButton; // 最終ステージでの非表示判定用
    [SerializeField] private string _finalStageName = "Stage_Proto_Savanna";
    [SerializeField] private string _nextStageName = "Stage_Proto_Savanna";
    [SerializeField] private string _titleReturnSceneName = "TitleScene";

    [Header("プレイヤー演出設定")]
    private GameObject _playerObject;
    [SerializeField] private float _runDuration = 1.5f;

    // スタンプマネージャーをインスペクターからセットできるように変数を追加
    [Header("スタンプ管理")]
    [SerializeField] private ResultScoreManager _resultScoreManager;

    [Header("スピード画像表示用")]
    [SerializeField] private ResultSpeedUIManager _resultSpeedUIManager;

    [Header("スコア画像表示設定")]
    [SerializeField, Tooltip("0～9の数字スプライト一覧")]
    private Sprite[] _numberSprites;

    [Header("スピード表示用UI")]
    [SerializeField] private TextMeshProUGUI _speedText;

    [SerializeField, Tooltip("倒した敵の数: 百の位")]
    private UnityEngine.UI.Image _defeatedHundredsImage;
    [SerializeField, Tooltip("倒した敵の数: 十の位")]
    private UnityEngine.UI.Image _defeatedTensImage;
    [SerializeField, Tooltip("倒した敵の数: 一の位")]
    private UnityEngine.UI.Image _defeatedOnesImage;

    [SerializeField, Tooltip("敵の総数: 百の位")]
    private UnityEngine.UI.Image _totalHundredsImage;
    [SerializeField, Tooltip("敵の総数: 十の位")]
    private UnityEngine.UI.Image _totalTensImage;
    [SerializeField, Tooltip("敵の総数: 一の位")]
    private UnityEngine.UI.Image _totalOnesImage;

    private void Start()
    {
        _playerObject = GameObject.FindWithTag("Player");

        if (_nextStageButton == null) Debug.LogError("ResultUIManager: NEXT STAGEボタンが割り当てられていません！");
        // _menuButtons は親クラスの変数なので、そのまま使えます
        if (_menuButtons == null || _menuButtons.Length == 0) Debug.LogWarning("ResultUIManager: メニューボタンの配列が設定されていません！");

        // 親クラスの「全ボタン無効化」を呼ぶ
        DisableAllButtons();

        // 最終ステージならNEXT STAGEボタンを非表示にする
        string currentSceneName = PlayerPrefs.GetString("SelectedStageScene", "");
        if (currentSceneName == _finalStageName)
        {
            if (_nextStageButton != null) _nextStageButton.gameObject.SetActive(false);
        }

        // ゲーム結果の表示設定
        if (GameManager.Instance != null)
        {
            int defeated = GameManager.Instance.DefeatedEnemyCount;
            int total = GameManager.Instance.TotalEnemyCount;

            // クリア時のみ記録・次ステージ解放
            StageProgressStorage.MarkCleared(currentSceneName);
            string nextStage = GetNextStageName(currentSceneName);
            StageProgressStorage.MarkUnlocked(nextStage);

            //if (_scoreText != null) _scoreText.text = $"SCORE:{defeated} / {total}";

            UpdateScoreImages(defeated, total);

            float clearSpeed = GameManager.Instance.ClearSpeed;
            if (_speedText != null)
            {
                _speedText.text = $"SPEED: {clearSpeed:F1} km/h";
            }

            if (_resultSpeedUIManager != null)
            {
                _resultSpeedUIManager.UpdateSpeedDisplay(clearSpeed);
            }

            // 先ほど作成した関数の呼び出し
            if (_resultScoreManager != null)
            {
                // GameManagerから取得した数値をスタンプ側に渡す
                //_resultScoreManager.ShowResultScore(defeated, total);
                if (_resultScoreManager != null)
                {
                    _resultScoreManager.HideStamps();
                }
            }

            if (_resultMessageText != null)
            {
                if (defeated >= _requiredClearCount)
                {
                    _resultMessageText.text = "CLEAR NEXT STAGE";
                    SoundManager.Instance?.PlaySe(SoundCueType.BoostRecharge);
                }
                else
                {
                    _resultMessageText.text = "CLEAR";
                }
            }
        }

        // UI要素を画面外に配置し、順番にスライドインさせるコルーチンを開始
        if (_slideElements != null)
        {
            // 記憶用の配列を用意する
            _originalPosX = new float[_slideElements.Length];

            for (int i = 0; i < _slideElements.Length; i++)
            {
                RectTransform rect = _slideElements[i];
                if (rect != null)
                {
                    // 飛ばす前に、本来のX座標を記憶しておく！
                    _originalPosX[i] = rect.anchoredPosition.x;

                    Vector2 pos = rect.anchoredPosition;
                    pos.x = _startPosX;
                    rect.anchoredPosition = pos;
                }
            }
            StartCoroutine(SlideInElementsRoutine());
        }
    }
    private void Update()
    {
        int defeated = GameManager.Instance.DefeatedEnemyCount;
        int total = GameManager.Instance.TotalEnemyCount;
        _resultScoreManager.UpdateStamp(defeated, total);
        if (UIControlManager.Instance.IsConfirmTriggered())
        {
            var selObj = EventSystem.current?.currentSelectedGameObject;
            var btn = selObj?.GetComponent<Button>();
            if (btn != null)
                btn.onClick.Invoke();
        }
    }
    /// <summary>
    /// シーン遷移に入る際にリザルトUIを非表示にする
    /// </summary>
    private void HideResultUI()
    {
        if (_scoreText != null) _scoreText.gameObject.SetActive(false);
        if (_resultMessageText != null) _resultMessageText.gameObject.SetActive(false);

        if (_slideElements != null)
        {
            foreach (var rect in _slideElements)
            {
                if (rect != null) rect.gameObject.SetActive(false);
            }
        }

        // スタンプもすべて非表示にするよう指示を出す！
        if (_resultScoreManager != null)
        {
            _resultScoreManager.HideStamps();
        }
    }

    /// <summary>
    /// 配列に登録されたUI要素を順番にスライドインさせる
    /// </summary>
    private IEnumerator SlideInElementsRoutine()
    {
        for (int i = 0; i < _slideElements.Length; i++)
        {
            if (_slideElements[i] != null)
            {
                // ここで親クラス(BaseUIManager)の SlideElementRoutine を呼び出します！
                Vector2 startPos = new Vector2(_startPosX, _slideElements[i].anchoredPosition.y);
                Vector2 targetPos = new Vector2(_originalPosX[i], _slideElements[i].anchoredPosition.y);

                StartCoroutine(SlideElementRoutine(_slideElements[i], startPos, targetPos, _slideDuration));
            }

            // 最後の要素以外はディレイを入れる
            if (i < _slideElements.Length - 1)
            {
                yield return new WaitForSeconds(_delayBetweenItems);
            }
        }

        // 最後の要素が目標位置に到達するまで待機する
        yield return new WaitForSeconds(_slideDuration);

        // スライドインが完全に完了したら一括で有効化し、初期フォーカスをセット（親クラスの機能）
        EnableAllButtons();
        SetInitialFocus();

        // スライドが終わった直後にスタンプ表示を開始！
        if (GameManager.Instance != null && _resultScoreManager != null)
        {
            int defeated = GameManager.Instance.DefeatedEnemyCount;
            int total = GameManager.Instance.TotalEnemyCount;
            _resultScoreManager.ShowResultScore(defeated, total);
        }
    }

    /// <summary>
    /// NEXT STAGEボタンが押された時に呼び出されるメソッド
    /// </summary>
    public void OnClickNextStage()
    {
        DisableAllButtons();
        HideResultUI();
        StartCoroutine(NextStageTransitionRoutine());
    }

    /// <summary>
    /// Title Return ボタンが押された時に呼び出されるメソッド
    /// </summary>
    public void OnClickTitleReturn()
    {
        DisableAllButtons();
        HideResultUI();
        StartCoroutine(TitleReturnTransitionRoutine());
    }

    /// <summary>
    /// タイトル等へ戻る遷移コルーチン
    /// </summary>
    private IEnumerator TitleReturnTransitionRoutine()
    {
        yield return StartCoroutine(FadeOutRoutine());

        PauseManager.ResetPauseState();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetBattleCounts();
        }

        SceneManager.LoadScene(_titleReturnSceneName);
    }


    /// <summary>
    /// カメラを置き去りにしてプレイヤーが走り去り、フェード後に遷移するコルーチン
    /// </summary>
    private IEnumerator NextStageTransitionRoutine()
    {
        // 1. すべてのカメラの親を強制的に外す
        Camera targetCamera = Camera.main;
        float maxDepth = float.MinValue;
        foreach (Camera cam in Camera.allCameras)
        {
            if (cam != null)
            {
                cam.transform.SetParent(null);
                if (cam.depth > maxDepth)
                {
                    maxDepth = cam.depth;
                    targetCamera = cam;
                }
            }
        }

        float elapsedTime = 0f;

        // 2. 指定時間、カメラの視線だけプレイヤーを追い続ける
        while (elapsedTime < _runDuration)
        {
            if (targetCamera != null && _playerObject != null)
            {
                targetCamera.transform.LookAt(_playerObject.transform);
            }
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // 3. 親クラス(BaseUIManager)のフェード処理を呼ぶ
        yield return StartCoroutine(FadeOutRoutine());

        // 4. 次のシーン（ステージ）へ遷移
        // 現在のステージ名を取得
        string currentSceneName = PlayerPrefs.GetString("SelectedStageScene", "");

        // 現在のステージ名から、次に読み込むステージ名を取得
        string nextStage = GetNextStageName(currentSceneName);
        StageProgressStorage.MarkUnlocked(nextStage);

        // 次のシーンの情報を保存して遷移
        PlayerPrefs.SetString("SelectedStageScene", nextStage);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Game");
    }

    /// <summary>
    /// 現在のステージ名から、次のステージ名を判定して返す
    /// </summary>
    private string GetNextStageName(string currentStageName)
    {
        switch (currentStageName)
        {
            //case "Stage_Proto":
            //    // Stage_Proto をクリアしたら Stage_Proto_Savanna に進む
            //    return "Stage_Proto_Savanna";

            //case "Stage_Proto_Savanna":
            //    // Stage_Proto_Savanna の次のステージがあればここに追加します
            //    // 例: return "Stage_3";
            //    return _finalStageName;

            case "Stage_1":
                return "Stage_2";

            case "Stage_2":
                return "Stage_3"; // Stage_2 をクリアしたら Stage_3 へ

            case "Stage_3":
                return _finalStageName; // 最終ステージクリア後の遷移先

            default:
                // 該当しないステージの場合は、インスペクターで設定されているデフォルト値を返す
                return _nextStageName;
        }
    }


    /// <summary>
    /// スコア（倒した数と総数）を画像で表示する
    /// </summary>
    private void UpdateScoreImages(int defeated, int total)
    {
        // スプライトが設定されていない場合や、数が足りない場合はエラーを防ぐため処理を抜ける
        if (_numberSprites == null || _numberSprites.Length < 10) return;

        // 倒した数の画像を更新（百、十、一の位を渡す）
        SetNumberImages(defeated, _defeatedHundredsImage, _defeatedTensImage, _defeatedOnesImage);

        // 敵の総数の画像を更新
        SetNumberImages(total, _totalHundredsImage, _totalTensImage, _totalOnesImage);
    }



    /// <summary>
    /// 3桁の数値を百、十、一の位の画像に設定する
    /// </summary>
    private void SetNumberImages(int value, UnityEngine.UI.Image hundredsImage, UnityEngine.UI.Image tensImage, UnityEngine.UI.Image onesImage)
    {
        // 999を超えないよう制限
        int clampedValue = Mathf.Clamp(value, 0, 999);
        // 各桁の計算（百の位、十の位、一の位）
        int hundredsDigit = clampedValue / 100;
        int tensDigit = (clampedValue / 10) % 10;
        int onesDigit = clampedValue % 10;
        // 一の位の画像を設定（一の位は常に表示）
        if (onesImage != null)
        {
            onesImage.gameObject.SetActive(true);
            onesImage.sprite = _numberSprites[onesDigit];
        }
        // 十の位の画像を設定
        if (tensImage != null)
        {
            // 見栄えの調整：百の位が0で、かつ十の位も0の場合は非表示（例：「005」を「5」にするため）
            if (hundredsDigit == 0 && tensDigit == 0)
            {
                tensImage.gameObject.SetActive(false);
            }
            else
            {
                tensImage.gameObject.SetActive(true);
                tensImage.sprite = _numberSprites[tensDigit];
            }
        }
        // 百の位の画像を設定
        if (hundredsImage != null)
        {
            // 見栄えの調整：百の位が0の場合は非表示（例：「050」を「50」にするため）
            if (hundredsDigit == 0)
            {
                hundredsImage.gameObject.SetActive(false);
            }
            else
            {
                hundredsImage.gameObject.SetActive(true);
                hundredsImage.sprite = _numberSprites[hundredsDigit];
            }
        }
    }
}
