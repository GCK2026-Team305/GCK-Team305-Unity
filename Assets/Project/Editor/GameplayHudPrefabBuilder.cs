using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class GameplayHudPrefabBuilder
{
    const float SAFE_AREA_MARGIN_PX = 30f;
    const string TEXTURE_FOLDER = "Assets/Project/Textures/UI/Designer_20260711";
    const string PREFAB_FOLDER = "Assets/Project/Resources/UI";
    const string PREFAB_PATH = PREFAB_FOLDER + "/gameplay_hud.prefab";
    const string SPEEDOMETER_FRAME_SHADER_NAME = "UI/Team305/SpeedometerFrameTint";
    const string SPEEDOMETER_FRAME_MATERIAL_FOLDER = "Assets/Project/Materials/UI";
    const string SPEEDOMETER_FRAME_MATERIAL_PATH =
        SPEEDOMETER_FRAME_MATERIAL_FOLDER + "/SpeedometerFrameTint.mat";

    static readonly string[] _textureNames =
    {
        "boost_ui_01.png",
        "boost_ui_02.png",
        "boost_ui_03.png",
        "alert_mark.png",
        "arrow_blue.png",
        "arrow_red.png",
        "background.png",
        "frame_emergency.png",
        "frame_safe.png",
        "gage_blue.png",
        "gage_red.png",
        "meter_ui_base.png",
        "meter_ui_hari.png"
    };

    [MenuItem("Tools/Team305/Rebuild Designer Gameplay HUD")]
    public static void Build()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureTextureImports();
        EnsureAssetFolder(PREFAB_FOLDER);

        GameObject root = CreateRoot();
        try
        {
            SpeedUI speedUI = BuildSpeedometer(root.transform);
            EnemySensorUI enemySensorUI = BuildDistancePanel(root.transform);
            BoostGaugeUI boostGaugeUI = BuildBoostGauge(root.transform);

            GameplayHudView gameplayHudView = root.GetComponent<GameplayHudView>();
            SetReference(gameplayHudView, "_canvasGroup", root.GetComponent<CanvasGroup>());
            SetReference(gameplayHudView, "_speedUI", speedUI);
            SetReference(gameplayHudView, "_enemySensorUI", enemySensorUI);
            SetReference(gameplayHudView, "_boostGaugeUI", boostGaugeUI);
            SetReference(
                gameplayHudView,
                "_enemyProximitySensor",
                root.GetComponent<EnemyProximitySensor>()
            );

            GameObject prefabGameObject = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
            if (prefabGameObject == null)
            {
                throw new InvalidOperationException($"Failed to save {PREFAB_PATH}.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ValidatePrefab();
            Debug.Log($"GAMEPLAY_HUD_BUILD PASS {PREFAB_PATH}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void BuildFromCommandLine()
    {
        Build();
    }

    public static void ValidateBindingsFromCommandLine()
    {
        const string GAME_SCENE_PATH = "Assets/Project/Scenes/Game.unity";
        EditorSceneManager.OpenScene(GAME_SCENE_PATH, OpenSceneMode.Single);

        BikeController bikeController = UnityEngine.Object.FindFirstObjectByType<BikeController>();
        PlayerShockwaveState shockwaveState =
            UnityEngine.Object.FindFirstObjectByType<PlayerShockwaveState>();
        BikeBoostStack boostStack = UnityEngine.Object.FindFirstObjectByType<BikeBoostStack>();
        if (bikeController == null || shockwaveState == null || boostStack == null)
        {
            throw new InvalidOperationException("Game scene is missing required HUD data sources.");
        }

        GameplayTuning gameplayTuning = AssetDatabase.LoadAssetAtPath<GameplayTuning>(
            "Assets/Project/Resources/Data/gameplay_tuning.asset"
        );
        if (gameplayTuning == null)
        {
            throw new InvalidOperationException("Gameplay tuning asset is missing.");
        }

        SetPrivateField(bikeController, "_tuning", gameplayTuning.Bike.Movement);
        SetPrivateField(boostStack, "_tuning", gameplayTuning.Bike.Boost);
        boostStack.CurrentBoostStack = gameplayTuning.Bike.Boost.InitialStack;
        SetPrivateField(shockwaveState, "tuning", gameplayTuning.Player.Shockwave);

        GameObject prefabGameObject = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        GameObject instanceGameObject = PrefabUtility.InstantiatePrefab(prefabGameObject) as GameObject;
        if (instanceGameObject == null)
        {
            throw new InvalidOperationException("Failed to instantiate GameplayHud for binding validation.");
        }

        Rigidbody rigidbody = shockwaveState.GetComponent<Rigidbody>();
        Vector3 originalVelocity = rigidbody != null ? rigidbody.linearVelocity : Vector3.zero;
        int originalBoostStack = boostStack.CurrentBoostStack;

        try
        {
            SetPrivateField(shockwaveState, "rb", rigidbody);
            GameplayHudView gameplayHudView = instanceGameObject.GetComponent<GameplayHudView>();

            Font runtimeFont = JapaneseHudFont.GetOrCreate();
            if (runtimeFont == null ||
                !runtimeFont.HasCharacter('破') ||
                !runtimeFont.HasCharacter('壊') ||
                !runtimeFont.HasCharacter('可') ||
                !runtimeFont.HasCharacter('能') ||
                !runtimeFont.HasCharacter('不'))
            {
                throw new InvalidOperationException(
                    "The runtime Japanese HUD font is missing required status glyphs."
                );
            }

            InvokePrivateMethod(instanceGameObject.GetComponentInChildren<SpeedUI>(true), "Awake");
            InvokePrivateMethod(
                instanceGameObject.GetComponentInChildren<EnemySensorUI>(true),
                "Awake"
            );
            InvokePrivateMethod(
                instanceGameObject.GetComponentInChildren<BoostGaugeUI>(true),
                "Awake"
            );
            EnemyProximitySensor enemyProximitySensor = instanceGameObject.GetComponent<EnemyProximitySensor>();
            SetPrivateField(enemyProximitySensor, "tuning", gameplayTuning.Enemy.Proximity);
            gameplayHudView.Bind(bikeController, shockwaveState, boostStack, shockwaveState.transform);

            BoostGaugeUI boostGaugeUI = instanceGameObject.GetComponentInChildren<BoostGaugeUI>(true);
            if (boostStack.MaxBoostStack != 3)
            {
                throw new InvalidOperationException(
                    $"Expected the Game scene to use three boost charges, got {boostStack.MaxBoostStack}."
                );
            }
            ValidateBoostState(boostGaugeUI, boostStack, 3);
            ValidateBoostState(boostGaugeUI, boostStack, 2);
            ValidateBoostState(boostGaugeUI, boostStack, 1);
            ValidateBoostState(boostGaugeUI, boostStack, 0);
            ValidateBoostState(boostGaugeUI, boostStack, 3);

            SpeedUI speedUI = instanceGameObject.GetComponentInChildren<SpeedUI>(true);
            Text speedReadoutText = GetReference<Text>(speedUI, "_speedReadoutText");
            RectTransform needleRectTransform = GetReference<RectTransform>(
                speedUI,
                "_needleRectTransform"
            );
            if (!speedReadoutText.supportRichText ||
                speedReadoutText.alignment != TextAnchor.MiddleCenter ||
                speedReadoutText.horizontalOverflow != HorizontalWrapMode.Overflow ||
                speedReadoutText.verticalOverflow != VerticalWrapMode.Truncate)
            {
                throw new InvalidOperationException(
                    "Speed readout is not configured as one centered rich-text line."
                );
            }
            AssertVector2(
                speedReadoutText.rectTransform.anchorMin,
                new Vector2(0.10f, 0.15f),
                "SpeedReadout anchorMin"
            );
            AssertVector2(
                speedReadoutText.rectTransform.anchorMax,
                new Vector2(0.53f, 0.32f),
                "SpeedReadout anchorMax"
            );
            SetPrivateField(speedUI, "_tuning", null);
            ValidateSpeedState(speedUI, shockwaveState, rigidbody, speedReadoutText, needleRectTransform, 0f, 86.5f);
            ValidateSpeedState(speedUI, shockwaveState, rigidbody, speedReadoutText, needleRectTransform, 100f, 18.3f);
            ValidateSpeedState(speedUI, shockwaveState, rigidbody, speedReadoutText, needleRectTransform, 142f, 2.6865f);
            ValidateSpeedState(speedUI, shockwaveState, rigidbody, speedReadoutText, needleRectTransform, 500f, -130.4f);
            ValidateSpeedState(speedUI, shockwaveState, rigidbody, speedReadoutText, needleRectTransform, 600f, -130.4f);

            EnemySensorUI enemySensorUI = instanceGameObject.GetComponentInChildren<EnemySensorUI>(true);
            Image safeFrameImage = GetReference<Image>(enemySensorUI, "_safeFrameImage");
            Image emergencyFrameImage = GetReference<Image>(enemySensorUI, "_emergencyFrameImage");
            Image safeGaugeImage = GetReference<Image>(enemySensorUI, "_safeGaugeImage");
            Image emergencyGaugeImage = GetReference<Image>(enemySensorUI, "_emergencyGaugeImage");
            Image alertImage = GetReference<Image>(enemySensorUI, "_alertImage");
            Text breakStatusText = GetReference<Text>(enemySensorUI, "_breakStatusText");
            Text distanceLabelText = GetReference<Text>(enemySensorUI, "_distanceLabelText");
            Text requiredSpeedLabelText = GetReference<Text>(enemySensorUI, "_requiredSpeedLabelText");
            Text breakStatusLabelText = GetReference<Text>(enemySensorUI, "_breakStatusLabelText");
            if (distanceLabelText.text != "敵までの距離" ||
                requiredSpeedLabelText.text != "必要な速度" ||
                breakStatusLabelText.text != "衝撃波・壁の破壊判定")
            {
                throw new InvalidOperationException("Readable Japanese EnemySensor labels are incorrect.");
            }

            rigidbody.linearVelocity = Vector3.zero;
            enemySensorUI.SetShockwaveState(shockwaveState);
            if (breakStatusText.text != "破壊不可")
            {
                throw new InvalidOperationException("Below-threshold Japanese status is incorrect.");
            }

            ValidateSensorState(
                enemySensorUI,
                enemyProximitySensor,
                shockwaveState.transform,
                safeFrameImage,
                emergencyFrameImage,
                safeGaugeImage,
                emergencyGaugeImage,
                alertImage,
                false,
                0f,
                EnemyProximityLevel.None,
                0f,
                false,
                false
            );
            ValidateSensorState(
                enemySensorUI,
                enemyProximitySensor,
                shockwaveState.transform,
                safeFrameImage,
                emergencyFrameImage,
                safeGaugeImage,
                emergencyGaugeImage,
                alertImage,
                true,
                1500f,
                EnemyProximityLevel.Safe,
                0f,
                false,
                false
            );
            ValidateSensorState(
                enemySensorUI,
                enemyProximitySensor,
                shockwaveState.transform,
                safeFrameImage,
                emergencyFrameImage,
                safeGaugeImage,
                emergencyGaugeImage,
                alertImage,
                true,
                1195f,
                EnemyProximityLevel.Safe,
                1f - (1195f / 1500f),
                false,
                false
            );
            ValidateSensorState(
                enemySensorUI,
                enemyProximitySensor,
                shockwaveState.transform,
                safeFrameImage,
                emergencyFrameImage,
                safeGaugeImage,
                emergencyGaugeImage,
                alertImage,
                true,
                200f,
                EnemyProximityLevel.Caution,
                1f - (200f / 1500f),
                true,
                false
            );
            ValidateSensorState(
                enemySensorUI,
                enemyProximitySensor,
                shockwaveState.transform,
                safeFrameImage,
                emergencyFrameImage,
                safeGaugeImage,
                emergencyGaugeImage,
                alertImage,
                true,
                80f,
                EnemyProximityLevel.Danger,
                1f - (80f / 1500f),
                true,
                true
            );
            ValidateSensorState(
                enemySensorUI,
                enemyProximitySensor,
                shockwaveState.transform,
                safeFrameImage,
                emergencyFrameImage,
                safeGaugeImage,
                emergencyGaugeImage,
                alertImage,
                true,
                20f,
                EnemyProximityLevel.Danger,
                1f - (20f / 1500f),
                true,
                true
            );

            rigidbody.linearVelocity = Vector3.forward * (100f / 3.6f);
            enemySensorUI.SetShockwaveState(shockwaveState);
            if (breakStatusText.text != "破壊可能")
            {
                throw new InvalidOperationException("Above-threshold Japanese status is incorrect.");
            }

            Debug.Log("GAMEPLAY_HUD_BINDING_SMOKE PASS");
        }
        finally
        {
            boostStack.CurrentBoostStack = originalBoostStack;
            if (rigidbody != null)
            {
                rigidbody.linearVelocity = originalVelocity;
            }
            UnityEngine.Object.DestroyImmediate(instanceGameObject);
        }
    }

    public static void ValidateNeedleShakeFromCommandLine()
    {
        GameObject prefabGameObject = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        SpeedUI speedUI = prefabGameObject != null
            ? prefabGameObject.GetComponentInChildren<SpeedUI>(true)
            : null;
        if (speedUI == null)
        {
            throw new InvalidOperationException(
                "Needle shake validation requires the Gameplay HUD prefab."
            );
        }

        GameplayTuning gameplayTuning = Resources.Load<GameplayTuning>(
            GameplayTuning.RESOURCE_PATH
        );
        GameplayTuning.SpeedometerTuning speedometerTuning = gameplayTuning?.Hud?.Speedometer;
        MethodInfo resolveOffsetMethod = typeof(SpeedUI).GetMethod(
            "ResolveNeedleShakeOffset",
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        MethodInfo resolveColorMethod = typeof(SpeedUI).GetMethod(
            "ResolveMeterColor",
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        if (speedometerTuning == null || resolveOffsetMethod == null || resolveColorMethod == null)
        {
            throw new InvalidOperationException(
                "Speedometer gameplay tuning or calculation is missing."
            );
        }

        SetPrivateField(speedUI, "_tuning", speedometerTuning);
        float maximumSpeedKmh = speedometerTuning.ShakeReferenceMaximumSpeedKmh;
        float startSpeedRatio = speedometerTuning.ShakeStartSpeedRatio;
        float amplitudeDegrees = speedometerTuning.ShakeAmplitudeDegrees;
        float frequencyHz = speedometerTuning.ShakeFrequencyHz;
        if (maximumSpeedKmh <= 0f ||
            startSpeedRatio < 0f || startSpeedRatio > 1f ||
            amplitudeDegrees <= 0f ||
            frequencyHz <= 0f)
        {
            throw new InvalidOperationException("Needle shake settings are outside valid ranges.");
        }

        float thresholdSpeedKmh = maximumSpeedKmh * startSpeedRatio;
        float midpointSpeedKmh = Mathf.Lerp(thresholdSpeedKmh, maximumSpeedKmh, 0.5f);
        float peakTime = 1f / (frequencyHz * 4f);
        float troughTime = 3f / (frequencyHz * 4f);
        AssertApproximately(
            (float)resolveOffsetMethod.Invoke(
                speedUI,
                new object[] { thresholdSpeedKmh - 0.01f, peakTime }
            ),
            0f,
            "below-threshold needle shake"
        );
        AssertApproximately(
            (float)resolveOffsetMethod.Invoke(
                speedUI,
                new object[] { thresholdSpeedKmh, peakTime }
            ),
            0f,
            "at-threshold needle shake"
        );
        AssertApproximately(
            (float)resolveOffsetMethod.Invoke(
                speedUI,
                new object[] { midpointSpeedKmh, peakTime }
            ),
            amplitudeDegrees * 0.25f,
            "midpoint quadratic needle shake"
        );
        AssertApproximately(
            (float)resolveOffsetMethod.Invoke(
                speedUI,
                new object[] { maximumSpeedKmh, peakTime }
            ),
            amplitudeDegrees,
            "maximum-speed needle shake"
        );
        AssertApproximately(
            (float)resolveOffsetMethod.Invoke(
                speedUI,
                new object[] { maximumSpeedKmh + 1f, peakTime }
            ),
            amplitudeDegrees,
            "above-maximum capped needle shake"
        );
        AssertApproximately(
            (float)resolveOffsetMethod.Invoke(
                speedUI,
                new object[] { maximumSpeedKmh, troughTime }
            ),
            -amplitudeDegrees,
            "stable needle shake oscillation"
        );
        AssertApproximately(
            (float)resolveOffsetMethod.Invoke(
                speedUI,
                new object[] { thresholdSpeedKmh - 0.01f, peakTime }
            ),
            0f,
            "needle shake after speed decrease"
        );
        Debug.Log("SPEEDUI_NEEDLE_SHAKE_SMOKE PASS");

        float blueSpeedKmh = speedometerTuning.BlueSpeedKmh;
        float redSpeedKmh = speedometerTuning.RedSpeedKmh;
        float blackToBlueSpeedKmh = blueSpeedKmh * 0.5f;
        float firstQuarterSpeedKmh = Mathf.Lerp(blueSpeedKmh, redSpeedKmh, 0.25f);
        float middleSpeedKmh = (blueSpeedKmh + redSpeedKmh) * 0.5f;
        float thirdQuarterSpeedKmh = Mathf.Lerp(blueSpeedKmh, redSpeedKmh, 0.75f);
        if (blueSpeedKmh <= 0f || redSpeedKmh <= blueSpeedKmh)
        {
            throw new InvalidOperationException("Speedometer color settings are outside valid ranges.");
        }

        AssertColor(
            (Color)resolveColorMethod.Invoke(speedUI, new object[] { 0f }),
            Color.black,
            "initial black speedometer edge color"
        );
        AssertColor(
            (Color)resolveColorMethod.Invoke(speedUI, new object[] { blackToBlueSpeedKmh }),
            Color.Lerp(Color.black, speedometerTuning.BlueColor, 0.5f),
            "black-to-blue speedometer edge gradient"
        );
        AssertColor(
            (Color)resolveColorMethod.Invoke(speedUI, new object[] { blueSpeedKmh }),
            speedometerTuning.BlueColor,
            "blue-threshold speedometer edge color"
        );
        AssertColor(
            (Color)resolveColorMethod.Invoke(speedUI, new object[] { firstQuarterSpeedKmh }),
            Color.Lerp(speedometerTuning.BlueColor, speedometerTuning.MiddleColor, 0.5f),
            "blue-to-yellow speedometer edge gradient"
        );
        AssertColor(
            (Color)resolveColorMethod.Invoke(speedUI, new object[] { middleSpeedKmh }),
            speedometerTuning.MiddleColor,
            "middle-speed yellow edge color"
        );
        AssertColor(
            (Color)resolveColorMethod.Invoke(speedUI, new object[] { thirdQuarterSpeedKmh }),
            Color.Lerp(speedometerTuning.MiddleColor, speedometerTuning.RedColor, 0.5f),
            "yellow-to-red speedometer edge gradient"
        );
        AssertColor(
            (Color)resolveColorMethod.Invoke(speedUI, new object[] { redSpeedKmh }),
            speedometerTuning.RedColor,
            "red-threshold speedometer edge color"
        );
        AssertColor(
            (Color)resolveColorMethod.Invoke(speedUI, new object[] { redSpeedKmh + 1f }),
            speedometerTuning.RedColor,
            "above-red-threshold speedometer edge color"
        );

        Image meterBaseImage = GetReference<Image>(speedUI, "_meterBaseImage");
        if (meterBaseImage.material == null ||
            meterBaseImage.material.shader == null ||
            meterBaseImage.material.shader.name != SPEEDOMETER_FRAME_SHADER_NAME)
        {
            throw new InvalidOperationException(
                "Speedometer frame tint material is missing from MeterBase."
            );
        }
        speedUI.SetController(null);
        AssertColor(
            meterBaseImage.color,
            Color.black,
            "reinitialized black speedometer edge color"
        );
        Debug.Log("SPEEDUI_FRAME_COLOR_SMOKE PASS");
    }

    static void ValidateBoostState(
        BoostGaugeUI boostGaugeUI,
        BikeBoostStack boostStack,
        int currentStack
    )
    {
        boostStack.CurrentBoostStack = currentStack;
        boostGaugeUI.SetBoostStack(boostStack);
        BoostChargeIconView[] chargeViews = boostGaugeUI.GetComponentsInChildren<BoostChargeIconView>(true);
        int visibleCount = 0;
        int filledCount = 0;
        for (int i = 0; i < chargeViews.Length; i++)
        {
            if (!chargeViews[i].gameObject.activeSelf)
            {
                continue;
            }

            visibleCount++;
            if (chargeViews[i].IsFilled)
            {
                filledCount++;
            }
        }

        if (visibleCount != boostStack.MaxBoostStack || filledCount != currentStack)
        {
            throw new InvalidOperationException(
                $"Boost {currentStack}/{boostStack.MaxBoostStack} rendered " +
                $"{filledCount} filled icons across {visibleCount} visible icons."
            );
        }
    }

    static void ValidateSpeedState(
        SpeedUI speedUI,
        PlayerShockwaveState shockwaveState,
        Rigidbody rigidbody,
        Text speedReadoutText,
        RectTransform needleRectTransform,
        float speedKmh,
        float expectedAngle
    )
    {
        rigidbody.linearVelocity = Vector3.forward * (speedKmh / 3.6f);
        speedUI.SetShockwaveState(shockwaveState);
        string expectedText = $"{Mathf.RoundToInt(speedKmh)}<size=22> km/h</size>";
        if (speedReadoutText.text != expectedText)
        {
            throw new InvalidOperationException(
                $"Expected speed text {expectedText}, got {speedReadoutText.text}."
            );
        }

        AssertAngle(
            needleRectTransform.localEulerAngles.z,
            expectedAngle,
            $"{speedKmh} km/h needle"
        );
    }

    static void ValidateSensorState(
        EnemySensorUI enemySensorUI,
        EnemyProximitySensor enemyProximitySensor,
        Transform targetTransform,
        Image safeFrameImage,
        Image emergencyFrameImage,
        Image safeGaugeImage,
        Image emergencyGaugeImage,
        Image alertImage,
        bool hasTarget,
        float distance,
        EnemyProximityLevel level,
        float expectedFill,
        bool isExpectedAlertVisible,
        bool isExpectedDanger
    )
    {
        SetPrivateField(enemyProximitySensor, "target", hasTarget ? targetTransform : null);
        SetPrivateField(enemyProximitySensor, "currentDistanceMeters", distance);
        SetPrivateField(enemyProximitySensor, "currentLevel", level);
        enemySensorUI.SetSensor(enemyProximitySensor);

        Text distanceText = GetReference<Text>(enemySensorUI, "_distanceText");
        Text requiredSpeedText = GetReference<Text>(enemySensorUI, "_requiredSpeedText");
        AssertColor(
            distanceText.color,
            requiredSpeedText.color,
            $"distance/required-speed color at {distance} m"
        );

        AssertApproximately(safeGaugeImage.fillAmount, expectedFill, $"safe gauge at {distance} m");
        AssertApproximately(
            emergencyGaugeImage.fillAmount,
            expectedFill,
            $"emergency gauge at {distance} m"
        );
        if (safeFrameImage.gameObject.activeSelf == isExpectedDanger ||
            emergencyFrameImage.gameObject.activeSelf != isExpectedDanger ||
            alertImage.gameObject.activeSelf != isExpectedAlertVisible)
        {
            throw new InvalidOperationException(
                $"Unexpected EnemySensor state at {distance} m: " +
                $"danger={isExpectedDanger}, alert={isExpectedAlertVisible}."
            );
        }
    }

    static GameObject CreateRoot()
    {
        GameObject root = new GameObject(
            "GameplayHud",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(CanvasGroup),
            typeof(EnemyProximitySensor),
            typeof(GameplayHudView)
        );
        root.layer = LayerMask.NameToLayer("UI");

        Canvas hudCanvas = root.GetComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.pixelPerfect = false;
        hudCanvas.sortingOrder = 10;

        CanvasScaler canvasScaler = root.GetComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = 0.5f;
        canvasScaler.referencePixelsPerUnit = 100f;

        CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        RectTransform rectTransform = root.GetComponent<RectTransform>();
        Stretch(rectTransform);
        return root;
    }

    static SpeedUI BuildSpeedometer(Transform parent)
    {
        GameObject root = CreateWidgetRoot("Speedometer", parent, typeof(SpeedUI));
        RectTransform rootRectTransform = root.GetComponent<RectTransform>();
        ConfigureRect(
            rootRectTransform,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-SAFE_AREA_MARGIN_PX, SAFE_AREA_MARGIN_PX),
            new Vector2(420f, 420f)
        );

        Image meterBaseImage = CreateImage(
            root.transform,
            "MeterBase",
            LoadSprite("meter_ui_base.png")
        );
        Stretch(meterBaseImage.rectTransform);
        meterBaseImage.preserveAspect = true;
        meterBaseImage.material = LoadSpeedometerFrameMaterial();
        meterBaseImage.color = Color.black;

        Image needleImage = CreateImage(root.transform, "Needle", LoadSprite("meter_ui_hari.png"));
        ConfigureRect(
            needleImage.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.503f, 0.486f),
            Vector2.zero,
            new Vector2(420f, 420f)
        );
        needleImage.preserveAspect = true;

        Text speedReadoutText = CreateText(
            root.transform,
            "SpeedReadout",
            "0<size=22> km/h</size>",
            58f,
            FontStyle.Bold,
            Color.black
        );
        SetNormalizedRect(
            speedReadoutText.rectTransform,
            new Vector2(0.10f, 0.15f),
            new Vector2(0.53f, 0.32f)
        );
        speedReadoutText.alignment = TextAnchor.MiddleCenter;
        speedReadoutText.supportRichText = true;
        speedReadoutText.resizeTextForBestFit = false;

        SpeedUI speedUI = root.GetComponent<SpeedUI>();
        SetReference(speedUI, "_meterBaseImage", meterBaseImage);
        SetReference(speedUI, "_needleRectTransform", needleImage.rectTransform);
        SetReference(speedUI, "_speedReadoutText", speedReadoutText);
        return speedUI;
    }

    static EnemySensorUI BuildDistancePanel(Transform parent)
    {
        GameObject root = CreateWidgetRoot("DistancePanel", parent, typeof(EnemySensorUI));
        RectTransform rootRectTransform = root.GetComponent<RectTransform>();
        ConfigureRect(
            rootRectTransform,
            Vector2.one,
            Vector2.one,
            Vector2.one,
            new Vector2(-SAFE_AREA_MARGIN_PX, -SAFE_AREA_MARGIN_PX),
            new Vector2(489f, 252f)
        );

        Image backgroundImage = CreateImage(
            root.transform,
            "Background",
            LoadSprite("background.png")
        );
        Stretch(backgroundImage.rectTransform);

        Image safeFrameImage = CreateImage(root.transform, "SafeFrame", LoadSprite("frame_safe.png"));
        Stretch(safeFrameImage.rectTransform);

        Image emergencyFrameImage = CreateImage(
            root.transform,
            "EmergencyFrame",
            LoadSprite("frame_emergency.png")
        );
        Stretch(emergencyFrameImage.rectTransform);
        emergencyFrameImage.gameObject.SetActive(false);

        Color labelChipColor = new Color(0.015f, 0.018f, 0.022f, 0.98f);
        CreateLabelChip(
            root.transform,
            "DistanceLabelChip",
            new Vector2(0.05f, 0.835f),
            new Vector2(0.32f, 0.965f),
            labelChipColor
        );
        CreateLabelChip(
            root.transform,
            "RequiredSpeedLabelChip",
            new Vector2(0.05f, 0.215f),
            new Vector2(0.35f, 0.355f),
            labelChipColor
        );
        CreateLabelChip(
            root.transform,
            "BreakStatusLabelChip",
            new Vector2(0.515f, 0.215f),
            new Vector2(0.95f, 0.355f),
            labelChipColor
        );

        Text distanceLabelText = CreateText(
            root.transform,
            "DistanceLabel",
            "敵までの距離",
            18f,
            FontStyle.Bold,
            Color.white
        );
        SetNormalizedRect(
            distanceLabelText.rectTransform,
            new Vector2(0.065f, 0.835f),
            new Vector2(0.31f, 0.965f)
        );
        distanceLabelText.alignment = TextAnchor.MiddleLeft;

        Text requiredSpeedLabelText = CreateText(
            root.transform,
            "RequiredSpeedLabel",
            "必要な速度",
            18f,
            FontStyle.Bold,
            Color.white
        );
        SetNormalizedRect(
            requiredSpeedLabelText.rectTransform,
            new Vector2(0.065f, 0.215f),
            new Vector2(0.34f, 0.355f)
        );
        requiredSpeedLabelText.alignment = TextAnchor.MiddleLeft;

        Text breakStatusLabelText = CreateText(
            root.transform,
            "BreakStatusLabel",
            "衝撃波・壁の破壊判定",
            18f,
            FontStyle.Bold,
            Color.white
        );
        SetNormalizedRect(
            breakStatusLabelText.rectTransform,
            new Vector2(0.53f, 0.215f),
            new Vector2(0.94f, 0.355f)
        );
        breakStatusLabelText.alignment = TextAnchor.MiddleLeft;

        GameObject gaugeRoot = CreateRectObject(root.transform, "GaugeRoot");
        SetNormalizedRect(
            gaugeRoot.GetComponent<RectTransform>(),
            new Vector2(0.105f, 0.455f),
            new Vector2(0.895f, 0.525f)
        );

        Image safeGaugeImage = CreateImage(
            gaugeRoot.transform,
            "SafeGauge",
            LoadSprite("gage_blue.png")
        );
        ConfigureFilledImage(
            safeGaugeImage,
            Image.FillMethod.Horizontal,
            (int)Image.OriginHorizontal.Left
        );
        Stretch(safeGaugeImage.rectTransform);

        Image emergencyGaugeImage = CreateImage(
            gaugeRoot.transform,
            "EmergencyGauge",
            LoadSprite("gage_red.png")
        );
        ConfigureFilledImage(
            emergencyGaugeImage,
            Image.FillMethod.Horizontal,
            (int)Image.OriginHorizontal.Left
        );
        Stretch(emergencyGaugeImage.rectTransform);
        emergencyGaugeImage.gameObject.SetActive(false);

        Image safeArrowImage = CreateImage(
            gaugeRoot.transform,
            "SafeArrow",
            LoadSprite("arrow_blue.png")
        );
        ConfigureRect(
            safeArrowImage.rectTransform,
            new Vector2(0.02f, 0.5f),
            new Vector2(0.02f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(14f, 16f)
        );
        safeArrowImage.preserveAspect = true;

        Image emergencyArrowImage = CreateImage(
            gaugeRoot.transform,
            "EmergencyArrow",
            LoadSprite("arrow_red.png")
        );
        ConfigureRect(
            emergencyArrowImage.rectTransform,
            new Vector2(0.02f, 0.5f),
            new Vector2(0.02f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(14f, 16f)
        );
        emergencyArrowImage.preserveAspect = true;
        emergencyArrowImage.gameObject.SetActive(false);

        Image alertImage = CreateImage(root.transform, "Alert", LoadSprite("alert_mark.png"));
        ConfigureRect(
            alertImage.rectTransform,
            new Vector2(0.87f, 0.79f),
            new Vector2(0.87f, 0.79f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(47f, 43f)
        );
        alertImage.preserveAspect = true;
        alertImage.gameObject.SetActive(false);

        Text distanceText = CreateText(
            root.transform,
            "DistanceValue",
            "--- m",
            39f,
            FontStyle.Bold,
            Color.white
        );
        SetNormalizedRect(
            distanceText.rectTransform,
            new Vector2(0.06f, 0.68f),
            new Vector2(0.48f, 0.88f)
        );

        Text requiredSpeedText = CreateText(
            root.transform,
            "RequiredSpeedValue",
            "0 km/h",
            28f,
            FontStyle.Bold,
            Color.white
        );
        SetNormalizedRect(
            requiredSpeedText.rectTransform,
            new Vector2(0.06f, 0.08f),
            new Vector2(0.48f, 0.27f)
        );

        Text breakStatusText = CreateText(
            root.transform,
            "BreakStatusValue",
            "破壊不可",
            30f,
            FontStyle.Bold,
            Color.white
        );
        SetNormalizedRect(
            breakStatusText.rectTransform,
            new Vector2(0.52f, 0.08f),
            new Vector2(0.94f, 0.27f)
        );

        EnemySensorUI enemySensorUI = root.GetComponent<EnemySensorUI>();
        SetReference(enemySensorUI, "_safeFrameImage", safeFrameImage);
        SetReference(enemySensorUI, "_emergencyFrameImage", emergencyFrameImage);
        SetReference(enemySensorUI, "_safeGaugeImage", safeGaugeImage);
        SetReference(enemySensorUI, "_emergencyGaugeImage", emergencyGaugeImage);
        SetReference(enemySensorUI, "_safeArrowImage", safeArrowImage);
        SetReference(enemySensorUI, "_emergencyArrowImage", emergencyArrowImage);
        SetReference(enemySensorUI, "_alertImage", alertImage);
        SetReference(enemySensorUI, "_distanceLabelText", distanceLabelText);
        SetReference(enemySensorUI, "_requiredSpeedLabelText", requiredSpeedLabelText);
        SetReference(enemySensorUI, "_breakStatusLabelText", breakStatusLabelText);
        SetReference(enemySensorUI, "_distanceText", distanceText);
        SetReference(enemySensorUI, "_requiredSpeedText", requiredSpeedText);
        SetReference(enemySensorUI, "_breakStatusText", breakStatusText);
        return enemySensorUI;
    }

    static BoostGaugeUI BuildBoostGauge(Transform parent)
    {
        GameObject root = CreateWidgetRoot("BoostGauge", parent, typeof(BoostGaugeUI));
        RectTransform rootRectTransform = root.GetComponent<RectTransform>();
        ConfigureRect(
            rootRectTransform,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, SAFE_AREA_MARGIN_PX),
            new Vector2(600f, 143f)
        );

        HorizontalLayoutGroup layoutGroup = root.AddComponent<HorizontalLayoutGroup>();
        layoutGroup.padding = new RectOffset(0, 0, 0, 0);
        layoutGroup.spacing = 20f;
        layoutGroup.childAlignment = TextAnchor.MiddleCenter;
        layoutGroup.childControlWidth = false;
        layoutGroup.childControlHeight = false;
        layoutGroup.childForceExpandWidth = false;
        layoutGroup.childForceExpandHeight = false;

        GameObject templateObject = new GameObject(
            "BoostChargeTemplate",
            typeof(RectTransform),
            typeof(LayoutElement),
            typeof(BoostChargeIconView)
        );
        templateObject.layer = LayerMask.NameToLayer("UI");
        templateObject.transform.SetParent(root.transform, false);
        RectTransform templateRectTransform = templateObject.GetComponent<RectTransform>();
        ConfigureRect(
            templateRectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(70f, 143f)
        );
        LayoutElement templateLayoutElement = templateObject.GetComponent<LayoutElement>();
        templateLayoutElement.minWidth = 70f;
        templateLayoutElement.preferredWidth = 70f;
        templateLayoutElement.minHeight = 143f;
        templateLayoutElement.preferredHeight = 143f;

        Image inactiveFillImage = CreateImage(
            templateObject.transform,
            "InactiveFill",
            LoadSprite("boost_ui_03.png")
        );
        SetNormalizedRect(
            inactiveFillImage.rectTransform,
            new Vector2(0.025f, 0.03f),
            new Vector2(0.975f, 0.88f)
        );
        inactiveFillImage.preserveAspect = true;

        Image activeFillImage = CreateImage(
            templateObject.transform,
            "ActiveFill",
            LoadSprite("boost_ui_02.png")
        );
        SetNormalizedRect(
            activeFillImage.rectTransform,
            new Vector2(0.025f, 0.03f),
            new Vector2(0.975f, 0.88f)
        );
        activeFillImage.preserveAspect = true;

        Image frameImage = CreateImage(
            templateObject.transform,
            "Frame",
            LoadSprite("boost_ui_01.png")
        );
        Stretch(frameImage.rectTransform);
        frameImage.preserveAspect = true;

        BoostChargeIconView chargeTemplateView = templateObject.GetComponent<BoostChargeIconView>();
        SetReference(chargeTemplateView, "_activeFillImage", activeFillImage);
        templateObject.SetActive(false);

        BoostGaugeUI boostGaugeUI = root.GetComponent<BoostGaugeUI>();
        SetReference(boostGaugeUI, "_chargeContainerRectTransform", rootRectTransform);
        SetReference(boostGaugeUI, "_chargeTemplateView", chargeTemplateView);
        return boostGaugeUI;
    }

    static GameObject CreateWidgetRoot(string name, Transform parent, Type componentType)
    {
        GameObject root = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasGroup),
            componentType
        );
        root.layer = LayerMask.NameToLayer("UI");
        root.transform.SetParent(parent, false);

        CanvasGroup group = root.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        return root;
    }

    static GameObject CreateRectObject(Transform parent, string name)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = LayerMask.NameToLayer("UI");
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    static Image CreateImage(Transform parent, string name, Sprite sprite)
    {
        GameObject gameObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        gameObject.layer = LayerMask.NameToLayer("UI");
        gameObject.transform.SetParent(parent, false);

        Image image = gameObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        image.raycastTarget = false;
        image.maskable = false;
        return image;
    }

    static Image CreateLabelChip(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color color
    )
    {
        Image chip = CreateImage(parent, name, null);
        chip.color = color;
        SetNormalizedRect(chip.rectTransform, anchorMin, anchorMax);
        return chip;
    }

    static Text CreateText(
        Transform parent,
        string name,
        string value,
        float fontSize,
        FontStyle style,
        Color color
    )
    {
        GameObject gameObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text)
        );
        gameObject.layer = LayerMask.NameToLayer("UI");
        gameObject.transform.SetParent(parent, false);

        Text text = gameObject.GetComponent<Text>();
        text.text = value;
        text.fontSize = Mathf.RoundToInt(fontSize);
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.RoundToInt(Mathf.Max(12f, fontSize * 0.5f));
        text.resizeTextMaxSize = Mathf.RoundToInt(fontSize);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        text.maskable = false;

        return text;
    }

    static void ConfigureFilledImage(Image image, Image.FillMethod method, int origin)
    {
        image.type = Image.Type.Filled;
        image.fillMethod = method;
        image.fillOrigin = origin;
        image.fillClockwise = true;
        image.fillAmount = 0f;
    }

    static void ConfigureTextureImports()
    {
        for (int i = 0; i < _textureNames.Length; i++)
        {
            string assetPath = TEXTURE_FOLDER + "/" + _textureNames[i];
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Missing designer texture: {assetPath}");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = _textureNames[i].StartsWith("meter_ui_", StringComparison.Ordinal)
                ? 1024
                : 2048;
            importer.SaveAndReimport();
        }
    }

    static Sprite LoadSprite(string fileName)
    {
        string assetPath = TEXTURE_FOLDER + "/" + fileName;
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
        {
            throw new InvalidOperationException($"Designer sprite did not import correctly: {assetPath}");
        }

        return sprite;
    }

    static Material LoadSpeedometerFrameMaterial()
    {
        Shader shader = Shader.Find(SPEEDOMETER_FRAME_SHADER_NAME);
        if (shader == null)
        {
            throw new InvalidOperationException(
                $"Missing speedometer frame shader: {SPEEDOMETER_FRAME_SHADER_NAME}"
            );
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(
            SPEEDOMETER_FRAME_MATERIAL_PATH
        );
        if (material == null)
        {
            EnsureAssetFolder(SPEEDOMETER_FRAME_MATERIAL_FOLDER);
            material = new Material(shader) { name = "SpeedometerFrameTint" };
            AssetDatabase.CreateAsset(material, SPEEDOMETER_FRAME_MATERIAL_PATH);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
            EditorUtility.SetDirty(material);
        }

        return material;
    }

    static void ValidatePrefab()
    {
        GameplayHudView gameplayHudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH)
            ?.GetComponent<GameplayHudView>();
        if (gameplayHudPrefab == null || !gameplayHudPrefab.IsConfigured)
        {
            throw new InvalidOperationException("GameplayHud prefab is missing required view bindings.");
        }

        GameplayHudView resourcesGameplayHudPrefab = Resources.Load<GameplayHudView>(
            GameplayHudView.RESOURCE_PATH
        );
        if (resourcesGameplayHudPrefab != gameplayHudPrefab)
        {
            throw new InvalidOperationException(
                $"GameplayHud is not loadable from Resources/{GameplayHudView.RESOURCE_PATH}.prefab."
            );
        }

        ValidateSafeAreaLayout(gameplayHudPrefab);

        Canvas hudCanvas = gameplayHudPrefab.GetComponent<Canvas>();
        CanvasScaler canvasScaler = gameplayHudPrefab.GetComponent<CanvasScaler>();
        if (hudCanvas == null ||
            hudCanvas.renderMode != RenderMode.ScreenSpaceOverlay ||
            canvasScaler == null ||
            canvasScaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
            canvasScaler.referenceResolution != new Vector2(1920f, 1080f))
        {
            throw new InvalidOperationException("GameplayHud canvas/scaler configuration is invalid.");
        }

        Graphic[] graphics = gameplayHudPrefab.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            if (graphics[i].raycastTarget)
            {
                throw new InvalidOperationException(
                    $"Passive HUD graphic unexpectedly receives raycasts: {graphics[i].name}"
                );
            }
        }
    }

    static void ValidateSafeAreaLayout(GameplayHudView gameplayHudPrefab)
    {
        RectTransform speedometerRectTransform = gameplayHudPrefab.transform.Find(
            "Speedometer"
        ) as RectTransform;
        RectTransform distancePanelRectTransform = gameplayHudPrefab.transform.Find(
            "DistancePanel"
        ) as RectTransform;
        RectTransform boostGaugeRectTransform = gameplayHudPrefab.transform.Find(
            "BoostGauge"
        ) as RectTransform;
        if (speedometerRectTransform == null ||
            distancePanelRectTransform == null ||
            boostGaugeRectTransform == null)
        {
            throw new InvalidOperationException("Gameplay HUD widget RectTransform is missing.");
        }

        SpeedUI speedUI = speedometerRectTransform.GetComponent<SpeedUI>();
        RectTransform needleRectTransform = GetReference<RectTransform>(
            speedUI,
            "_needleRectTransform"
        );
        AssertVector2(
            speedometerRectTransform.anchorMin,
            new Vector2(1f, 0f),
            "Speedometer anchorMin"
        );
        AssertVector2(
            speedometerRectTransform.anchorMax,
            new Vector2(1f, 0f),
            "Speedometer anchorMax"
        );
        AssertVector2(
            speedometerRectTransform.pivot,
            new Vector2(1f, 0f),
            "Speedometer pivot"
        );
        AssertVector2(
            speedometerRectTransform.anchoredPosition,
            new Vector2(-SAFE_AREA_MARGIN_PX, SAFE_AREA_MARGIN_PX),
            "Speedometer anchoredPosition"
        );
        AssertVector2(
            speedometerRectTransform.sizeDelta,
            new Vector2(420f, 420f),
            "Speedometer size"
        );
        AssertVector2(needleRectTransform.sizeDelta, new Vector2(420f, 420f), "Needle size");

        AssertVector2(distancePanelRectTransform.anchorMin, Vector2.one, "DistancePanel anchorMin");
        AssertVector2(distancePanelRectTransform.anchorMax, Vector2.one, "DistancePanel anchorMax");
        AssertVector2(distancePanelRectTransform.pivot, Vector2.one, "DistancePanel pivot");
        AssertVector2(
            distancePanelRectTransform.anchoredPosition,
            new Vector2(-SAFE_AREA_MARGIN_PX, -SAFE_AREA_MARGIN_PX),
            "DistancePanel anchoredPosition"
        );
        AssertVector2(
            distancePanelRectTransform.sizeDelta,
            new Vector2(489f, 252f),
            "DistancePanel size"
        );

        AssertVector2(
            boostGaugeRectTransform.anchorMin,
            new Vector2(0.5f, 0f),
            "BoostGauge anchorMin"
        );
        AssertVector2(
            boostGaugeRectTransform.anchorMax,
            new Vector2(0.5f, 0f),
            "BoostGauge anchorMax"
        );
        AssertVector2(
            boostGaugeRectTransform.pivot,
            new Vector2(0.5f, 0f),
            "BoostGauge pivot"
        );
        AssertVector2(
            boostGaugeRectTransform.anchoredPosition,
            new Vector2(0f, SAFE_AREA_MARGIN_PX),
            "BoostGauge anchoredPosition"
        );
        AssertVector2(
            boostGaugeRectTransform.sizeDelta,
            new Vector2(600f, 143f),
            "BoostGauge size"
        );
    }

    static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException(
                $"Serialized field {target.GetType().Name}.{propertyName} was not found."
            );
        }

        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    static T GetReference<T>(UnityEngine.Object target, string propertyName)
        where T : UnityEngine.Object
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        T value = property != null ? property.objectReferenceValue as T : null;
        if (value == null)
        {
            throw new InvalidOperationException(
                $"Serialized reference {target.GetType().Name}.{propertyName} is missing."
            );
        }

        return value;
    }

    static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        if (field == null)
        {
            throw new InvalidOperationException(
                $"Private field {target.GetType().Name}.{fieldName} was not found."
            );
        }

        field.SetValue(target, value);
    }

    static void InvokePrivateMethod(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        if (method == null)
        {
            throw new InvalidOperationException(
                $"Private method {target.GetType().Name}.{methodName} was not found."
            );
        }

        method.Invoke(target, null);
    }

    static void AssertApproximately(float actual, float expected, string label)
    {
        if (!Mathf.Approximately(actual, expected))
        {
            throw new InvalidOperationException(
                $"Unexpected {label}: expected {expected}, got {actual}."
            );
        }
    }

    static void AssertVector2(Vector2 actual, Vector2 expected, string label)
    {
        if ((actual - expected).sqrMagnitude > 0.0001f)
        {
            throw new InvalidOperationException(
                $"Unexpected {label}: expected {expected}, got {actual}."
            );
        }
    }

    static void AssertColor(Color actual, Color expected, string label)
    {
        float maximumDifference = Mathf.Max(
            Mathf.Abs(actual.r - expected.r),
            Mathf.Abs(actual.g - expected.g),
            Mathf.Abs(actual.b - expected.b),
            Mathf.Abs(actual.a - expected.a)
        );
        if (maximumDifference > 0.001f)
        {
            throw new InvalidOperationException(
                $"Unexpected {label}: expected {expected}, got {actual}."
            );
        }
    }

    static void AssertAngle(float actual, float expected, string label)
    {
        if (Mathf.Abs(Mathf.DeltaAngle(actual, expected)) > 0.1f)
        {
            throw new InvalidOperationException(
                $"Unexpected {label}: expected {expected}, got {actual}."
            );
        }
    }

    static void ConfigureRect(
        RectTransform rectTransform,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta
    )
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;
        rectTransform.localScale = Vector3.one;
        rectTransform.localRotation = Quaternion.identity;
    }

    static void SetNormalizedRect(
        RectTransform rectTransform,
        Vector2 anchorMin,
        Vector2 anchorMax
    )
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        rectTransform.localScale = Vector3.one;
        rectTransform.localRotation = Quaternion.identity;
    }

    static void Stretch(RectTransform rectTransform)
    {
        SetNormalizedRect(rectTransform, Vector2.zero, Vector2.one);
    }

    static void EnsureAssetFolder(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }
}
