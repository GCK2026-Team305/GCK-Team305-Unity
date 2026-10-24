using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SoundManager : MonoBehaviour
{
    const string BGM_VOLUME_PARAMETER = "BgmVolume";
    const string SE_VOLUME_PARAMETER = "SeVolume";
    const string BGM_VOLUME_PLAYER_PREFS_KEY = "Audio.BgmVolume";
    const string SE_VOLUME_PLAYER_PREFS_KEY = "Audio.SeVolume";

    sealed class LoopSlot
    {
        public AudioSource Source;
        public Transform Owner;
        public bool HasOwner;
        public bool IsActive;
        public uint Generation;
        public float BaseVolume;
        public float BasePitch;
        public double StartedAt;
    }

    sealed class UiRootState
    {
        public bool HasSelection;
        public int SelectedObjectId;
        public int DecisionObjectId;
        public float LastSelectionTime = -999f;
        public float LastDecisionTime = -999f;
    }

    public static SoundManager Instance { get; private set; }

    readonly HashSet<SoundCueType> _loggedMissingCues = new HashSet<SoundCueType>();
    readonly Dictionary<int, UiRootState> _uiRootStates = new Dictionary<int, UiRootState>();
    readonly Dictionary<int, UiRootState> _uiObjectStates = new Dictionary<int, UiRootState>();

    GameplaySoundTuning _soundTuning;
    AudioSource[] _bgmSources;
    SoundGainFilter[] _bgmGainFilters;
    float[] _bgmBaseVolumes;
    AudioSource _uiSource;
    AudioSource[] _oneShotSources;
    double[] _oneShotStartedAt;
    LoopSlot[] _loopSlots;
    AudioListener _fallbackAudioListener;
    Coroutine _bgmFadeRoutine;
    SoundCueType? _activeBgmCue;
    int _activeBgmSourceIndex;
    float _nextRuntimeScanTime;
    bool _isPaused;
    bool _mixerReady;

    public float BgmVolume { get; private set; }
    public float SeVolume { get; private set; }

    public SoundCueType? ActiveBgmCue => _activeBgmCue;
    public int BgmSourceCount => _bgmSources != null ? _bgmSources.Length : 0;
    public int OneShotSourceCount => _oneShotSources != null ? _oneShotSources.Length : 0;
    public int LoopSourceCount => _loopSlots != null ? _loopSlots.Length : 0;
    internal int UiSelectionPlaybackCount { get; private set; }
    internal int UiDecisionPlaybackCount { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void EnsureRuntimeInstance()
    {
        if (Instance != null)
        {
            return;
        }

        GameObject managerObject = new GameObject("SoundManager", typeof(SoundManager));
        DontDestroyOnLoad(managerObject);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning) ||
            gameplayTuning.Sound == null)
        {
            Debug.LogError("SoundManager requires the Sound section in gameplay_tuning.asset.", this);
            enabled = false;
            return;
        }

        _soundTuning = gameplayTuning.Sound;
        _fallbackAudioListener = gameObject.AddComponent<AudioListener>();
        _fallbackAudioListener.enabled = false;
        CreateSources();
        BgmVolume = NormalizeVolume(PlayerPrefs.GetFloat(BGM_VOLUME_PLAYER_PREFS_KEY,
            _soundTuning.DefaultBgmVolume), _soundTuning.DefaultBgmVolume);
        SeVolume = NormalizeVolume(PlayerPrefs.GetFloat(SE_VOLUME_PLAYER_PREFS_KEY,
            _soundTuning.DefaultSeVolume), _soundTuning.DefaultSeVolume);
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        GameStartManager.GameStarted -= HandleGameStarted;
        GameStartManager.GameStarted += HandleGameStarted;
    }

    void Start()
    {
        _mixerReady = true;
        ApplyVolumeSettings();
        HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        GameStartManager.GameStarted -= HandleGameStarted;
    }

    void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        StopAllLoops();
        AudioListener.pause = false;
        Instance = null;
    }

    void Update()
    {
        UpdateOwnedLoops();

        if (Time.unscaledTime < _nextRuntimeScanTime)
        {
            return;
        }

        _nextRuntimeScanTime = Time.unscaledTime + 0.5f;
        RegisterSceneUi();
        EnsureBikeSoundControllers();
    }

    public void PlayBgm(SoundCueType cue, float crossfadeDuration = -1f)
    {
        if (!TryGetPlayableCue(cue, out GameplaySoundTuning.CueTuning cueData) ||
            cueData.Bus != SoundBusType.Bgm)
        {
            return;
        }

        if (_activeBgmCue == cue && _bgmSources[_activeBgmSourceIndex].isPlaying)
        {
            return;
        }

        if (_bgmFadeRoutine != null)
        {
            StopCoroutine(_bgmFadeRoutine);
        }

        int targetIndex = 1 - _activeBgmSourceIndex;
        AudioSource incomingSource = _bgmSources[targetIndex];
        ConfigureSource(incomingSource, cueData, Vector3.zero);
        _bgmGainFilters[targetIndex].Gain = GetCueLoudnessScale(cueData);
        incomingSource.loop = true;
        SetBgmBaseVolume(targetIndex, 0f);
        incomingSource.Play();

        _activeBgmCue = cue;
        float targetVolume = cueData.Volume;
        float actualCrossfadeDuration = crossfadeDuration >= 0f
            ? crossfadeDuration
            : _soundTuning.BgmCrossfadeDuration;
        if (actualCrossfadeDuration <= 0f)
        {
            AudioSource outgoingSource = _bgmSources[_activeBgmSourceIndex];
            outgoingSource.Stop();
            outgoingSource.clip = null;
            SetBgmBaseVolume(_activeBgmSourceIndex, 0f);
            SetBgmBaseVolume(targetIndex, targetVolume);
            _activeBgmSourceIndex = targetIndex;
            _bgmFadeRoutine = null;
            return;
        }

        _bgmFadeRoutine = StartCoroutine(CrossfadeBgmRoutine(
            _activeBgmSourceIndex,
            targetIndex,
            targetVolume,
            actualCrossfadeDuration
        ));
    }

    public void StopBgm(float fadeDuration = -1f)
    {
        _activeBgmCue = null;
        if (_bgmSources == null || _soundTuning == null)
        {
            return;
        }

        if (_bgmFadeRoutine != null)
        {
            StopCoroutine(_bgmFadeRoutine);
        }

        float actualFadeDuration = fadeDuration >= 0f
            ? fadeDuration
            : _soundTuning.BgmCrossfadeDuration;
        _bgmFadeRoutine = StartCoroutine(StopBgmRoutine(Mathf.Max(0f, actualFadeDuration)));
    }

    public void PlaySe(
        SoundCueType cue,
        float volumeMultiplier = 1f,
        float pitchMultiplier = 1f)
    {
        PlaySeInternal(cue, transform.position, false, volumeMultiplier, pitchMultiplier);
    }

    public void PlaySeAtPosition(
        SoundCueType cue,
        Vector3 position,
        float volumeMultiplier = 1f,
        float pitchMultiplier = 1f)
    {
        PlaySeInternal(cue, position, true, volumeMultiplier, pitchMultiplier);
    }

    public SoundLoopHandle StartLoop(SoundCueType cue, Transform owner = null)
    {
        Vector3 position = owner != null ? owner.position : transform.position;
        return StartLoopInternal(cue, owner, position);
    }

    public SoundLoopHandle StartLoopAtPosition(SoundCueType cue, Vector3 position)
    {
        return StartLoopInternal(cue, null, position);
    }

    public void UpdateLoop(
        SoundLoopHandle handle,
        Vector3 position,
        float volumeMultiplier = 1f,
        float pitchMultiplier = 1f)
    {
        if (!TryGetLoopSlot(handle, out LoopSlot slot))
        {
            return;
        }

        slot.Source.transform.position = position;
        slot.Source.volume = slot.BaseVolume * Mathf.Clamp01(volumeMultiplier);
        slot.Source.pitch = slot.BasePitch * Mathf.Clamp(pitchMultiplier, 0.1f, 3f);
    }

    public void StopLoop(SoundLoopHandle handle)
    {
        if (TryGetLoopSlot(handle, out LoopSlot slot))
        {
            ReleaseLoop(slot);
        }
    }

    public void StopWorldSounds()
    {
        StopAllLoops();
        StopAllOneShots();
    }

    public void SetBgmVolume(float volume)
    {
        BgmVolume = NormalizeVolume(volume,
            _soundTuning != null ? _soundTuning.DefaultBgmVolume : 0.8f);
        ApplyVolumeSettings();
        PlayerPrefs.SetFloat(BGM_VOLUME_PLAYER_PREFS_KEY, BgmVolume);
        PlayerPrefs.Save();
    }

    public void SetSeVolume(float volume)
    {
        SeVolume = NormalizeVolume(volume,
            _soundTuning != null ? _soundTuning.DefaultSeVolume : 0.8f);
        ApplyVolumeSettings();
        PlayerPrefs.SetFloat(SE_VOLUME_PLAYER_PREFS_KEY, SeVolume);
        PlayerPrefs.Save();
    }

    public void ResetVolumeSettings()
    {
        if (_soundTuning == null) return;
        SetBgmVolume(_soundTuning.DefaultBgmVolume);
        SetSeVolume(_soundTuning.DefaultSeVolume);
    }

    void ApplyVolumeSettings()
    {
        if (!_mixerReady || _soundTuning == null) return;
        SetMixerVolume(BGM_VOLUME_PARAMETER, BgmVolume, _soundTuning.BgmMakeupGainDecibels);
        SetMixerVolume(SE_VOLUME_PARAMETER, SeVolume, _soundTuning.SeMakeupGainDecibels);
        foreach (AudioSource source in _bgmSources) source.mute = BgmVolume == 0f;
        _uiSource.mute = SeVolume == 0f;
        foreach (AudioSource source in _oneShotSources) source.mute = SeVolume == 0f;
        foreach (LoopSlot slot in _loopSlots) slot.Source.mute = SeVolume == 0f;
    }

    public void SetPaused(bool isPaused)
    {
        AudioListener.pause = isPaused;
        _isPaused = isPaused;
        ApplyAllBgmVolumes();
        if (_soundTuning == null)
        {
            return;
        }

        if (isPaused && _soundTuning.PausedSnapshot != null)
        {
            _soundTuning.PausedSnapshot.TransitionTo(
                _soundTuning.SnapshotTransitionDuration
            );
        }
        else if (!isPaused && _soundTuning.DefaultSnapshot != null)
        {
            _soundTuning.DefaultSnapshot.TransitionTo(
                _soundTuning.SnapshotTransitionDuration
            );
        }
    }

    public void RegisterUiRoot(GameObject root)
    {
        if (root == null)
        {
            return;
        }

        int rootId = root.GetInstanceID();
        if (!_uiRootStates.TryGetValue(rootId, out UiRootState state))
        {
            state = new UiRootState();
            _uiRootStates.Add(rootId, state);
        }

        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null)
            {
                continue;
            }

            if (button.GetComponent<UiSoundFeedback>() == null)
            {
                button.gameObject.AddComponent<UiSoundFeedback>();
            }

            _uiObjectStates[button.gameObject.GetInstanceID()] = state;
        }
    }

    public void NotifyUiSelection(GameObject selectedObject)
    {
        if (_soundTuning == null)
        {
            return;
        }

        if (!TryGetUiState(selectedObject, out UiRootState state))
        {
            return;
        }

        int objectId = selectedObject.GetInstanceID();
        if (!state.HasSelection)
        {
            state.HasSelection = true;
            state.SelectedObjectId = objectId;
            return;
        }

        if (state.SelectedObjectId == objectId ||
            Time.unscaledTime - state.LastSelectionTime < _soundTuning.UiDebounceSeconds)
        {
            return;
        }

        state.SelectedObjectId = objectId;
        state.LastSelectionTime = Time.unscaledTime;
        UiSelectionPlaybackCount++;
        PlaySe(SoundCueType.UiSelect);
    }

    public void NotifyUiDecision(GameObject selectedObject)
    {
        if (_soundTuning == null)
        {
            return;
        }

        if (!TryGetUiState(selectedObject, out UiRootState state))
        {
            return;
        }

        int objectId = selectedObject.GetInstanceID();
        if (state.DecisionObjectId == objectId &&
            Time.unscaledTime - state.LastDecisionTime < _soundTuning.UiDebounceSeconds)
        {
            return;
        }

        state.DecisionObjectId = objectId;
        state.LastDecisionTime = Time.unscaledTime;
        UiDecisionPlaybackCount++;
        PlaySe(SoundCueType.UiDecision);
    }

    internal bool IsLoopActive(SoundLoopHandle handle)
    {
        return TryGetLoopSlot(handle, out _);
    }

    void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
        {
            StopAllLoops();
            StopAllOneShots();
            _uiRootStates.Clear();
            _uiObjectStates.Clear();
            SetPaused(false);
        }

        switch (scene.name)
        {
            case "TitleScene":
                PlayBgm(SoundCueType.BgmTitle);
                break;
            case "StageSelectScene":
                PlayBgm(SoundCueType.BgmStageSelect);
                break;
            case "Game":
                if (mode == LoadSceneMode.Single)
                {
                    StopBgm();
                }
                break;
            case "ResultScene":
                StopAllLoops();
                StopAllOneShots();
                PlayBgm(SoundCueType.BgmResult);
                break;
            case "GameOver":
                StopAllLoops();
                StopAllOneShots();
                PlayBgm(SoundCueType.BgmGameOver);
                break;
        }

        RefreshFallbackAudioListener();
        RegisterSceneUi(scene);
        EnsureBikeSoundControllers();
    }

    void HandleGameStarted()
    {
        PlayBgm(SoundCueType.BgmGame);
    }

    void CreateSources()
    {
        _bgmSources = new AudioSource[2];
        _bgmGainFilters = new SoundGainFilter[_bgmSources.Length];
        _bgmBaseVolumes = new float[_bgmSources.Length];
        for (int i = 0; i < _bgmSources.Length; i++)
        {
            _bgmSources[i] = CreateSource($"BgmSource_{i + 1}");
            _bgmGainFilters[i] = _bgmSources[i].gameObject.AddComponent<SoundGainFilter>();
            _bgmSources[i].ignoreListenerPause = true;
        }

        _uiSource = CreateSource("UiSource");
        _uiSource.ignoreListenerPause = true;

        _oneShotSources = new AudioSource[_soundTuning.OneShotSourceCount];
        _oneShotStartedAt = new double[_soundTuning.OneShotSourceCount];
        for (int i = 0; i < _oneShotSources.Length; i++)
        {
            _oneShotSources[i] = CreateSource($"OneShotSource_{i + 1:00}");
        }

        _loopSlots = new LoopSlot[_soundTuning.LoopSourceCount];
        for (int i = 0; i < _loopSlots.Length; i++)
        {
            _loopSlots[i] = new LoopSlot
            {
                Source = CreateSource($"LoopSource_{i + 1:00}"),
                Generation = 1,
            };
        }
    }

    AudioSource CreateSource(string sourceName)
    {
        GameObject sourceObject = new GameObject(sourceName, typeof(AudioSource));
        sourceObject.transform.SetParent(transform, false);
        AudioSource source = sourceObject.GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.dopplerLevel = 0f;
        return source;
    }

    void PlaySeInternal(
        SoundCueType cue,
        Vector3 position,
        bool usePosition,
        float volumeMultiplier,
        float pitchMultiplier)
    {
        if (!TryGetPlayableCue(cue, out GameplaySoundTuning.CueTuning cueData))
        {
            return;
        }

        if (cueData.Bus == SoundBusType.Bgm)
        {
            PlayBgm(cue);
            return;
        }

        AudioSource source = cueData.Bus == SoundBusType.Ui
            ? _uiSource
            : GetOneShotSource();
        Vector3 sourcePosition = usePosition ? position : transform.position;
        ConfigureSource(source, cueData, sourcePosition);
        source.loop = false;
        source.volume = GetCalibratedCueVolume(cueData) *
            Mathf.Clamp01(volumeMultiplier);
        source.pitch = cueData.Pitch * Mathf.Clamp(pitchMultiplier, 0.1f, 3f);
        source.PlayOneShot(cueData.Clip);
    }

    AudioSource GetOneShotSource()
    {
        int selectedIndex = 0;
        double oldestStart = double.MaxValue;
        for (int i = 0; i < _oneShotSources.Length; i++)
        {
            if (!_oneShotSources[i].isPlaying)
            {
                selectedIndex = i;
                break;
            }

            if (_oneShotStartedAt[i] < oldestStart)
            {
                oldestStart = _oneShotStartedAt[i];
                selectedIndex = i;
            }
        }

        AudioSource source = _oneShotSources[selectedIndex];
        if (source.isPlaying)
        {
            source.Stop();
        }

        _oneShotStartedAt[selectedIndex] = Time.realtimeSinceStartupAsDouble;
        return source;
    }

    SoundLoopHandle StartLoopInternal(SoundCueType cue, Transform owner, Vector3 position)
    {
        if (!TryGetPlayableCue(cue, out GameplaySoundTuning.CueTuning cueData) || !cueData.IsLoop)
        {
            return SoundLoopHandle.Invalid;
        }

        LoopSlot slot = GetAvailableLoopSlot();
        ReleaseLoop(slot);
        slot.Generation++;
        if (slot.Generation == 0)
        {
            slot.Generation = 1;
        }

        slot.Owner = owner;
        slot.HasOwner = owner != null;
        slot.IsActive = true;
        slot.BaseVolume = GetCalibratedCueVolume(cueData);
        slot.BasePitch = cueData.Pitch;
        slot.StartedAt = Time.realtimeSinceStartupAsDouble;
        ConfigureSource(slot.Source, cueData, position);
        slot.Source.loop = true;
        slot.Source.Play();
        return new SoundLoopHandle(Array.IndexOf(_loopSlots, slot), slot.Generation);
    }

    LoopSlot GetAvailableLoopSlot()
    {
        LoopSlot oldestSlot = _loopSlots[0];
        for (int i = 0; i < _loopSlots.Length; i++)
        {
            LoopSlot candidate = _loopSlots[i];
            if (!candidate.IsActive)
            {
                return candidate;
            }

            if (candidate.StartedAt < oldestSlot.StartedAt)
            {
                oldestSlot = candidate;
            }
        }

        return oldestSlot;
    }

    bool TryGetLoopSlot(SoundLoopHandle handle, out LoopSlot slot)
    {
        if (!handle.IsValid ||
            _loopSlots == null ||
            handle.SlotIndex < 0 ||
            handle.SlotIndex >= _loopSlots.Length)
        {
            slot = null;
            return false;
        }

        slot = _loopSlots[handle.SlotIndex];
        return slot.IsActive && slot.Generation == handle.Generation;
    }

    void UpdateOwnedLoops()
    {
        if (_loopSlots == null)
        {
            return;
        }

        for (int i = 0; i < _loopSlots.Length; i++)
        {
            LoopSlot slot = _loopSlots[i];
            if (!slot.IsActive || !slot.HasOwner)
            {
                continue;
            }

            if (slot.Owner == null || !slot.Owner.gameObject.scene.isLoaded)
            {
                ReleaseLoop(slot);
                continue;
            }

            slot.Source.transform.position = slot.Owner.position;
        }
    }

    void ReleaseLoop(LoopSlot slot)
    {
        if (slot == null)
        {
            return;
        }

        slot.Source.Stop();
        slot.Source.clip = null;
        slot.Owner = null;
        slot.HasOwner = false;
        slot.IsActive = false;
    }

    void StopAllLoops()
    {
        if (_loopSlots == null)
        {
            return;
        }

        for (int i = 0; i < _loopSlots.Length; i++)
        {
            ReleaseLoop(_loopSlots[i]);
        }
    }

    void StopAllOneShots()
    {
        if (_oneShotSources == null)
        {
            return;
        }

        for (int i = 0; i < _oneShotSources.Length; i++)
        {
            _oneShotSources[i].Stop();
            _oneShotSources[i].clip = null;
        }
    }

    void ConfigureSource(
        AudioSource source,
        GameplaySoundTuning.CueTuning cueData,
        Vector3 position)
    {
        source.Stop();
        source.clip = cueData.Clip;
        source.outputAudioMixerGroup = _soundTuning != null
            ? _soundTuning.GetGroup(cueData.Bus)
            : null;
        source.transform.position = position;
        source.spatialBlend = cueData.SpatialBlend;
        source.maxDistance = cueData.MaximumDistance;
        source.volume = GetCalibratedCueVolume(cueData);
        source.pitch = cueData.Pitch;
        source.ignoreListenerPause = cueData.Bus == SoundBusType.Ui ||
            cueData.Bus == SoundBusType.Bgm;
    }

    bool TryGetPlayableCue(
        SoundCueType cue,
        out GameplaySoundTuning.CueTuning cueData)
    {
        if (_soundTuning != null && _soundTuning.TryGetCue(cue, out cueData))
        {
            if (cueData.Clip != null)
            {
                return true;
            }

            if (cueData.IsRequired)
            {
                LogMissingCueOnce(cue);
            }

            return false;
        }

        cueData = null;
        LogMissingCueOnce(cue);
        return false;
    }

    void LogMissingCueOnce(SoundCueType cue)
    {
        if (_loggedMissingCues.Add(cue))
        {
            Debug.LogWarning($"SoundManager: cue {cue} is missing or has no required clip.", this);
        }
    }

    IEnumerator CrossfadeBgmRoutine(
        int outgoingIndex,
        int incomingIndex,
        float targetVolume,
        float crossfadeDuration)
    {
        AudioSource outgoingSource = _bgmSources[outgoingIndex];
        AudioSource incomingSource = _bgmSources[incomingIndex];
        float outgoingStartVolume = outgoingSource.isPlaying
            ? _bgmBaseVolumes[outgoingIndex]
            : 0f;
        crossfadeDuration = Mathf.Max(0f, crossfadeDuration);
        float elapsed = 0f;
        while (elapsed < crossfadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / crossfadeDuration);
            SetBgmBaseVolume(
                outgoingIndex,
                Mathf.Lerp(outgoingStartVolume, 0f, progress)
            );
            SetBgmBaseVolume(
                incomingIndex,
                Mathf.Lerp(0f, targetVolume, progress)
            );
            yield return null;
        }

        outgoingSource.Stop();
        outgoingSource.clip = null;
        SetBgmBaseVolume(outgoingIndex, 0f);
        SetBgmBaseVolume(incomingIndex, targetVolume);
        _activeBgmSourceIndex = incomingIndex;
        _bgmFadeRoutine = null;
    }

    IEnumerator StopBgmRoutine(float fadeDuration)
    {
        float[] startVolumes = new float[_bgmSources.Length];
        for (int i = 0; i < _bgmSources.Length; i++)
        {
            startVolumes[i] = _bgmBaseVolumes[i];
        }

        float elapsed = 0f;
        while (fadeDuration > 0f && elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / fadeDuration);
            for (int i = 0; i < _bgmSources.Length; i++)
            {
                SetBgmBaseVolume(i, Mathf.Lerp(startVolumes[i], 0f, progress));
            }
            yield return null;
        }

        for (int i = 0; i < _bgmSources.Length; i++)
        {
            _bgmSources[i].Stop();
            _bgmSources[i].clip = null;
            SetBgmBaseVolume(i, 0f);
        }

        _bgmFadeRoutine = null;
    }

    void SetBgmBaseVolume(int sourceIndex, float volume)
    {
        if (_bgmSources == null ||
            _bgmBaseVolumes == null ||
            sourceIndex < 0 ||
            sourceIndex >= _bgmSources.Length)
        {
            return;
        }

        float baseVolume = Mathf.Clamp01(volume);
        _bgmBaseVolumes[sourceIndex] = baseVolume;
        float pauseMultiplier = _isPaused && _soundTuning != null
            ? _soundTuning.PausedBgmVolumeMultiplier
            : 1f;
        _bgmSources[sourceIndex].volume = baseVolume * pauseMultiplier;
    }

    void ApplyAllBgmVolumes()
    {
        if (_bgmSources == null || _bgmBaseVolumes == null)
        {
            return;
        }

        for (int i = 0; i < _bgmSources.Length; i++)
        {
            SetBgmBaseVolume(i, _bgmBaseVolumes[i]);
        }
    }

    static float GetCalibratedCueVolume(GameplaySoundTuning.CueTuning cueData)
    {
        if (cueData == null)
        {
            return 0f;
        }

        float loudnessScale = GetCueLoudnessScale(cueData);
        return Mathf.Clamp01(cueData.Volume * loudnessScale);
    }

    static float GetCueLoudnessScale(GameplaySoundTuning.CueTuning cueData)
    {
        return cueData == null
            ? 0f
            : Mathf.Pow(10f, cueData.LoudnessOffsetDecibels / 20f);
    }

    internal static float NormalizeVolume(float volume, float defaultVolume)
    {
        return float.IsNaN(volume) || float.IsInfinity(volume) || volume < 0f || volume > 1f
            ? defaultVolume
            : volume;
    }

    void SetMixerVolume(
        string parameterName,
        float normalizedVolume,
        float makeupGainDecibels)
    {
        if (_soundTuning == null || _soundTuning.AudioMixer == null)
        {
            return;
        }

        float decibels = normalizedVolume <= 0.0001f
            ? -80f
            : Mathf.Clamp(
                20f * Mathf.Log10(normalizedVolume) + makeupGainDecibels,
                -80f,
                20f
            );
        if (!_soundTuning.AudioMixer.SetFloat(parameterName, decibels))
        {
            Debug.LogWarning($"SoundManager: mixer parameter {parameterName} is not exposed.", this);
        }
    }

    void RegisterSceneUi()
    {
        for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
        {
            RegisterSceneUi(SceneManager.GetSceneAt(sceneIndex));
        }
    }

    void RegisterSceneUi(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].GetComponentInChildren<Button>(true) != null)
            {
                RegisterUiRoot(roots[i]);
            }
        }
    }

    void EnsureBikeSoundControllers()
    {
        BikeController[] bikes = FindObjectsByType<BikeController>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );
        for (int i = 0; i < bikes.Length; i++)
        {
            BikeController bike = bikes[i];
            if (bike != null && bike.GetComponent<BikeSoundController>() == null)
            {
                bike.gameObject.AddComponent<BikeSoundController>();
            }
        }
    }

    void RefreshFallbackAudioListener()
    {
        if (_fallbackAudioListener == null)
        {
            return;
        }

        AudioListener[] listeners = FindObjectsByType<AudioListener>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None
        );
        bool hasSceneListener = false;
        for (int i = 0; i < listeners.Length; i++)
        {
            AudioListener listener = listeners[i];
            if (listener != null && listener != _fallbackAudioListener && listener.enabled)
            {
                hasSceneListener = true;
                break;
            }
        }

        _fallbackAudioListener.enabled = !hasSceneListener;
    }

    bool TryGetUiState(GameObject uiObject, out UiRootState state)
    {
        if (uiObject == null)
        {
            state = null;
            return false;
        }

        int objectId = uiObject.GetInstanceID();
        if (_uiObjectStates.TryGetValue(objectId, out state))
        {
            return true;
        }

        RegisterUiRoot(uiObject.transform.root.gameObject);
        return _uiObjectStates.TryGetValue(objectId, out state);
    }
}
