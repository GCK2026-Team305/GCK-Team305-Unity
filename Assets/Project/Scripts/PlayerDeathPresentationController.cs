using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class PlayerDeathPresentationController : MonoBehaviour
{
    const float MinSequenceDuration = 1f;
    const float MaxSequenceDuration = 3f;

    [Header("Timing")]
    [SerializeField, Min(MinSequenceDuration)] float _sequenceDuration = 2.8f;
    [SerializeField, Min(0f)] float _effectLifetime = 4f;

    [Header("Bike Physics")]
    [FormerlySerializedAs("_deathVelocityChange")]
    [SerializeField] Vector3 _bikeVelocityChange = new Vector3(-5f, 8f, 7f);
    [FormerlySerializedAs("_deathAngularVelocity")]
    [SerializeField] Vector3 _bikeAngularVelocity = new Vector3(8f, 2f, -6f);
    [SerializeField] bool _disableWheelCollidersOnDeath = true;

    [Header("Rider Ragdoll")]
    [SerializeField] string _riderRootName = "PlayerArmature";
    [SerializeField] bool _createRuntimeRagdoll = true;
    [SerializeField] Vector3 _riderVelocityChange = new Vector3(0f, 14f, 12f);
    [SerializeField] Vector3 _riderAngularVelocity = new Vector3(6f, 4f, -3f);
    [SerializeField, Min(1f)] float _riderTotalMass = 65f;
    [SerializeField, Min(0.01f)] float _ragdollBaseRadius = 0.08f;
    [SerializeField, Range(0.1f, 1f)] float _ragdollColliderLengthScale = 0.65f;

    [Header("Effect")]
    [SerializeField] GameObject _explosionEffectPrefab;
    [SerializeField, Min(0.1f)] float _explosionScale = 4f;
    [SerializeField, Range(0.1f, 2f)] float _explosionPlaybackSpeed = 0.45f;
    [SerializeField] Vector3 _explosionLocalOffset = new Vector3(0f, 0.35f, 0f);
    [SerializeField, Range(0f, 1f)] float _impactPositionWeight = 0.35f;

    [Header("Camera")]
    [SerializeField] bool _focusCameraOnRider = true;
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
    Transform _riderRoot;
    bool _isPlaying;

    readonly List<Rigidbody> _riderRigidbodies = new();
    readonly Dictionary<string, Transform> _riderBones = new();

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _bikeController = GetComponent<BikeController>();
        _bikeBoostStack = GetComponent<BikeBoostStack>();
        _shockwaveAuraView = GetComponent<ShockwaveAuraView>();
        _animators = GetComponentsInChildren<Animator>(true);
        _wheelColliders = GetComponentsInChildren<WheelCollider>(true);
        _riderRoot = FindChildByName(transform, _riderRootName);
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
            if (_focusCameraOnRider && cameraTarget != null)
            {
                StartCoroutine(FollowCameraRoutine(targetCamera, cameraTarget, Mathf.Clamp(_sequenceDuration, MinSequenceDuration, MaxSequenceDuration)));
            }
            else
            {
                StartCoroutine(ShakeCameraRoutine(targetCamera));
            }
        }

        float duration = Mathf.Clamp(_sequenceDuration, MinSequenceDuration, MaxSequenceDuration);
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

        if (_animators != null)
        {
            for (int i = 0; i < _animators.Length; i++)
            {
                SetComponentEnabled(_animators[i], false);
            }
        }

        if (!_disableWheelCollidersOnDeath || _wheelColliders == null)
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
        if (_createRuntimeRagdoll)
        {
            Rigidbody[] ragdollBodies = BuildRuntimeRagdoll(_riderRoot, out focusTarget);
            ApplyRiderImpulse(ragdollBodies, inheritedVelocity);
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

    Rigidbody[] BuildRuntimeRagdoll(Transform riderRoot, out Transform focusTarget)
    {
        _riderRigidbodies.Clear();
        _riderBones.Clear();
        CacheRiderBones(riderRoot);

        RagdollBoneConfig[] configs =
        {
            new("Hips", "", "Spine", 0.18f, 0.20f),
            new("Spine", "Hips", "Chest", 0.12f, 0.12f),
            new("Chest", "Spine", "Head", 0.18f, 0.18f),
            new("Head", "Chest", "", 0.14f, 0.09f),
            new("Left_UpperArm", "Chest", "Left_LowerArm", 0.08f, 0.05f),
            new("Left_LowerArm", "Left_UpperArm", "Left_Hand", 0.065f, 0.035f),
            new("Right_UpperArm", "Chest", "Right_LowerArm", 0.08f, 0.05f),
            new("Right_LowerArm", "Right_UpperArm", "Right_Hand", 0.065f, 0.035f),
            new("Left_UpperLeg", "Hips", "Left_LowerLeg", 0.095f, 0.075f),
            new("Left_LowerLeg", "Left_UpperLeg", "Left_Foot", 0.08f, 0.055f),
            new("Right_UpperLeg", "Hips", "Right_LowerLeg", 0.095f, 0.075f),
            new("Right_LowerLeg", "Right_UpperLeg", "Right_Foot", 0.08f, 0.055f),
        };

        float massScale = Mathf.Max(1f, _riderTotalMass) / 1.08f;
        for (int i = 0; i < configs.Length; i++)
        {
            if (!_riderBones.TryGetValue(configs[i].Name, out Transform bone) || bone == null)
            {
                continue;
            }

            Rigidbody body = bone.GetComponent<Rigidbody>();
            if (body == null)
            {
                body = bone.gameObject.AddComponent<Rigidbody>();
            }

            body.mass = configs[i].MassWeight * massScale;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, 20f);

            CapsuleCollider collider = bone.GetComponent<CapsuleCollider>();
            if (collider == null)
            {
                collider = bone.gameObject.AddComponent<CapsuleCollider>();
            }

            ConfigureBoneCollider(collider, bone, configs[i]);
            _riderRigidbodies.Add(body);
        }

        for (int i = 0; i < configs.Length; i++)
        {
            if (string.IsNullOrEmpty(configs[i].ParentName) ||
                !_riderBones.TryGetValue(configs[i].Name, out Transform bone) ||
                !_riderBones.TryGetValue(configs[i].ParentName, out Transform parent))
            {
                continue;
            }

            Rigidbody body = bone.GetComponent<Rigidbody>();
            Rigidbody parentBody = parent.GetComponent<Rigidbody>();
            if (body == null || parentBody == null)
            {
                continue;
            }

            CharacterJoint joint = bone.GetComponent<CharacterJoint>();
            if (joint == null)
            {
                joint = bone.gameObject.AddComponent<CharacterJoint>();
            }

            joint.connectedBody = parentBody;
            joint.enableProjection = true;
            joint.enablePreprocessing = false;
            SoftJointLimit swingLimit = new SoftJointLimit { limit = 45f };
            SoftJointLimit lowTwistLimit = new SoftJointLimit { limit = -35f };
            SoftJointLimit highTwistLimit = new SoftJointLimit { limit = 35f };
            joint.swing1Limit = swingLimit;
            joint.swing2Limit = swingLimit;
            joint.lowTwistLimit = lowTwistLimit;
            joint.highTwistLimit = highTwistLimit;
        }

        focusTarget = GetRiderBone("Chest") ?? GetRiderBone("Spine") ?? GetRiderBone("Hips") ?? riderRoot;
        return _riderRigidbodies.ToArray();
    }

    void CacheRiderBones(Transform riderRoot)
    {
        Transform[] transforms = riderRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform current = transforms[i];
            if (current != null && !_riderBones.ContainsKey(current.name))
            {
                _riderBones.Add(current.name, current);
            }
        }
    }

    Transform GetRiderBone(string boneName)
    {
        return _riderBones.TryGetValue(boneName, out Transform bone) ? bone : null;
    }

    void ConfigureBoneCollider(CapsuleCollider collider, Transform bone, RagdollBoneConfig config)
    {
        Transform endBone = GetRiderBone(config.EndBoneName);
        Vector3 localEnd = endBone != null ? bone.InverseTransformPoint(endBone.position) : Vector3.up * _ragdollBaseRadius * 2f;
        int direction = GetLargestAxis(localEnd);
        float localLength = Mathf.Abs(GetAxisValue(localEnd, direction));
        float radius = Mathf.Max(0.01f, config.RadiusScale * _ragdollBaseRadius / GetMaxAbsScale(bone));

        collider.direction = direction;
        collider.radius = radius;
        collider.height = Mathf.Max(radius * 2f, localLength * _ragdollColliderLengthScale);
        collider.center = localEnd * 0.5f;
    }

    static int GetLargestAxis(Vector3 value)
    {
        Vector3 abs = new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
        if (abs.x >= abs.y && abs.x >= abs.z)
        {
            return 0;
        }

        return abs.y >= abs.z ? 1 : 2;
    }

    static float GetAxisValue(Vector3 value, int axis)
    {
        return axis switch
        {
            0 => value.x,
            1 => value.y,
            _ => value.z
        };
    }

    static float GetMaxAbsScale(Transform target)
    {
        Vector3 scale = target.lossyScale;
        return Mathf.Max(0.001f, Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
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
        Destroy(effect, Mathf.Max(_effectLifetime, _sequenceDuration));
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
            flashImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.32f, 0f, Mathf.Clamp01(progress / 0.08f)));
        }

        if (fadeImage != null)
        {
            float fadeAlpha = Mathf.Lerp(0f, 0.64f, Mathf.Clamp01((progress - 0.58f) / 0.42f));
            fadeImage.color = new Color(0f, 0f, 0f, fadeAlpha);
        }

        if (reasonPanel != null)
        {
            float panelAlpha = Mathf.Lerp(0f, 0.68f, Mathf.Clamp01((progress - 0.22f) / 0.18f));
            reasonPanel.color = new Color(0f, 0f, 0f, panelAlpha);
        }

        if (reasonText != null)
        {
            float textAlpha = Mathf.Clamp01((progress - 0.22f) / 0.18f);
            reasonText.color = new Color(1f, 0.9f, 0.48f, textAlpha);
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
        _sequenceDuration = Mathf.Clamp(_sequenceDuration, MinSequenceDuration, MaxSequenceDuration);
        _effectLifetime = Mathf.Max(0f, _effectLifetime);
        _riderTotalMass = Mathf.Max(1f, _riderTotalMass);
        _ragdollBaseRadius = Mathf.Max(0.01f, _ragdollBaseRadius);
        _ragdollColliderLengthScale = Mathf.Clamp(_ragdollColliderLengthScale, 0.1f, 1f);
        _explosionScale = Mathf.Max(0.1f, _explosionScale);
        _explosionPlaybackSpeed = Mathf.Clamp(_explosionPlaybackSpeed, 0.1f, 2f);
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

    readonly struct RagdollBoneConfig
    {
        public RagdollBoneConfig(string name, string parentName, string endBoneName, float radiusScale, float massWeight)
        {
            Name = name;
            ParentName = parentName;
            EndBoneName = endBoneName;
            RadiusScale = radiusScale;
            MassWeight = massWeight;
        }

        public string Name { get; }
        public string ParentName { get; }
        public string EndBoneName { get; }
        public float RadiusScale { get; }
        public float MassWeight { get; }
    }
}
