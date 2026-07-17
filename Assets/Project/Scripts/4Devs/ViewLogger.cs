using System;
using EditorAttributes;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ViewLogger : MonoBehaviour
{
    [ReadOnly, SerializeField] private bool available = false;
    [ReadOnly, SerializeField] private Transform layout;
    [SerializeField] private Font logfont;
    [SerializeField] private int logsize;
    public void Log(string message, float lifetime)
    {
        logging(message, Color.white, lifetime);
    }

    public void Warn(string message, float lifetime)
    {
        logging(message, Color.yellow, lifetime);
    }

    public void Error(string message, float lifetime)
    {
        logging(message, Color.red, lifetime);
    }

    public void Setup()
    {
        Transform root = transform.root;
        GameObject uiCanvas = new GameObject("LoggerCanvas");
        Canvas canvas = uiCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        CanvasScaler uicanvasScaler = uiCanvas.AddComponent<CanvasScaler>();
        uicanvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        uicanvasScaler.referenceResolution = new Vector2(1280f, 720f);
        GameObject loglayout = new GameObject("LogLayout");
        loglayout.transform.SetParent(uiCanvas.transform);
        VerticalLayoutGroup vlg = loglayout.AddComponent<VerticalLayoutGroup>();
        RectTransform rt = vlg.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(1, 1);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        vlg.childScaleWidth = false;
        vlg.childScaleHeight = false;
        vlg.childControlWidth = false;
        vlg.childControlHeight = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.padding.left = 10;
        vlg.padding.right = 10;
        vlg.padding.top = 10;
        vlg.padding.bottom = 10;
        layout = loglayout.transform;
        available = true;
    }

    private void logging(string message, Color color, float lifetime = 3f)
    {
        if (!Application.isEditor) return;
        string name = Guid.NewGuid().ToSafeString();
        GameObject gameObject = new GameObject(name);
        gameObject.transform.SetParent(layout);
        Text txt = gameObject.AddComponent<Text>();
        txt.color = color;
        txt.fontSize = logsize;
        txt.text = message;
        txt.font = logfont;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform rt = gameObject.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, logsize * 3);
        LifeTimer lt = gameObject.AddComponent<LifeTimer>();
        lt.Initialize(lifetime);
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Setup();
    }

    // Update is called once per frame
    void Update()
    {

    }
}
