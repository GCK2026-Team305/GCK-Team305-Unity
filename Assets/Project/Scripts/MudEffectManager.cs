using UnityEngine;
using System.Collections; // コルーチン（IEnumerator）を使うために必要です

public class MudEffectManager : MonoBehaviour
{
    [SerializeField] private Material _mudMaterial;

    [Header("エフェクトの設定")]
    [SerializeField] private float _displayDuration = 1.5f; // 濃く表示されている時間
    [SerializeField] private float _fadeSpeed = 1.0f;       // 消えるまでにかかる時間

    // 泥の最大の濃さ（透明度）を設定できる変数
    [SerializeField, Range(0f, 1f)] private float _maxOpacity = 0.7f;

    // シェーダーと通信するための合言葉
    private int _fadeAmountPropertyId = Shader.PropertyToID("_FadeAmount");
    private int _startTimePropertyId = Shader.PropertyToID("_StartTime");

    private bool _isEffectPlaying = false;

    private void Start()
    {
        // ゲーム開始時は泥を非表示(0)にしておく
        if (_mudMaterial != null)
        {
            _mudMaterial.SetFloat(_fadeAmountPropertyId, 0f);
        }
    }

    // 泥（オイル）に当たった時に外部から呼ばれる関数
    public void ShowMudEffect()
    {
        // すでにエフェクトが再生中の場合は、新しく再生せずに処理を終了する
        if (_isEffectPlaying)
        {
            return;
        }

        if (_mudMaterial != null)
        {
            // 泥が出る瞬間の時間をシェーダーに教える（ここからスクロール開始！）
            _mudMaterial.SetFloat(_startTimePropertyId, Time.time);
        }

        // フェードアウトさせるためのタイマー処理（コルーチン）をスタート
        StartCoroutine(MudEffectRoutine());
    }

    // 徐々にフェードアウトさせる処理の本体
    private IEnumerator MudEffectRoutine()
    {
        // エフェクトの再生開始時にフラグをtrueにする
        _isEffectPlaying = true;

        // まず泥をパッと出す（透明度 1）
        if (_mudMaterial != null)
        {
            _mudMaterial.SetFloat(_fadeAmountPropertyId, _maxOpacity);
        }

        // 設定した時間（_displayDuration）だけ、そのまま待つ
        yield return new WaitForSeconds(_displayDuration);

        // その後、徐々に透明度を 0 にしていく
        float timer = 0f;
        while (timer < _fadeSpeed)
        {
            timer += Time.deltaTime;

            // 1 から 0 へ徐々に変化させる計算
            float currentFade = Mathf.Lerp(_maxOpacity, 0f, timer / _fadeSpeed);

            if (_mudMaterial != null)
            {
                _mudMaterial.SetFloat(_fadeAmountPropertyId, currentFade);
            }

            // 次のフレームまで待つ
            yield return null;
        }

        // 最後に念のため、確実に 0（完全透明）にしておく
        if (_mudMaterial != null)
        {
            _mudMaterial.SetFloat(_fadeAmountPropertyId, 0f);
        }

        // 完全にエフェクトが消え終わったらフラグをfalseを戻す
        _isEffectPlaying = false;
    }
}
