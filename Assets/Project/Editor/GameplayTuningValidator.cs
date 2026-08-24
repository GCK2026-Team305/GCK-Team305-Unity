using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

public static class GameplayTuningValidator
{
    const string GAMEPLAY_TUNING_ASSET_PATH =
        "Assets/Project/Resources/Data/gameplay_tuning.asset";
    const string SOUND_CLIP_FOLDER = "Assets/Project/Resources/Audio/Clips";
    const string SOUND_MIXER_PATH = "Assets/Project/Resources/Audio/sound_mixer.mixer";
    const int EXPECTED_AUDIO_FILE_COUNT = 19;
    const long MAXIMUM_TRACKED_FILE_BYTES = 5L * 1024L * 1024L;

    static readonly Regex _snakeCaseAudioFilePattern = new Regex(
        "^[a-z0-9]+(?:_[a-z0-9]+)*\\.mp3$",
        RegexOptions.CultureInvariant
    );

    static readonly Dictionary<string, string[]> LegacyFieldsByAsset = new Dictionary<string, string[]>
    {
        ["Assets/Project/Scenes/Game.unity"] = new[]
        {
            "  _maxSpeed:", "  _maxMotorTorque:", "  _boostTargetSpeed:",
            "  MaxBoostStack:", "  BoostPower:", "  requiredSpeedKmh:",
            "  armedSpeedKmh:", "  _sequenceDuration:", "  _interval: 1000",
            "  _enable:"
        },
        ["Assets/Project/Prefabs/Enemy.prefab"] = new[]
        {
            "  ragdollTotalMass:", "  slowMotionTimeScale:", "  _minAttackDistance:",
            "  _attackIntarvalCurve:", "  repeatContactDelay:",
            "  _hitStopSeconds:", "  _preHitDist:"
        },
        ["Assets/Project/Prefabs/bike_rider.prefab"] = new[]
        {
            "  _ikBlendTime:", "  _torsoCounterLean:", "  _landingCompressionPerMps:"
        },
        ["Assets/Project/Resources/UI/gameplay_hud.prefab"] = new[]
        {
            "  updateInterval:", "  cautionDistance:", "  dangerDistance:",
            "  _needleShakeReferenceMaximumSpeedKmh:",
            "  _needleShakeStartSpeedRatio:",
            "  _needleShakeAmplitudeDegrees:",
            "  _needleShakeFrequencyHz:"
        },
        ["Assets/Project/Prefabs/Enemy_Attack/Bullet.prefab"] = new[]
        {
            "  _bulletSpped:", "  _bulletTime:", "  _slowdownRatio:"
        },
        ["Assets/Project/Prefabs/Enemy_Attack/HomingBullet.prefab"] = new[]
        {
            "  _bulletSpped:", "  _homingTime:", "  _homingRate:"
        },
        ["Assets/Project/Prefabs/Enemy_Attack/Meteo.prefab"] = new[]
        {
            "  _MeteoSpeed:", "  _slowdownRatio:"
        },
        ["Assets/Project/Prefabs/Obstacle/Oil.prefab"] = new[]
        {
            "  _oilMaxSpeedKmh:", "  _slowdownKmhPerSecond:"
        },
        ["Assets/Project/Prefabs/rock/Rock.prefab"] = new[]
        {
            "  _launchForce:", "  _rockTime:", "  _slowdownRatio:"
        },
        ["Assets/Project/Prefabs/rock/RockShockWave.prefab"] = new[]
        {
            "  _growthSpeed:", "  _slowdownRatio:"
        },
        ["Assets/Project/Prefabs/rock/SpawnPoint.prefab"] = new[]
        {
            "  _spawnInterval:", "  _spawnDelay:", "  _spawnDis:"
        }
    };

    [MenuItem("Tools/Team305/Validate Gameplay Tuning")]
    public static void ValidateFromMenu()
    {
        ValidateForCI();
        EditorUtility.DisplayDialog("Gameplay Tuning", "Validation passed.", "OK");
    }

    public static void ValidateForCI()
    {
        List<string> errors = new List<string>();
        GameplayTuning tuning = AssetDatabase.LoadAssetAtPath<GameplayTuning>(
            GAMEPLAY_TUNING_ASSET_PATH
        );
        if (tuning == null)
        {
            errors.Add($"Missing GameplayTuning asset: {GAMEPLAY_TUNING_ASSET_PATH}");
        }
        else
        {
            errors.AddRange(tuning.GetValidationErrors());
            ValidateCurveOwner(tuning, errors);
            ValidateSound(tuning.Sound, errors);
        }

        ValidateLegacySerializedFields(errors);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException("Gameplay tuning validation failed:\n- " + string.Join("\n- ", errors));
        }

        UnityEngine.Debug.Log("GAMEPLAY_TUNING_VALIDATION: PASS");
    }

    public static void ValidateSoundForCI()
    {
        List<string> errors = new List<string>();
        GameplayTuning tuning = AssetDatabase.LoadAssetAtPath<GameplayTuning>(
            GAMEPLAY_TUNING_ASSET_PATH
        );
        if (tuning == null)
        {
            errors.Add($"Missing GameplayTuning asset: {GAMEPLAY_TUNING_ASSET_PATH}");
        }
        else
        {
            ValidateSound(tuning.Sound, errors);
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "Sound tuning validation failed:\n- " + string.Join("\n- ", errors)
            );
        }

        UnityEngine.Debug.Log("SOUND_TUNING_VALIDATION: PASS");
    }

    static void ValidateCurveOwner(GameplayTuning expectedOwner, List<string> errors)
    {
        GameObject temporaryObject = new GameObject("GameplayTuningCurveOwnerValidation");
        try
        {
            EnemyAttackBullet attack = temporaryObject.AddComponent<EnemyAttackBullet>();
            if (attack.curveOwner != expectedOwner)
            {
                errors.Add("CurveEditor owner does not resolve to gameplay_tuning.asset.");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(temporaryObject);
        }
    }

    static void ValidateSound(GameplaySoundTuning soundTuning, List<string> errors)
    {
        if (soundTuning == null)
        {
            errors.Add("Gameplay Tuning has no Sound section.");
            return;
        }

        ValidateSoundCues(soundTuning, errors);
        ValidateSoundMixer(soundTuning, errors);
        ValidateAudioFiles(errors);
    }

    static void ValidateSoundCues(GameplaySoundTuning soundTuning, List<string> errors)
    {
        IReadOnlyList<GameplaySoundTuning.CueTuning> cues = soundTuning.Cues ??
            Array.Empty<GameplaySoundTuning.CueTuning>();
        Dictionary<SoundCueType, int> counts = new Dictionary<SoundCueType, int>();
        for (int i = 0; i < cues.Count; i++)
        {
            GameplaySoundTuning.CueTuning cue = cues[i];
            if (cue == null)
            {
                errors.Add($"Sound cue entry {i} is null.");
                continue;
            }

            counts.TryGetValue(cue.Cue, out int count);
            counts[cue.Cue] = count + 1;
            if (cue.IsRequired && cue.Clip == null)
            {
                errors.Add($"Required sound cue {cue.Cue} has no clip.");
            }

            if (cue.Volume < 0f || cue.Volume > 1f ||
                cue.LoudnessOffsetDecibels < -40f ||
                cue.LoudnessOffsetDecibels > 24f ||
                cue.Pitch < 0.1f || cue.Pitch > 3f ||
                cue.SpatialBlend < 0f || cue.SpatialBlend > 1f ||
                cue.MaximumDistance < 1f)
            {
                errors.Add($"Sound cue {cue.Cue} has invalid playback parameters.");
            }

            SoundBusType expectedBus = GetExpectedBus(cue.Cue);
            if (cue.Bus != expectedBus)
            {
                errors.Add($"Sound cue {cue.Cue} is routed to {cue.Bus}, expected {expectedBus}.");
            }

            bool expectedLoop = IsExpectedLoop(cue.Cue);
            if (cue.IsLoop != expectedLoop)
            {
                errors.Add($"Sound cue {cue.Cue} loop={cue.IsLoop}, expected {expectedLoop}.");
            }

            if ((cue.Bus == SoundBusType.Bgm || cue.Bus == SoundBusType.Ui) &&
                !Mathf.Approximately(cue.SpatialBlend, 0f))
            {
                errors.Add($"Sound cue {cue.Cue} must be two-dimensional.");
            }
        }

        foreach (SoundCueType cue in Enum.GetValues(typeof(SoundCueType)))
        {
            if (!counts.TryGetValue(cue, out int count))
            {
                errors.Add($"Sound section is missing cue {cue}.");
            }
            else if (count != 1)
            {
                errors.Add($"Sound section contains cue {cue} {count} times.");
            }
        }

        if (!soundTuning.TryGetCue(
                SoundCueType.BgmGameOver,
                out GameplaySoundTuning.CueTuning gameOverCue
            ) ||
            !gameOverCue.IsRequired ||
            gameOverCue.Clip == null)
        {
            errors.Add("BgmGameOver must be a required cue with a clip.");
        }
    }

    static SoundBusType GetExpectedBus(SoundCueType cue)
    {
        if (cue >= SoundCueType.BgmTitle && cue <= SoundCueType.BgmGameOver)
        {
            return SoundBusType.Bgm;
        }

        return cue switch
        {
            SoundCueType.UiSelect => SoundBusType.Ui,
            SoundCueType.UiDecision => SoundBusType.Ui,
            SoundCueType.UiMiss => SoundBusType.Ui,
            SoundCueType.Pause => SoundBusType.Ui,
            SoundCueType.TitleLogo => SoundBusType.Ui,
            SoundCueType.DangerAlert => SoundBusType.Ui,
            SoundCueType.HomingWarning => SoundBusType.Ui,
            SoundCueType.UiCutIn => SoundBusType.Ui,
            _ => SoundBusType.World,
        };
    }

    static bool IsExpectedLoop(SoundCueType cue)
    {
        return cue == SoundCueType.BgmTitle ||
            cue == SoundCueType.BgmStageSelect ||
            cue == SoundCueType.BgmGame ||
            cue == SoundCueType.BgmResult ||
            cue == SoundCueType.BgmGameOver ||
            cue == SoundCueType.StartBike ||
            cue == SoundCueType.BikeEngine ||
            cue == SoundCueType.RockRoll ||
            cue == SoundCueType.DangerAlert ||
            cue == SoundCueType.Ambience ||
            cue == SoundCueType.ExhaustFlame;
    }

    static void ValidateSoundMixer(GameplaySoundTuning soundTuning, List<string> errors)
    {
        if (soundTuning.BgmMakeupGainDecibels < 0f ||
            soundTuning.BgmMakeupGainDecibels > 20f ||
            soundTuning.SeMakeupGainDecibels < 0f ||
            soundTuning.SeMakeupGainDecibels > 20f)
        {
            errors.Add("Sound makeup gain must be between zero and 20 dB.");
        }

        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(SOUND_MIXER_PATH);
        if (mixer == null || soundTuning.AudioMixer != mixer)
        {
            errors.Add($"Sound section does not reference the expected mixer: {SOUND_MIXER_PATH}");
            return;
        }

        string[] requiredGroups = { "Master", "BGM", "SE", "UI", "World" };
        AudioMixerGroup[] groups = mixer.FindMatchingGroups(string.Empty);
        foreach (string groupName in requiredGroups)
        {
            if (groups.Count(group => group != null && group.name == groupName) != 1)
            {
                errors.Add($"Sound mixer must contain exactly one {groupName} group.");
            }
        }

        if (soundTuning.DefaultSnapshot == null || soundTuning.DefaultSnapshot.name != "Default")
        {
            errors.Add("Sound mixer Default snapshot is missing.");
        }

        if (soundTuning.PausedSnapshot == null || soundTuning.PausedSnapshot.name != "Paused")
        {
            errors.Add("Sound mixer Paused snapshot is missing.");
        }

        if (!mixer.GetFloat("BgmVolume", out _) || !mixer.GetFloat("SeVolume", out _))
        {
            errors.Add("Sound mixer must expose BgmVolume and SeVolume.");
        }
    }

    static void ValidateAudioFiles(List<string> errors)
    {
        string[] audioGuids = AssetDatabase.FindAssets(
            "t:AudioClip",
            new[] { SOUND_CLIP_FOLDER }
        );
        string[] audioPaths = audioGuids.Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        if (audioPaths.Length != EXPECTED_AUDIO_FILE_COUNT)
        {
            errors.Add($"Expected {EXPECTED_AUDIO_FILE_COUNT} sound MP3 files, found {audioPaths.Length}.");
        }

        foreach (string assetPath in audioPaths)
        {
            string fileName = Path.GetFileName(assetPath);
            if (!_snakeCaseAudioFilePattern.IsMatch(fileName))
            {
                errors.Add($"Audio filename is not snake_case: {assetPath}");
            }

            long fileSize = new FileInfo(Path.GetFullPath(assetPath)).Length;
            if (fileSize > MAXIMUM_TRACKED_FILE_BYTES)
            {
                errors.Add($"Audio file exceeds 5 MiB: {assetPath} ({fileSize} bytes)");
            }

            if (AssetImporter.GetAtPath(assetPath) is not AudioImporter importer)
            {
                errors.Add($"AudioImporter is missing for {assetPath}.");
                continue;
            }

            bool isBgm = fileName.StartsWith("bgm_", StringComparison.Ordinal);
            AudioClipLoadType expectedLoadType = isBgm
                ? AudioClipLoadType.Streaming
                : AudioClipLoadType.DecompressOnLoad;
            if (importer.defaultSampleSettings.loadType != expectedLoadType)
            {
                errors.Add(
                    $"{assetPath} load type is {importer.defaultSampleSettings.loadType}, " +
                    $"expected {expectedLoadType}."
                );
            }

            bool expectedPreload = !isBgm;
            if (importer.defaultSampleSettings.preloadAudioData != expectedPreload)
            {
                errors.Add(
                    $"{assetPath} preloadAudioData=" +
                    $"{importer.defaultSampleSettings.preloadAudioData}, expected {expectedPreload}."
                );
            }

            if (importer.loadInBackground != isBgm)
            {
                errors.Add(
                    $"{assetPath} loadInBackground={importer.loadInBackground}, expected {isBgm}."
                );
            }

            if (HasLfsFilter(assetPath))
            {
                errors.Add($"New audio file is configured for Git LFS: {assetPath}");
            }
        }
    }

    static bool HasLfsFilter(string assetPath)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = $"check-attr filter -- \"{assetPath}\"",
            WorkingDirectory = Path.GetFullPath("."),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        using Process process = Process.Start(startInfo);
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode != 0 ||
            output.EndsWith(": lfs" + Environment.NewLine, StringComparison.OrdinalIgnoreCase) ||
            output.EndsWith(": lfs", StringComparison.OrdinalIgnoreCase);
    }

    static void ValidateLegacySerializedFields(List<string> errors)
    {
        foreach (KeyValuePair<string, string[]> entry in LegacyFieldsByAsset)
        {
            if (!File.Exists(entry.Key))
            {
                errors.Add($"Migration target is missing: {entry.Key}");
                continue;
            }

            string text = File.ReadAllText(entry.Key);
            for (int i = 0; i < entry.Value.Length; i++)
            {
                if (text.Contains(entry.Value[i]))
                {
                    errors.Add($"Legacy tuning field '{entry.Value[i].Trim()}' remains in {entry.Key}.");
                }
            }
        }
    }
}
