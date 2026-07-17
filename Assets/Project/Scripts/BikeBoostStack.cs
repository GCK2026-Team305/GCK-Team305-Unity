using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class BikeBoostStack : MonoBehaviour
{
    public KeyCode BoostKey = KeyCode.LeftShift; // キー入力割り当て
    [SerializeField] InputAction _iaBoost;

    GameplayTuning.BikeBoostTuning _tuning;

    public int MaxBoostStack => _tuning != null ? _tuning.MaxStack : 0;
    public int CurrentBoostStack { get; set; }

    public bool IsInvincible { get; private set; }// 無敵状態を外部から確認できる

    public event Action<int> OnBoostStackChanged; // UIに変更を知らせるイベント
    public event Action<bool> OnInvincibleChanged;// 無敵状態かどうか確認するイベント

    Rigidbody rb;
    float recoveryTimer; // 経過時間
    float boostTimer;
    float invincibleTimer;

    bool isBoosting; // ブースト中かどうか

    void Awake()
    {
        if (!GameplayTuningProvider.TryGet(out GameplayTuning gameplayTuning))
        {
            enabled = false;
            return;
        }

        _tuning = gameplayTuning.Bike.Boost;
        rb = GetComponent<Rigidbody>();
        CurrentBoostStack = _tuning.InitialStack;
    }

    void Start()
    {
        // ゲーム開始時にUIへ初期スタック数を通知する
        OnBoostStackChanged?.Invoke(CurrentBoostStack);
        OnInvincibleChanged?.Invoke(IsInvincible);
        _iaBoost.Enable();
    }

    void OnDestroy()
    {
        _iaBoost.Disable();
    }

    void Update()
    {
        if (!GameStartManager.IsGameStarted || PauseManager.IsPaused)
        {
            return;
        }

        RecoverStack();
        UpdateBoostTimer();
        UpdateInvincibleTimer();

        if (Input.GetKeyDown(BoostKey))
        {
            TryBoost();
        }
        if (_iaBoost.WasPressedThisFrame())
        {
            TryBoost();
        }
    }

    void FixedUpdate()
    {
        // ブースト中なら加速
        if (isBoosting)
        {
            rb.AddForce(transform.forward * _tuning.Power, ForceMode.Acceleration);
        }
    }

    // ブースト開始関数
    void TryBoost()
    {
        // スタック数が0なら処理しない
        if (CurrentBoostStack <= 0)
        {
            return;
        }

        CurrentBoostStack--;
        // スタックが減ったことをUIに通知
        OnBoostStackChanged?.Invoke(CurrentBoostStack);

        isBoosting = true;
        boostTimer = _tuning.Duration;

        SetInvincible(true);
        invincibleTimer = _tuning.InvincibleDuration;
    }

    // ブースト状態の更新関数
    void UpdateBoostTimer()
    {
        // ブースト中のみタイマーを更新
        if (!isBoosting)
        {
            return;
        }

        boostTimer -= Time.deltaTime;
        // タイマーが切れたらブーストを終了
        if (boostTimer <= 0f)
        {
            isBoosting = false;
            boostTimer = 0f;
        }
    }

    // 無敵状態の更新関数
    void UpdateInvincibleTimer()
    {
        // ブースト中のみタイマーを更新
        if (!IsInvincible)
        {
            return;
        }

        invincibleTimer -= Time.deltaTime;
        // タイマーが切れたら無敵状態を終了
        if (invincibleTimer <= 0f)
        {
            invincibleTimer = 0f;
            SetInvincible(false);
        }
    }

    // 無敵状態のセッター
    void SetInvincible(bool value)
    {
        if (IsInvincible == value)
        {
            return;
        }

        IsInvincible = value;
        OnInvincibleChanged?.Invoke(IsInvincible);
    }

    // スタック回復関数
    void RecoverStack()
    {
        // スタック数が最大なら更新しない
        if (CurrentBoostStack >= MaxBoostStack)
        {
            recoveryTimer = 0f;
            return;
        }

        recoveryTimer += Time.deltaTime;

        // 一定時間経過したらスタックを回復
        if (recoveryTimer >= _tuning.RecoveryTime)
        {
            CurrentBoostStack++;
            recoveryTimer = 0f;

            OnBoostStackChanged?.Invoke(CurrentBoostStack); // スタックが回復したことをUIに通知
        }
    }
}
