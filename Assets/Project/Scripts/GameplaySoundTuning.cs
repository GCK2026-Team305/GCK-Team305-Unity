using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[Serializable]
public sealed class GameplaySoundTuning
{
    [Serializable]
    public sealed class CueTuning
    {
        [SerializeField] SoundCueType _cue;
        [SerializeField] AudioClip _clip;
        [SerializeField] SoundBusType _bus;
        [SerializeField] bool _isRequired = true;
        [SerializeField] bool _isLoop;
        [SerializeField, Range(0f, 1f)] float _spatialBlend;
        [SerializeField, Range(0f, 1f)] float _volume = 1f;
        [SerializeField, Range(-40f, 24f)] float _loudnessOffsetDecibels;
        [SerializeField, Range(0.1f, 3f)] float _pitch = 1f;
        [SerializeField, Min(1f)] float _maximumDistance = 80f;

        public SoundCueType Cue => _cue;
        public AudioClip Clip => _clip;
        public SoundBusType Bus => _bus;
        public bool IsRequired => _isRequired;
        public bool IsLoop => _isLoop;
        public float SpatialBlend => _spatialBlend;
        public float Volume => _volume;
        public float LoudnessOffsetDecibels => _loudnessOffsetDecibels;
        public float Pitch => _pitch;
        public float MaximumDistance => _maximumDistance;

        internal void Normalize()
        {
            _spatialBlend = Mathf.Clamp01(_spatialBlend);
            _volume = Mathf.Clamp01(_volume);
            _loudnessOffsetDecibels = Mathf.Clamp(_loudnessOffsetDecibels, -40f, 24f);
            _pitch = Mathf.Clamp(_pitch, 0.1f, 3f);
            _maximumDistance = Mathf.Max(1f, _maximumDistance);
        }

        internal void Validate(List<string> errors)
        {
            if (_isRequired && _clip == null)
            {
                errors.Add($"Sound/Cues/{_cue} requires an AudioClip.");
            }

            if (_volume < 0f || _volume > 1f)
            {
                errors.Add($"Sound/Cues/{_cue}/Volume must be between zero and one.");
            }

            if (_loudnessOffsetDecibels < -40f || _loudnessOffsetDecibels > 24f)
            {
                errors.Add(
                    $"Sound/Cues/{_cue}/LoudnessOffsetDecibels must be between -40 and 24."
                );
            }

            if (_pitch < 0.1f || _pitch > 3f)
            {
                errors.Add($"Sound/Cues/{_cue}/Pitch must be between 0.1 and 3.");
            }

            if (_spatialBlend < 0f || _spatialBlend > 1f)
            {
                errors.Add($"Sound/Cues/{_cue}/SpatialBlend must be between zero and one.");
            }

            if (_maximumDistance < 1f)
            {
                errors.Add($"Sound/Cues/{_cue}/MaximumDistance must be at least one metre.");
            }
        }
    }

    [Header("Mixer")]
    [SerializeField] AudioMixer _audioMixer;
    [SerializeField] AudioMixerSnapshot _defaultSnapshot;
    [SerializeField] AudioMixerSnapshot _pausedSnapshot;
    [SerializeField] AudioMixerGroup _bgmGroup;
    [SerializeField] AudioMixerGroup _seGroup;
    [SerializeField] AudioMixerGroup _uiGroup;
    [SerializeField] AudioMixerGroup _worldGroup;

    [Header("System")]
    [SerializeField, Range(0f, 1f)] float _defaultBgmVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] float _defaultSeVolume = 0.8f;
    [SerializeField, Range(0f, 20f)] float _bgmMakeupGainDecibels = 20f;
    [SerializeField, Range(0f, 20f)] float _seMakeupGainDecibels = 18f;
    [SerializeField, Range(0f, 1f)] float _pausedBgmVolumeMultiplier = 0.7f;
    [SerializeField, Min(0f)] float _bgmCrossfadeDuration = 0.35f;
    [SerializeField, Min(0f)] float _snapshotTransitionDuration = 0.08f;
    [SerializeField, Min(0f)] float _uiDebounceSeconds = 0.08f;
    [SerializeField, Min(1)] int _oneShotSourceCount = 24;
    [SerializeField, Min(1)] int _loopSourceCount = 16;

    [Header("Bike engine response")]
    [SerializeField, Range(0.1f, 3f)] float _engineMinimumPitch = 0.85f;
    [SerializeField, Range(0.1f, 3f)] float _engineMaximumPitch = 1.35f;
    [SerializeField, Range(0f, 1f)] float _engineMinimumVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] float _engineMaximumVolume = 1f;

    [Header("Cues")]
    [SerializeField] CueTuning[] _cues = Array.Empty<CueTuning>();

    public AudioMixer AudioMixer => _audioMixer;
    public AudioMixerSnapshot DefaultSnapshot => _defaultSnapshot;
    public AudioMixerSnapshot PausedSnapshot => _pausedSnapshot;
    public float DefaultBgmVolume => _defaultBgmVolume;
    public float DefaultSeVolume => _defaultSeVolume;
    public float BgmMakeupGainDecibels => _bgmMakeupGainDecibels;
    public float SeMakeupGainDecibels => _seMakeupGainDecibels;
    public float PausedBgmVolumeMultiplier => _pausedBgmVolumeMultiplier;
    public float BgmCrossfadeDuration => _bgmCrossfadeDuration;
    public float SnapshotTransitionDuration => _snapshotTransitionDuration;
    public float UiDebounceSeconds => _uiDebounceSeconds;
    public int OneShotSourceCount => _oneShotSourceCount;
    public int LoopSourceCount => _loopSourceCount;
    public float EngineMinimumPitch => _engineMinimumPitch;
    public float EngineMaximumPitch => _engineMaximumPitch;
    public float EngineMinimumVolume => _engineMinimumVolume;
    public float EngineMaximumVolume => _engineMaximumVolume;
    public IReadOnlyList<CueTuning> Cues => _cues;

    public bool TryGetCue(SoundCueType cue, out CueTuning cueTuning)
    {
        if (_cues != null)
        {
            for (int i = 0; i < _cues.Length; i++)
            {
                CueTuning candidate = _cues[i];
                if (candidate != null && candidate.Cue == cue)
                {
                    cueTuning = candidate;
                    return true;
                }
            }
        }

        cueTuning = null;
        return false;
    }

    public AudioMixerGroup GetGroup(SoundBusType bus)
    {
        return bus switch
        {
            SoundBusType.Bgm => _bgmGroup,
            SoundBusType.Ui => _uiGroup,
            SoundBusType.World => _worldGroup,
            _ => _seGroup,
        };
    }

    internal void Normalize()
    {
        _defaultBgmVolume = Mathf.Clamp01(_defaultBgmVolume);
        _defaultSeVolume = Mathf.Clamp01(_defaultSeVolume);
        _bgmMakeupGainDecibels = Mathf.Clamp(_bgmMakeupGainDecibels, 0f, 20f);
        _seMakeupGainDecibels = Mathf.Clamp(_seMakeupGainDecibels, 0f, 20f);
        _pausedBgmVolumeMultiplier = Mathf.Clamp01(_pausedBgmVolumeMultiplier);
        _bgmCrossfadeDuration = Mathf.Max(0f, _bgmCrossfadeDuration);
        _snapshotTransitionDuration = Mathf.Max(0f, _snapshotTransitionDuration);
        _uiDebounceSeconds = Mathf.Max(0f, _uiDebounceSeconds);
        _oneShotSourceCount = Mathf.Max(1, _oneShotSourceCount);
        _loopSourceCount = Mathf.Max(1, _loopSourceCount);
        _engineMinimumPitch = Mathf.Clamp(_engineMinimumPitch, 0.1f, 3f);
        _engineMaximumPitch = Mathf.Clamp(_engineMaximumPitch, _engineMinimumPitch, 3f);
        _engineMinimumVolume = Mathf.Clamp01(_engineMinimumVolume);
        _engineMaximumVolume = Mathf.Clamp(_engineMaximumVolume, _engineMinimumVolume, 1f);

        if (_cues == null)
        {
            _cues = Array.Empty<CueTuning>();
            return;
        }

        for (int i = 0; i < _cues.Length; i++)
        {
            _cues[i]?.Normalize();
        }
    }

    internal void Validate(List<string> errors)
    {
        if (_audioMixer == null) errors.Add("Sound/AudioMixer is missing.");
        if (_defaultSnapshot == null) errors.Add("Sound/DefaultSnapshot is missing.");
        if (_pausedSnapshot == null) errors.Add("Sound/PausedSnapshot is missing.");
        if (_bgmGroup == null) errors.Add("Sound/BgmGroup is missing.");
        if (_seGroup == null) errors.Add("Sound/SeGroup is missing.");
        if (_uiGroup == null) errors.Add("Sound/UiGroup is missing.");
        if (_worldGroup == null) errors.Add("Sound/WorldGroup is missing.");
        if (_bgmMakeupGainDecibels < 0f || _bgmMakeupGainDecibels > 20f)
            errors.Add("Sound/BgmMakeupGainDecibels must be between zero and 20.");
        if (_seMakeupGainDecibels < 0f || _seMakeupGainDecibels > 20f)
            errors.Add("Sound/SeMakeupGainDecibels must be between zero and 20.");
        if (_oneShotSourceCount < 1) errors.Add("Sound/OneShotSourceCount must be at least one.");
        if (_loopSourceCount < 1) errors.Add("Sound/LoopSourceCount must be at least one.");
        if (_engineMaximumPitch < _engineMinimumPitch) errors.Add("Sound engine pitch range is reversed.");
        if (_engineMaximumVolume < _engineMinimumVolume) errors.Add("Sound engine volume range is reversed.");

        Dictionary<SoundCueType, int> counts = new Dictionary<SoundCueType, int>();
        if (_cues != null)
        {
            for (int i = 0; i < _cues.Length; i++)
            {
                CueTuning cueTuning = _cues[i];
                if (cueTuning == null)
                {
                    errors.Add($"Sound/Cues entry {i} is null.");
                    continue;
                }

                counts.TryGetValue(cueTuning.Cue, out int count);
                counts[cueTuning.Cue] = count + 1;
                cueTuning.Validate(errors);
            }
        }

        foreach (SoundCueType cue in Enum.GetValues(typeof(SoundCueType)))
        {
            if (!counts.TryGetValue(cue, out int count))
            {
                errors.Add($"Sound/Cues is missing {cue}.");
            }
            else if (count != 1)
            {
                errors.Add($"Sound/Cues contains {cue} {count} times.");
            }
        }
    }
}
