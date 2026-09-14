using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(MeshRenderer))]
public class RandomGroundColor : MonoBehaviour
{
    [FormerlySerializedAs("minBrightness")]
    [SerializeField, Range(0f, 1f)]
    private float _minBrightness = 0.5f;

    [FormerlySerializedAs("maxBrightness")]
    [SerializeField, Range(0f, 1f)]
    private float _maxBrightness = 0.8f;

    private static readonly int _baseColorId =
        Shader.PropertyToID("_BaseColor");

    private void Start()
    {
        ApplyRandomGroundColor();
    }

    private void ApplyRandomGroundColor()
    {
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        Material material = meshRenderer.sharedMaterial;

        if (material == null || !material.HasProperty(_baseColorId))
        {
            return;
        }

        float brightness = Random.Range(
            Mathf.Min(_minBrightness, _maxBrightness),
            Mathf.Max(_minBrightness, _maxBrightness)
        );

        Color originalColor = material.GetColor(_baseColorId);
        Color randomizedColor = new Color(
            originalColor.r * brightness,
            originalColor.g * brightness,
            originalColor.b * brightness,
            originalColor.a
        );

        var propertyBlock = new MaterialPropertyBlock();
        meshRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(_baseColorId, randomizedColor);
        meshRenderer.SetPropertyBlock(propertyBlock);
    }
}