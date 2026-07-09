using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CombatHudRuntime : MonoBehaviour
{
    const float HudScale = 0.8f;
    const float TargetScreenWidthRatio = 0.23f * HudScale;
    const float TargetScreenHeightRatio = 0.55f * HudScale;
    const float MinimumRootWidth = 180f * HudScale;
    const float MinimumRootHeight = 260f * HudScale;
    const float BaseEnemyPanelHeight = 140f;
    const float BaseSpeedPanelHeight = 126f;
    const float FallbackScreenWidth = 1280f;
    const float FallbackScreenHeight = 720f;

    EnemyProximitySensor enemySensor;
    EnemySensorUI enemySensorUI;
    SpeedUI speedUI;
    float rootWidth;
    float rootHeight;
    float enemyPanelHeight;
    float speedPanelHeight;
    float panelSpacing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RegisterSceneLoaded()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateAfterFirstSceneLoad()
    {
        EnsureHud();
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureHud();
    }

    static void EnsureHud()
    {
        BikeController bikeController = FindFirstObjectByType<BikeController>();
        PlayerShockwaveState shockwaveState = FindFirstObjectByType<PlayerShockwaveState>();
        Transform playerTransform = ResolvePlayerTransform(bikeController, shockwaveState);
        if (playerTransform == null)
        {
            return;
        }

        Canvas canvas = FindHudCanvas();
        if (canvas == null)
        {
            canvas = CreateFallbackCanvas();
        }

        CombatHudRuntime runtime = EnsureRoot(canvas.transform);
        runtime.Bind(bikeController, shockwaveState, playerTransform);
    }

    static CombatHudRuntime EnsureRoot(Transform parent)
    {
        CombatHudRuntime runtime = FindFirstObjectByType<CombatHudRuntime>();
        if (runtime == null)
        {
            Transform existingRoot = parent.Find("CombatHudRoot");
            if (existingRoot != null)
            {
                runtime = existingRoot.GetComponent<CombatHudRuntime>();
                if (runtime == null)
                {
                    runtime = existingRoot.gameObject.AddComponent<CombatHudRuntime>();
                }
            }
        }

        if (runtime == null)
        {
            GameObject rootObject = new GameObject(
                "CombatHudRoot",
                typeof(RectTransform),
                typeof(CanvasGroup),
                typeof(VerticalLayoutGroup),
                typeof(EnemyProximitySensor),
                typeof(CombatHudRuntime)
            );
            rootObject.transform.SetParent(parent, false);
            runtime = rootObject.GetComponent<CombatHudRuntime>();
        }
        else if (runtime.transform.parent != parent)
        {
            runtime.transform.SetParent(parent, false);
        }

        runtime.ConfigureRoot();
        return runtime;
    }

    void ConfigureRoot()
    {
        Vector2 canvasSize = ResolveCanvasSize();
        rootWidth = Mathf.Max(MinimumRootWidth, canvasSize.x * TargetScreenWidthRatio);
        rootHeight = Mathf.Max(MinimumRootHeight, canvasSize.y * TargetScreenHeightRatio);
        panelSpacing = Mathf.Max(6f, rootHeight * 0.025f);

        float availablePanelHeight = Mathf.Max(1f, rootHeight - panelSpacing);
        float basePanelHeight = BaseEnemyPanelHeight + BaseSpeedPanelHeight;
        enemyPanelHeight = availablePanelHeight * (BaseEnemyPanelHeight / basePanelHeight);
        speedPanelHeight = availablePanelHeight * (BaseSpeedPanelHeight / basePanelHeight);

        Vector2 margin = new Vector2(
            Mathf.Max(12f, canvasSize.x * 0.02f),
            Mathf.Max(12f, canvasSize.y * 0.025f)
        );

        RectTransform root = GetComponent<RectTransform>();
        root.anchorMin = new Vector2(1f, 0f);
        root.anchorMax = new Vector2(1f, 0f);
        root.pivot = new Vector2(1f, 0f);
        root.anchoredPosition = new Vector2(-margin.x, margin.y);
        root.sizeDelta = new Vector2(rootWidth, rootHeight);

        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        VerticalLayoutGroup layoutGroup = GetComponent<VerticalLayoutGroup>();
        layoutGroup.padding = new RectOffset(0, 0, 0, 0);
        layoutGroup.spacing = panelSpacing;
        layoutGroup.childAlignment = TextAnchor.UpperRight;
        layoutGroup.childControlWidth = false;
        layoutGroup.childControlHeight = false;
        layoutGroup.childForceExpandWidth = false;
        layoutGroup.childForceExpandHeight = false;

        transform.SetAsLastSibling();
    }

    void Bind(BikeController bikeController, PlayerShockwaveState shockwaveState, Transform playerTransform)
    {
        enemySensor = GetComponent<EnemyProximitySensor>();
        if (enemySensor == null)
        {
            enemySensor = gameObject.AddComponent<EnemyProximitySensor>();
        }

        enemySensor.SetPlayer(playerTransform);

        if (enemySensorUI == null)
        {
            enemySensorUI = GetComponentInChildren<EnemySensorUI>(true);
        }

        if (enemySensorUI == null)
        {
            enemySensorUI = EnemySensorUI.CreateHud(transform);
        }

        enemySensorUI.SetSensor(enemySensor);
        enemySensorUI.ApplyLayout(rootWidth, enemyPanelHeight);
        enemySensorUI.transform.SetSiblingIndex(0);

        if (speedUI == null)
        {
            speedUI = GetComponentInChildren<SpeedUI>(true);
        }

        if (speedUI == null)
        {
            speedUI = SpeedUI.CreateHud(transform);
        }

        if (bikeController != null)
        {
            speedUI.SetController(bikeController);
        }

        if (shockwaveState != null)
        {
            speedUI.SetShockwaveState(shockwaveState);
        }

        speedUI.ApplyLayout(rootWidth, speedPanelHeight);
        speedUI.transform.SetSiblingIndex(1);
    }

    Vector2 ResolveCanvasSize()
    {
        RectTransform parentRect = transform.parent as RectTransform;
        if (parentRect != null)
        {
            Vector2 rectSize = parentRect.rect.size;
            if (rectSize.x > 1f && rectSize.y > 1f)
            {
                return rectSize;
            }
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            Rect pixelRect = canvas.pixelRect;
            if (pixelRect.width > 1f && pixelRect.height > 1f)
            {
                return pixelRect.size;
            }
        }

        float width = Screen.width > 1 ? Screen.width : FallbackScreenWidth;
        float height = Screen.height > 1 ? Screen.height : FallbackScreenHeight;
        return new Vector2(width, height);
    }

    static Transform ResolvePlayerTransform(BikeController bikeController, PlayerShockwaveState shockwaveState)
    {
        if (shockwaveState != null)
        {
            return shockwaveState.transform;
        }

        if (bikeController != null)
        {
            return bikeController.transform;
        }

        return null;
    }

    static Canvas FindHudCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        Canvas fallbackCanvas = null;

        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas == null || !canvas.isRootCanvas)
            {
                continue;
            }

            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay || canvas.renderMode == RenderMode.ScreenSpaceCamera)
            {
                return canvas;
            }

            if (fallbackCanvas == null)
            {
                fallbackCanvas = canvas;
            }
        }

        return fallbackCanvas;
    }

    static Canvas CreateFallbackCanvas()
    {
        GameObject canvasObject = new GameObject("Combat HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }
}
