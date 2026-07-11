using UnityEngine;
using TMPro; // TextMeshProを使用している場合（不要な場合はUnityEngine.UIのTextに変更）
using System.Collections;
using UnityEngine.UI; // Image（フェード用）を扱うために追加
using UnityEngine.SceneManagement; // シーン遷移や現在のシーン名を取得するために追加

/// <summary>
/// リザルトシーンでのUI表示を管理するマネージャー
/// </summary>
public class ResultUIManager : MonoBehaviour
{
    [Header("UI参照")]
    [SerializeField] private TextMeshProUGUI _scoreText; // 「敵撃破数：XX / YY」表示用
    [SerializeField] private TextMeshProUGUI _resultMessageText; // 「クリア」や「次ステージ解放なし」表示用

    [Header("クリア条件設定")]
    [SerializeField] private int _requiredClearCount = 5; // β版想定：次のステージに進むための必要撃破数

    [Header("スライドインさせるUI要素（上から順番に登録）")]
    [SerializeField] private RectTransform[] _slideElements; // スコア、Nextボタンなどを登録
    [SerializeField] private float _slideDuration = 0.5f;    // 1つのUIが移動完了するまでの時間
    [SerializeField] private float _delayBetweenItems = 0.3f; // 次のUIが動き始めるまでの待機時間
    [SerializeField] private float _startPosX = 1500f;       // スライド開始位置（画面右外）

    [Header("次ステージ遷移・演出設定")]
    [SerializeField] private GameObject _nextStageButtonObject; // NEXT STAGEボタンのGameObject
    [SerializeField] private string _finalStageName = "Stage_Proto_Savanna"; // 最終ステージ名
    [SerializeField] private string _nextStageName = "Stage_Proto_Savanna"; // 次に遷移するステージ名

    [Header("プレイヤー演出設定")]
    private GameObject _playerObject; // リザルト画面にいるプレイヤー
    [SerializeField] private float _playerRunSpeed = 50f; // 走る速度
    [SerializeField] private float _runDuration = 1.5f; // 走り去る時間（フェード開始までの時間）

    [Header("フェードアウト設定")]
    [SerializeField] private Image _fadeImage; // フェード用の真っ黒な画像（初期はアルファ0）
    [SerializeField] private float _fadeDuration = 1f; // フェードアウトにかかる時間


    private void Start()
    {
        // "Player" タグがついているオブジェクトを探す
        _playerObject = GameObject.Find("SuperMotors_8_");

         if (_playerObject == null)
        {
            Debug.LogWarning("「SuperMotors_8_」が見つかりませんでした。");
        }

        // 現在のシーン名を取得し、最終ステージならNEXT STAGEボタンを非表示にする
        string currentSceneName = PlayerPrefs.GetString("SelectedStageScene", "");
        if (currentSceneName == _finalStageName)
        {
            if (_nextStageButtonObject != null)
            {
                _nextStageButtonObject.SetActive(false);
            }
        }

        if (GameManager.Instance != null)
        {
            int defeated = GameManager.Instance.DefeatedEnemyCount;
            int total = GameManager.Instance.TotalEnemyCount;

            // 撃破数の表示
            if (_scoreText != null)
            {
                _scoreText.text = $"SCORE:{defeated} / {total}";
            }

            // β版以降のクリア（次ステージ解放）条件の判定
            if (_resultMessageText != null)
            {
                if (defeated >= _requiredClearCount)
                {
                    _resultMessageText.text = "CLEAR NEXT STAGE";
                }
                else
                {
                    _resultMessageText.text = "CLEAR";
                }
            }
        }

        // 全UI要素を画面外（右側）に配置しておく
        if (_slideElements != null)
        {
            foreach (RectTransform rect in _slideElements)
            {
                if (rect != null)
                {
                    Vector2 pos = rect.anchoredPosition;
                    pos.x = _startPosX;
                    rect.anchoredPosition = pos;
                }
            }

            // 順番にスライドインさせるコルーチンを開始
            StartCoroutine(SlideInElementsRoutine());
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
                // 1つの要素をスライドインさせる（入れ子で別のコルーチンを呼び出す）
                StartCoroutine(SlideSingleElementRoutine(_slideElements[i], _startPosX, 0f));
            }

            // 次のUIのスライドを開始するまで指定時間待機する
            yield return new WaitForSeconds(_delayBetweenItems);
        }
    }

    /// <summary>
    /// 単一のUI要素を指定位置までスライドさせる
    /// </summary>
    private IEnumerator SlideSingleElementRoutine(RectTransform rect, float startX, float targetX)
    {
        float elapsedTime = 0f;
        Vector2 startPos = new Vector2(startX, rect.anchoredPosition.y);
        Vector2 targetPos = new Vector2(targetX, rect.anchoredPosition.y);

        while (elapsedTime < _slideDuration)
        {
            float t = elapsedTime / _slideDuration;
            t = Mathf.SmoothStep(0f, 1f, t);

            rect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // 最後にズレを防ぐため、確実に目標位置へ合わせる
        rect.anchoredPosition = targetPos;
    }

    /// <summary>
    /// NEXT STAGEボタンが押された時にUnityのインスペクター（OnClick）から呼び出されるメソッド
    /// </summary>
    // (上部の変数群などは前回のままでOKです。 _playerObject や _fadeImage の変数があることを確認してください)

    /// <summary>
    /// NEXT STAGEボタンが押された時に呼び出されるメソッド
    /// </summary>
    public void OnClickNextStage()
    {
        // ボタン連打防止
        if (_nextStageButtonObject != null)
        {
            _nextStageButtonObject.SetActive(false);
        }

        // 演出とシーン遷移のコルーチンを開始
        StartCoroutine(NextStageTransitionRoutine());
    }

    /// <summary>
    /// カメラを置き去りにしてプレイヤーが走り去り、フェード後に遷移するコルーチン
    /// </summary>
    private IEnumerator NextStageTransitionRoutine()
    {
        // 1. シーン内のすべてのCinemachineBrainをオフにし、カメラの位置を固定する
        var brains = FindObjectsByType<Unity.Cinemachine.CinemachineBrain>(FindObjectsSortMode.None);
        foreach (var brain in brains)
        {
            brain.enabled = false;
        }

        if (Camera.main != null)
        {
            Camera.main.transform.SetParent(null);
        }

        // ▼変更: WaitForSeconds をやめて、毎フレーム処理を行う形（whileループ）に戻します
        float elapsedTime = 0f;

        // 2. 指定時間、カメラの視線だけプレイヤーを追い続ける
        // 2. 指定時間、カメラの視線だけプレイヤーを追い続ける
        while (elapsedTime < _runDuration)
        {
            // まずは設定したいカメラを探す（とりあえずCamera.mainを基準にする）
            Camera targetCamera = Camera.main;

            // もしメインカメラ以外に今映っているカメラがあれば、それを使う（荒業ですが確実です）
            if (Camera.allCamerasCount > 0)
            {
                // アクティブなカメラの中から、最も手前に映っている(Depthが高い)カメラを操作対象にする
                targetCamera = Camera.allCameras[Camera.allCamerasCount - 1];
            }

            // カメラとプレイヤーが存在する場合のみ
            if (targetCamera != null && _playerObject != null)
            {
                targetCamera.transform.LookAt(_playerObject.transform);

                // ▼ここが重要：本当に毎フレームこの処理を通っているか、車の位置をログに出す
                Debug.Log($"カメラ({targetCamera.name})が車({_playerObject.name} : {_playerObject.transform.position})を追いかけています！");
            }
            else
            {
                Debug.LogWarning("カメラかプレイヤーが見つかりません！");
            }

            elapsedTime += Time.deltaTime;
            yield return null; // 1フレーム待機
        }



        // 3. 画面のフェードアウト処理
        if (_fadeImage != null)
        {
            _fadeImage.gameObject.SetActive(true);
            float fadeTime = 0f;
            Color fadeColor = _fadeImage.color;

            while (fadeTime < _fadeDuration)
            {
                fadeTime += Time.deltaTime;
                fadeColor.a = Mathf.Clamp01(fadeTime / _fadeDuration);
                _fadeImage.color = fadeColor;
                yield return null;
            }
        }

        // 4. 次のシーン（ステージ）へ確実な遷移を行う
        PlayerPrefs.SetString("SelectedStageScene", _nextStageName);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Game");
    }





}
