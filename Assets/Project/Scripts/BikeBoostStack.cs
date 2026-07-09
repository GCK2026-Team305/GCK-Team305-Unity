using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BikeBoostStack : MonoBehaviour
{
    public KeyCode BoostKey = KeyCode.LeftShift; // キー入力割り当て

    public int MaxBoostStack = 3;     // 最大スタック数
    public int CurrentBoostStack = 3; // 所持しているスタック数

    public float BoostPower = 20f;        // ブーストのパワー
    public float StackRecoveryTime = 3f; // スタック回復間隔
    public float BoostTime = 0.7f;       // 加速持続
    public float InvincibleTime = 0.7f;  // 無敵時間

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
        rb = GetComponent<Rigidbody>();
        // 最大スタック数を制限
        CurrentBoostStack = Mathf.Clamp(CurrentBoostStack, 0, MaxBoostStack);
    }

    void Start()
    {
        // ゲーム開始時にUIへ初期スタック数を通知する
        OnBoostStackChanged?.Invoke(CurrentBoostStack);
        OnInvincibleChanged?.Invoke(IsInvincible);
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
    }

    void FixedUpdate()
    {
        // ブースト中なら加速
        if (isBoosting)
        {
            rb.AddForce(transform.forward * BoostPower, ForceMode.Acceleration);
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
        boostTimer = BoostTime;

        SetInvincible(true);
        invincibleTimer = InvincibleTime;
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
        if (recoveryTimer >= StackRecoveryTime)
        {
            CurrentBoostStack++;
            recoveryTimer = 0f;

            OnBoostStackChanged?.Invoke(CurrentBoostStack); // スタックが回復したことをUIに通知
        }
    }
}
