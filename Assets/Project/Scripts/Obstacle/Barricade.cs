using UnityEngine;

public class Barricade : MonoBehaviour
{
    [SerializeField] private float shatterDuration = 1.0f;
    [SerializeField] private float impactRadius = 3.0f;

    private Material targetMaterial;
    private bool isShattering = false;
    private float currentProgress = 0f;

    private void Start()
    {
        // 描画インスタンス用にMaterialを取得
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            targetMaterial = renderer.material;
            targetMaterial.SetFloat("_Radius", impactRadius);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isShattering) return;

        // Playerタグを持ったオブジェクトとの接触判定
        if (other.CompareTag("Player"))
        {
            Vector3 contactPoint = other.ClosestPoint(transform.position);
            StartShatter(contactPoint);
        }
    }

    public void StartShatter(Vector3 impactPoint)
    {
        isShattering = true;
        if (targetMaterial != null)
        {
            targetMaterial.SetVector("_ImpactCenter", impactPoint);
        }

        // コライダーを無効化してプレイヤーが通過できるようにする
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
    }

    private void Update()
    {
        if (!isShattering) return;

        currentProgress += Time.deltaTime / shatterDuration;
        if (targetMaterial != null)
        {
            targetMaterial.SetFloat("_ExplosionProgress", Mathf.Clamp01(currentProgress));
        }

        // 粉砕完了後にオブジェクトを非表示/削除
        if (currentProgress >= 1.0f)
        {
            Destroy(gameObject, 0.5f);
        }
    }
}
