using UnityEngine;

public class ShockwaveAuraView : MonoBehaviour
{
    [SerializeField] PlayerShockwaveState shockwaveState;
    [SerializeField] Transform aura;
    [SerializeField] Collider auraCollider;
    [SerializeField, Min(0f)] float minScale = 0f;
    [SerializeField, Min(0f)] float maxScale = 3f;
    [SerializeField, Min(0f)] float smooth = 8f;

    Vector3 baseScale = Vector3.one;

    void Awake()
    {
        if (shockwaveState == null)
        {
            shockwaveState = GetComponent<PlayerShockwaveState>();
        }

        if (aura == null)
        {
            aura = FindAuraTransform();
        }

        if (aura != null)
        {
            baseScale = aura.localScale;

            if (auraCollider == null)
            {
                auraCollider = aura.GetComponent<Collider>();
            }
        }

        SetAuraCollider(false);
    }

    void Update()
    {
        if (shockwaveState == null || aura == null)
        {
            return;
        }

        // ミカより：速度しきい値に合わせて見た目と当たり判定を切替
        bool canBreakThrough = shockwaveState.CanBreakThroughEnemies;
        SetAuraCollider(canBreakThrough);

        float scale = canBreakThrough
            ? Mathf.Lerp(minScale, maxScale, shockwaveState.ShockwaveRatio)
            : 0f;

        Vector3 targetScale = baseScale * scale;
        aura.localScale = Vector3.Lerp(aura.localScale, targetScale, Time.deltaTime * smooth);
    }

    Transform FindAuraTransform()
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            Transform child = children[i];
            if (child != transform && child.CompareTag("PlayerAura"))
            {
                return child;
            }
        }

        return null;
    }

    void SetAuraCollider(bool isEnabled)
    {
        if (auraCollider != null && auraCollider.enabled != isEnabled)
        {
            auraCollider.enabled = isEnabled;
        }
    }
}
