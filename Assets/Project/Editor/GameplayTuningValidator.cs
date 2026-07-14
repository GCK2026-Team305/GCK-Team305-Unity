using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class GameplayTuningValidator
{
    const string AssetPath = "Assets/Project/Resources/Data/gameplay_tuning.asset";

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
            "  updateInterval:", "  cautionDistance:", "  dangerDistance:"
        },
        ["Assets/Project/Prefabs/Bullet.prefab"] = new[]
        {
            "  _bulletSpped:", "  _bulletTime:", "  _slowdownRatio:"
        },
        ["Assets/Project/Prefabs/HomingBullet.prefab"] = new[]
        {
            "  _bulletSpped:", "  _homingTime:", "  _homingRate:"
        },
        ["Assets/Project/Prefabs/Meteo.prefab"] = new[]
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
        GameplayTuning tuning = AssetDatabase.LoadAssetAtPath<GameplayTuning>(AssetPath);
        if (tuning == null)
        {
            errors.Add($"Missing GameplayTuning asset: {AssetPath}");
        }
        else
        {
            errors.AddRange(tuning.GetValidationErrors());
            ValidateCurveOwner(tuning, errors);
        }

        ValidateLegacySerializedFields(errors);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException("Gameplay tuning validation failed:\n- " + string.Join("\n- ", errors));
        }

        Debug.Log("GAMEPLAY_TUNING_VALIDATION: PASS");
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
