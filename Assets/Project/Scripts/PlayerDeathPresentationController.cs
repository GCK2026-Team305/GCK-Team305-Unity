using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class PlayerDeathPresentationController : MonoBehaviour
{
    const float MIN_SEQUENCE_DURATION = 1f;
    const float MAX_SEQUENCE_DURATION = 3f;

    [Header("Timing")]
    [SerializeField, Min(MIN_SEQUENCE_DURATION)] float _sequenceDuration = 2.8f;
    [SerializeField, Min(0f)] float _effectLifetime = 4f;

    [Header("Bike Physics")]
    [FormerlySerializedAs("_deathVelocityChange")]
    [SerializeField] Vector3 _bikeVelocityChange = new Vector3(-5f, 8f, 7f);
    [FormerlySerializedAs("_deathAngularVelocity")]
    [SerializeField] Vector3 _bikeAngularVelocity = new Vector3(8f, 2f, -6f);
    [FormerlySerializedAs("_disableWheelCollidersOnDeath")]
    [SerializeField] bool _isDisablingWheelCollidersOnDeath = true;

    [Header("Rider Ragdoll")]
    [SerializeField] Transform _riderRoot;
    [SerializeField] Animator _riderAnimator;
    [SerializeField] string _riderRootName = "PlayerArmature";
    [FormerlySerializedAs("_createRuntimeRagdoll")]
    [SerializeField] bool _isRuntimeRagdollEnabled = true;
    [SerializeField] Vector3 _riderVelocityChange = new Vector3(0f, 14f, 12f);
    [SerializeField] Vector3 _riderAngularVelocity = new Vector3(6f, 4f, -3f);
    [SerializeField, Min(1f)] float _riderTotalMass = 65f;
    [SerializeField, Min(0.01f)] float _ragdollBaseRadius = 0.08f;
    [SerializeField, Range(0.1f, 1f)] float _ragdollColliderLengthScale = 0.65f;

    [Header("Effect")]
    [SerializeField] GameObject _explosionEffectPrefab;
    [SerializeField, Min(0.1f)] float _explosionScale = 4f;
    [SerializeField, Range(0.1f, 2f)] float _explosionPlaybackSpeed = 0.6f;
    [SerializeField] Vector3 _explosionLocalOffset = new Vector3(0f, 0.35f, 0f);
    [SerializeField, Range(0f, 1f)] float _impactPositionWeight = 0.35f;
    [FormerlySerializedAs("_spawnExplosionCoreFill")]
    [SerializeField] bool _isExplosionCoreFillEnabled = true;
    [SerializeField, Min(0.1f)] float _explosionCoreFillScale = 1.1f;
    [SerializeField, Min(0.1f)] float _explosionCoreFillDuration = 1.35f;

    [Header("Camera")]
    [FormerlySerializedAs("_focusCameraOnRider")]
    [SerializeField] bool _isCameraFocusOnRiderEnabled = true;
    [SerializeField] Vector3 _cameraFollowOffset = new Vector3(0f, 2.1f, -5.5f);
    [SerializeField, Min(0f)] float _cameraFollowSmooth = 12f;
    [SerializeField, Min(0f)] float _cameraShakeDuration = 0.45f;
    [SerializeField, Min(0f)] float _cameraShakeStrength = 0.18f;

    [Header("UI")]
    [SerializeField] string _zeroSpeedReasonText = "速度不足";
    [SerializeField] string _lowSpeedEnemyContactReasonText = "速度不足で接触";

    Rigidbody _rb;
    BikeController _bikeController;
    BikeBoostStack _bikeBoostStack;
    ShockwaveAuraView _shockwaveAuraView;
    Animator[] _animators;
    WheelCollider[] _wheelColliders;
    BikeRiderPoseController _riderPoseController;
    bool _isPlaying;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _bikeController = GetComponent<BikeController>();
        _bikeBoostStack = GetComponent<BikeBoostStack>();
        _shockwaveAuraView = GetComponent<ShockwaveAuraView>();
        _animators = GetComponentsInChildren<Animator>(true);
        _wheelColliders = GetComponentsInChildren<WheelCollider>(true);
        // 明示参照を優先し、旧シーンだけ名前検索へフォールバックする。
        if (_riderRoot == null)
        {
            _riderRoot = FindChildByName(transform, _riderRootName);
        }
        if (_riderAnimator == null && _riderRoot != null)
        {
            _riderAnimator = _riderRoot.GetComponentInChildren<Animator>(true);
        }
        if (_riderRoot != null)
        {
            _riderPoseController = _riderRoot.GetComponentInChildren<BikeRiderPoseController>(true);
        }
    }

    public bool TryPlay(DeathCauseType deathCauseType, string gameOverSceneName, Vector3 impactSourcePosition)
    {
        if (_isPlaying)
        {
            return true;
        }

        if (string.IsNullOrEmpty(gameOverSceneName))
        {
            return false;
        }

        _isPlaying = true;
        StartCoroutine(PlayRoutine(deathCauseType, gameOverSceneName, impactSourcePosition));
        return true;
    }

    IEnumerator PlayRoutine(DeathCauseType deathCauseType, string gameOverSceneName, Vector3 impactSourcePosition)
    {
        DisableGameplayComponents();
        Transform cameraTarget = PrepareRiderRagdoll();
        ApplyBikeDeathImpulse();
        SpawnExplosionEffect(impactSourcePosition);

        Canvas canvas = CreatePresentationCanvas();
        Image flashImage = CreateScreenImage(canvas.transform, "DeathFlash", Color.white);
        Image fadeImage = CreateScreenImage(canvas.transform, "DeathFade", Color.clear);
        Image reasonPanel = CreateReasonPanel(canvas.transform);
        Text reasonText = CreateReasonText(canvas.transform, GetReasonText(deathCauseType));

        Camera targetCamera = FindPresentationCamera();
        if (targetCamera != null)
        {
            if (_isCameraFocusOnRiderEnabled && cameraTarget != null)
            {
                StartCoroutine(FollowCameraRoutine(targetCamera, cameraTarget, Mathf.Clamp(_sequenceDuration, MIN_SEQUENCE_DURATION, MAX_SEQUENCE_DURATION)));
            }
            else
            {
                StartCoroutine(ShakeCameraRoutine(targetCamera));
            }
        }

        float duration = Mathf.Clamp(_sequenceDuration, MIN_SEQUENCE_DURATION, MAX_SEQUENCE_DURATION);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            UpdatePresentationUi(flashImage, fadeImage, reasonPanel, reasonText, progress);
            yield return null;
        }

        GameOverSceneLoader.TryLoad(gameOverSceneName);
    }

    void DisableGameplayComponents()
    {
        SetComponentEnabled(_bikeController, false);
        SetComponentEnabled(_bikeBoostStack, false);
        SetComponentEnabled(_shockwaveAuraView, false);
        // Animatorより先にIKを止め、死亡フレームで姿勢制御とRagdoll物理を競合させない。
        _riderPoseController?.PrepareForRagdoll();

        if (_animators != null)
        {
            for (int i = 0; i < _animators.Length; i++)
            {
                SetComponentEnabled(_animators[i], false);
            }
        }

        if (!_isDisablingWheelCollidersOnDeath || _wheelColliders == null)
        {
            return;
        }

        for (int i = 0; i < _wheelColliders.Length; i++)
        {
            if (_wheelColliders[i] != null)
            {
                _wheelColliders[i].enabled = false;
            }
        }
    }

    static void SetComponentEnabled(Behaviour component, bool isEnabled)
    {
        if (component != null)
        {
            component.enabled = isEnabled;
        }
    }

    Transform PrepareRiderRagdoll()
    {
        if (_riderRoot == null)
        {
            return transform;
        }

        Vector3 inheritedVelocity = _rb != null ? _rb.linearVelocity : Vector3.zero;
        _riderRoot.SetParent(null, true);

        DisableRiderControlComponents(_riderRoot);

        Transform focusTarget = _riderRoot;
        if (_isRuntimeRagdollEnabled)
        {
            // Humanoid Avatar経由で解決し、旧Enemy用の名前検索はBuild内部で維持する。
            RuntimeHumanoidRagdoll.BuildResult ragdoll = RuntimeHumanoidRagdoll.Build(
                _riderAnimator,
                _riderRoot,
                _riderTotalMass,
                _ragdollBaseRadius,
                _ragdollColliderLengthScale,
                default);
            focusTarget = ragdoll.FocusTarget;
            ApplyRiderImpulse(ragdoll.Bodies, inheritedVelocity);
        }

        return focusTarget != null ? focusTarget : _riderRoot;
    }

    static void DisableRiderControlComponents(Transform riderRoot)
    {
        Behaviour[] behaviours = riderRoot.GetComponentsInChildren<Behaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null)
            {
                behaviours[i].enabled = false;
            }
        }

        CharacterController[] characterControllers = riderRoot.GetComponentsInChildren<CharacterController>(true);
        for (int i = 0; i < characterControllers.Length; i++)
        {
            if (characterControllers[i] != null)
            {
                characterControllers[i].enabled = false;
            }
        }
    }

    void ApplyRiderImpulse(Rigidbody[] ragdollBodies, Vector3 inheritedVelocity)
    {
        if (ragdollBodies == null || ragdollBodies.Length == 0)
        {
            return;
        }

        Vector3 velocityChange = Vector3.up * _riderVelocityChange.y +
            transform.right * _riderVelocityChange.x +
            transform.forward * _riderVelocityChange.z;
        Vector3 angularVelocity = transform.TransformDirection(_riderAngularVelocity);

        for (int i = 0; i < ragdollBodies.Length; i++)
        {
            Rigidbody body = ragdollBodies[i];
            if (body == null)
            {
                continue;
            }

            body.linearVelocity = inheritedVelocity;
            body.AddForce(velocityChange, ForceMode.VelocityChange);
            body.angularVelocity = angularVelocity;
        }
    }

    void ApplyBikeDeathImpulse()
    {
        if (_rb == null)
        {
            return;
        }

        Vector3 velocityChange = Vector3.up * _bikeVelocityChange.y +
            transform.right * _bikeVelocityChange.x +
            transform.forward * _bikeVelocityChange.z;
        Vector3 angularVelocity = transform.TransformDirection(_bikeAngularVelocity);

        _rb.maxAngularVelocity = Mathf.Max(_rb.maxAngularVelocity, angularVelocity.magnitude);
        _rb.AddForce(velocityChange, ForceMode.VelocityChange);
        _rb.angularVelocity = angularVelocity;
    }

    void SpawnExplosionEffect(Vector3 impactSourcePosition)
    {
        if (_explosionEffectPrefab == null)
        {
            return;
        }

        Vector3 basePosition = transform.position + transform.TransformVector(_explosionLocalOffset);
        Vector3 impactOffset = impactSourcePosition - transform.position;
        if (impactOffset.sqrMagnitude > 0.01f)
        {
            basePosition = Vector3.Lerp(basePosition, impactSourcePosition + Vector3.up * _explosionLocalOffset.y, _impactPositionWeight);
        }

        GameObject effect = Instantiate(_explosionEffectPrefab, basePosition, Quaternion.identity);
        effect.transform.localScale *= _explosionScale;
        SlowExplosionPlayback(effect);
        SpawnExplosionCoreFill(basePosition, _explosionScale);
        Destroy(effect, Mathf.Max(_effectLifetime, _sequenceDuration));
    }

    void SpawnExplosionCoreFill(Vector3 position, float effectScale)
    {
        if (!_isExplosionCoreFillEnabled)
        {
            return;
        }

        float scale = Mathf.Max(0.1f, effectScale * _explosionCoreFillScale);
        float duration = Mathf.Max(0.1f, _explosionCoreFillDuration);
        GameObject fillRoot = new GameObject("DeathExplosionCoreFill");
        fillRoot.transform.position = position + Vector3.up * 0.45f;

        ParticleSystem fireFill = CreateExplosionFillParticles(
            fillRoot.transform,
            "CoreFireFill",
            scale,
            duration,
            20,
            new Color(1f, 0.88f, 0.28f, 0.95f),
            new Color(1f, 0.25f, 0.04f, 0.78f),
            0.22f,
            0.35f,
            0.12f,
            0.45f,
            0.85f,
            1.35f,
            true);

        ParticleSystem smokeFill = CreateExplosionFillParticles(
            fillRoot.transform,
            "CoreSmokeFill",
            scale,
            duration * 1.25f,
            14,
            new Color(0.16f, 0.13f, 0.11f, 0.72f),
            new Color(0.38f, 0.31f, 0.24f, 0.56f),
            0.32f,
            0.6f,
            0.06f,
            0.24f,
            0.75f,
            1.5f,
            false);

        Light flashLight = fillRoot.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = new Color(1f, 0.62f, 0.2f);
        flashLight.range = 2.6f * scale;
        flashLight.intensity = 4.5f;

        fireFill.Play();
        smokeFill.Play();
        StartCoroutine(FadeExplosionLightRoutine(flashLight, duration));
        Destroy(fillRoot, Mathf.Max(duration * 1.4f, _sequenceDuration));
    }

    static ParticleSystem CreateExplosionFillParticles(
        Transform parent,
        string objectName,
        float scale,
        float duration,
        short burstCount,
        Color startColorMin,
        Color startColorMax,
        float shapeRadius,
        float startLifetime,
        float speedMin,
        float speedMax,
        float sizeMin,
        float sizeMax,
        bool isAdditive)
    {
        GameObject particleObject = new GameObject(objectName);
        particleObject.SetActive(false);
        particleObject.transform.SetParent(parent, false);

        ParticleSystem particleSystem = particleObject.AddComponent<ParticleSystem>();
        particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particleSystem.main;
        main.duration = duration;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = burstCount * 2;
        main.startLifetime = new ParticleSystem.MinMaxCurve(startLifetime * 0.72f, startLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin * scale, speedMax * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin * scale, sizeMax * scale);
        main.startColor = new ParticleSystem.MinMaxGradient(startColorMin, startColorMax);

        ParticleSystem.EmissionModule emission = particleSystem.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, burstCount) });

        ParticleSystem.ShapeModule shape = particleSystem.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = shapeRadius * scale;
        shape.radiusThickness = 0.65f;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.18f, 1f),
                new Keyframe(1f, 0.62f)));

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient colorGradient = new Gradient();
        colorGradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.08f),
                new GradientAlphaKey(0.65f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = colorGradient;

        ParticleSystem.NoiseModule noise = particleSystem.noise;
        noise.enabled = true;
        noise.strength = 0.45f;
        noise.frequency = 1.4f;
        noise.scrollSpeed = 0.65f;

        ParticleSystemRenderer renderer = particleSystem.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = isAdditive ? 25 : 20;
        Material material = CreateRuntimeParticleMaterial(isAdditive);
        if (material != null)
        {
            renderer.material = material;
        }

        particleObject.SetActive(true);
        return particleSystem;
    }

    static Material CreateRuntimeParticleMaterial(bool isAdditive)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        if (shader == null)
        {
            return null;
        }

        Material material = new Material(shader);
        if (material.HasProperty("_SrcBlend"))
        {
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        }

        if (material.HasProperty("_DstBlend"))
        {
            material.SetFloat(
                "_DstBlend",
                (float)(isAdditive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        }

        if (material.HasProperty("_ZWrite"))
        {
            material.SetFloat("_ZWrite", 0f);
        }

        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
        }

        material.renderQueue = isAdditive ? 3100 : 3000;
        return material;
    }

    static IEnumerator FadeExplosionLightRoutine(Light light, float duration)
    {
        if (light == null)
        {
            yield break;
        }

        float initialIntensity = light.intensity;
        float elapsed = 0f;
        while (light != null && elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            light.intensity = Mathf.Lerp(initialIntensity, 0f, progress * progress);
            yield return null;
        }

        if (light != null)
        {
            light.intensity = 0f;
        }
    }

    void SlowExplosionPlayback(GameObject effect)
    {
        float playbackSpeed = Mathf.Clamp(_explosionPlaybackSpeed, 0.1f, 2f);

        Animation[] animations = effect.GetComponentsInChildren<Animation>(true);
        for (int i = 0; i < animations.Length; i++)
        {
            Animation animation = animations[i];
            if (animation == null)
            {
                continue;
            }

            foreach (AnimationState state in animation)
            {
                state.speed *= playbackSpeed;
            }
        }

        ParticleSystem[] particleSystems = effect.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem particleSystem = particleSystems[i];
            if (particleSystem == null)
            {
                continue;
            }

            ParticleSystem.MainModule main = particleSystem.main;
            main.simulationSpeed *= playbackSpeed;
        }
    }

    static Camera FindPresentationCamera()
    {
        if (Camera.main != null)
        {
            return Camera.main;
        }

        return FindFirstObjectByType<Camera>();
    }

    IEnumerator ShakeCameraRoutine(Camera targetCamera)
    {
        Transform cameraTransform = targetCamera.transform;
        Vector3 baseLocalPosition = cameraTransform.localPosition;
        float duration = Mathf.Max(0f, _cameraShakeDuration);
        float elapsed = 0f;

        while (cameraTransform != null && elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float fade = 1f - Mathf.Clamp01(elapsed / duration);
            Vector3 offset = Random.insideUnitSphere * (_cameraShakeStrength * fade);
            offset.z = 0f;
            cameraTransform.localPosition = baseLocalPosition + offset;
            yield return null;
        }

        if (cameraTransform != null)
        {
            cameraTransform.localPosition = baseLocalPosition;
        }
    }

    IEnumerator FollowCameraRoutine(Camera targetCamera, Transform focusTarget, float duration)
    {
        Transform cameraTransform = targetCamera.transform;
        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = Vector3.forward;
        }

        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        float elapsed = 0f;

        while (cameraTransform != null && focusTarget != null && elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Vector3 targetPosition = focusTarget.position + Vector3.up * 0.6f;
            Vector3 desiredPosition =
                targetPosition +
                right * _cameraFollowOffset.x +
                Vector3.up * _cameraFollowOffset.y +
                forward * _cameraFollowOffset.z;

            float shakeFade = 1f - Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _cameraShakeDuration));
            Vector3 shakeOffset = Random.insideUnitSphere * (_cameraShakeStrength * Mathf.Max(0f, shakeFade));
            desiredPosition += shakeOffset;

            float smooth = Mathf.Max(0f, _cameraFollowSmooth);
            cameraTransform.position = smooth > 0f
                ? Vector3.Lerp(cameraTransform.position, desiredPosition, Time.deltaTime * smooth)
                : desiredPosition;

            Vector3 lookDirection = targetPosition - cameraTransform.position;
            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion desiredRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
                cameraTransform.rotation = smooth > 0f
                    ? Quaternion.Slerp(cameraTransform.rotation, desiredRotation, Time.deltaTime * smooth)
                    : desiredRotation;
            }

            yield return null;
        }
    }

    static Canvas CreatePresentationCanvas()
    {
        GameObject canvasObject = new GameObject("DeathPresentationCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    static Image CreateScreenImage(Transform parent, string objectName, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        RectTransform rectTransform = imageObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Image CreateReasonPanel(Transform parent)
    {
        GameObject panelObject = new GameObject("DeathReasonPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelObject.transform.SetParent(parent, false);

        RectTransform rectTransform = panelObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.34f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.34f);
        rectTransform.sizeDelta = new Vector2(760f, 96f);
        rectTransform.anchoredPosition = Vector2.zero;

        Image image = panelObject.GetComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = false;
        return image;
    }

    static Text CreateReasonText(Transform parent, string reason)
    {
        GameObject textObject = new GameObject("DeathReasonText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
        textObject.transform.SetParent(parent, false);

        RectTransform rectTransform = textObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.34f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.34f);
        rectTransform.sizeDelta = new Vector2(720f, 88f);
        rectTransform.anchoredPosition = Vector2.zero;

        Text text = textObject.GetComponent<Text>();
        text.text = reason;
        text.font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Yu Gothic", "Meiryo", "Arial" }, 64);
        text.fontSize = 64;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.clear;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 32;
        text.resizeTextMaxSize = 64;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        Outline outline = textObject.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        return text;
    }

    static void UpdatePresentationUi(Image flashImage, Image fadeImage, Image reasonPanel, Text reasonText, float progress)
    {
        if (flashImage != null)
        {
            flashImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.18f, 0f, Mathf.Clamp01(progress / 0.06f)));
        }

        if (fadeImage != null)
        {
            float fadeAlpha = Mathf.Lerp(0f, 0.64f, Mathf.Clamp01((progress - 0.58f) / 0.42f));
            fadeImage.color = new Color(0f, 0f, 0f, fadeAlpha);
        }

        if (reasonPanel != null)
        {
            float panelAlpha = Mathf.Lerp(0f, 0.74f, Mathf.Clamp01((progress - 0.12f) / 0.12f));
            reasonPanel.color = new Color(0f, 0f, 0f, panelAlpha);
        }

        if (reasonText != null)
        {
            float textAlpha = Mathf.Clamp01((progress - 0.12f) / 0.12f);
            reasonText.color = new Color(1f, 0.92f, 0.55f, textAlpha);
        }
    }

    string GetReasonText(DeathCauseType deathCauseType)
    {
        return deathCauseType switch
        {
            DeathCauseType.LowSpeedEnemyContact => _lowSpeedEnemyContactReasonText,
            _ => _zeroSpeedReasonText
        };
    }

    void OnValidate()
    {
        _sequenceDuration = Mathf.Clamp(_sequenceDuration, MIN_SEQUENCE_DURATION, MAX_SEQUENCE_DURATION);
        _effectLifetime = Mathf.Max(0f, _effectLifetime);
        _riderTotalMass = Mathf.Max(1f, _riderTotalMass);
        _ragdollBaseRadius = Mathf.Max(0.01f, _ragdollBaseRadius);
        _ragdollColliderLengthScale = Mathf.Clamp(_ragdollColliderLengthScale, 0.1f, 1f);
        _explosionScale = Mathf.Max(0.1f, _explosionScale);
        _explosionPlaybackSpeed = Mathf.Clamp(_explosionPlaybackSpeed, 0.1f, 2f);
        _explosionCoreFillScale = Mathf.Max(0.1f, _explosionCoreFillScale);
        _explosionCoreFillDuration = Mathf.Max(0.1f, _explosionCoreFillDuration);
        _cameraFollowSmooth = Mathf.Max(0f, _cameraFollowSmooth);
        _cameraShakeDuration = Mathf.Max(0f, _cameraShakeDuration);
        _cameraShakeStrength = Mathf.Max(0f, _cameraShakeStrength);
        _impactPositionWeight = Mathf.Clamp01(_impactPositionWeight);
    }

    static Transform FindChildByName(Transform root, string childName)
    {
        if (root == null || string.IsNullOrEmpty(childName))
        {
            return null;
        }

        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            Transform child = children[i];
            if (child != null && child.name == childName)
            {
                return child;
            }
        }

        return null;
    }

}
