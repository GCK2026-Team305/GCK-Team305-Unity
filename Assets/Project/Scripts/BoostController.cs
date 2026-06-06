using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BikeBoostStack : MonoBehaviour
{
    public KeyCode BoostKey = KeyCode.LeftShift; // キー入力割り当て

    public int MaxBoostStack = 3;     // 最大スタック数
    public int CurrentBoostStack = 3; // 所持しているスタック数

    public float BoostPower = 8f;        // ブーストのパワー
    public float StackRecoveryTime = 3f; // スタック回復間隔

    Rigidbody rb;
    float recoveryTimer; // 経過時間

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // 最大スタック数を制限
        CurrentBoostStack = Mathf.Clamp(CurrentBoostStack, 0, MaxBoostStack); 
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
        }
    }
}