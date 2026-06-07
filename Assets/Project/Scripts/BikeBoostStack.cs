using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BikeBoostStack : MonoBehaviour
{
    public KeyCode BoostKey = KeyCode.LeftShift; // キー入力割り当て

    public int MaxBoostStack = 3;     // 最大スタック数
    public int CurrentBoostStack = 3; // 所持しているスタック数

    public float BoostPower = 8f;        // ブーストのパワー
    public float StackRecoveryTime = 3f; // スタック回復間隔

    public event Action<int> OnBoostStackChanged; // UIに変更を知らせるイベント

    Rigidbody rb;
    float recoveryTimer; // 経過時間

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
    }

    void Update()
    {
        RecoverStack();

        if (Input.GetKeyDown(BoostKey))
        {
            TryBoost();
        }
    }

    void TryBoost()
    {
        // スタック数が0なら処理しない
        if (CurrentBoostStack <= 0)
        {
            return;
        }

        CurrentBoostStack--;
        // 加速処理
        rb.AddForce(transform.forward * BoostPower, ForceMode.VelocityChange);

        // スタックが減ったことをUIに通知
        OnBoostStackChanged?.Invoke(CurrentBoostStack);
    }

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