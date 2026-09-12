using UnityEngine;

public class Barricade : MonoBehaviour
{
    [SerializeField] private float shatterDuration = 1.0f;
    [SerializeField] private float impactRadius = 15.0f; // 親全体を巻き込めるよう少し大きめを推奨

    private Material[] targetMaterials;
    private bool isShattering = false;
    private float currentProgress = 0f;

    private void Start()
    {
        // 親（自分）配下にある「全子パーツ」のRendererからマテリアルを一括取得
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        targetMaterials = new Material[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            targetMaterials[i] = renderers[i].material;
            targetMaterials[i].SetFloat("_Radius", impactRadius);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isShattering) return;

        // 親の Box Collider に Player が触れた時
        if (other.CompareTag("Player"))
        {
            // 接触位置（またはプレイヤーの位置）を取得
            Vector3 contactPoint = other.ClosestPoint(transform.position);
            StartShatter(contactPoint);
        }
    }

    public void StartShatter(Vector3 impactPoint)
    {
        isShattering = true;

        if (targetMaterials != null)
        {
            // すべてのパーツのマテリアルに衝撃位置を渡す
            foreach (var mat in targetMaterials)
            {
                if (mat != null) mat.SetVector("_ImpactCenter", impactPoint);
            }
        }

        // 親の Box Collider を消して通過できるようにする
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
    }

    private void Update()
    {
        if (!isShattering) return;

        currentProgress += Time.deltaTime / shatterDuration;

        if (targetMaterials != null)
        {
            // すべてのパーツのマテリアルに進行度を伝える
            foreach (var mat in targetMaterials)
            {
                if (mat != null) mat.SetFloat("_ExplosionProgress", Mathf.Clamp01(currentProgress));
            }
        }

        // 時間が来たら親ごと（全体）削除
        if (currentProgress >= 1.0f)
        {
            Destroy(gameObject, 0.5f);
        }
    }
}