using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary> 
/// 全UIマネージャーの親となるクラス
/// 共通のボタン操作（フォーカス、A連打防止）を担当する 
/// </summary>
public abstract class BaseUIManager : MonoBehaviour
{
    [Header("共通: メニューボタン一覧（フォーカス・A連打防止用）")]
    [SerializeField] protected Button[] _menuButtons; /// 子クラスからも使えるように protected にする

   // フェードアウト演出用の変数
    [Header("共通: フェードアウト設定")]
    [SerializeField] protected Image _fadeImage;
    [SerializeField] protected float _fadeDuration = 1f;

    /// <summary>
    /// 画面の全ボタンを操作不能にする
    /// </summary>
    protected void DisableAllButtons()
    {
        if (_menuButtons == null) return;
        foreach (var btn in _menuButtons)
        {
            if (btn != null) btn.interactable = false;
        }
    }

    /// <summary>
    /// 画面の全ボタンを操作可能にする
    /// </summary>
    protected void EnableAllButtons()
    {
        if (_menuButtons == null) return;
        foreach (var btn in _menuButtons)
        {
            if (btn != null && btn.gameObject.activeInHierarchy)
            {
                btn.interactable = true;
            }
        }
    }

    /// <summary>
    /// 最初に見つかった有効なボタンを選択状態にする
    /// </summary>
    protected void SetInitialFocus()
    {
        if (EventSystem.current == null || _menuButtons == null) return;

        foreach (var btn in _menuButtons)
        {
            if (btn != null && btn.gameObject.activeInHierarchy && btn.interactable)
            {
                EventSystem.current.SetSelectedGameObject(btn.gameObject);
                break;
            }
        }
    }

    /// <summary>
    /// 画面を暗くするフェードアウト処理を行うコルーチン
    /// </summary>
    protected IEnumerator FadeOutRoutine()
    {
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
    }

    /// <summary>
    /// UI要素を指定位置から目標位置へ滑らかにスライドさせるコルーチン
    /// </summary>
    protected IEnumerator SlideElementRoutine(RectTransform rect, Vector2 startPos, Vector2 targetPos, float duration)
    {
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            float t = elapsedTime / duration;
            t = Mathf.SmoothStep(0f, 1f, t);
            rect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        rect.anchoredPosition = targetPos;
    }
}
