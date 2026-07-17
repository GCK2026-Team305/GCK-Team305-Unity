using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BikeBreakApartPresentation : MonoBehaviour
{
    const float MIN_COLLIDER_SIZE = 0.02f;
    const float GOLDEN_ANGLE_RADIANS = 2.39996323f;

    [SerializeField] Transform _intactBikeVisual;

    bool _isBroken;
    Transform _focusTarget;
    int _detachedPieceCount;

    public int SourcePieceCount => CollectSourcePieces().Count;
    public bool IsBroken => _isBroken;
    public int DetachedPieceCount => _detachedPieceCount;
    public Transform FocusTarget => _focusTarget;

    void Awake()
    {
        if (_intactBikeVisual == null)
        {
            Debug.LogError("BikeBreakApartPresentation requires an explicit intact bike visual root.", this);
            return;
        }

        if (SourcePieceCount < 2)
        {
            Debug.LogError(
                "BikeBreakApartPresentation requires at least two active MeshRenderer parts under the intact bike visual.",
                this);
        }
    }

    public Transform BreakApart(Rigidbody sourceBody, GameplayTuning.PlayerDeathTuning tuning)
    {
        if (_isBroken)
        {
            return _focusTarget != null ? _focusTarget : transform;
        }

        _isBroken = true;
        if (_intactBikeVisual == null || tuning == null)
        {
            return transform;
        }

        List<Piece> pieces = CollectSourcePieces();
        if (pieces.Count < 2)
        {
            Debug.LogError("Bike breakup could not find enough active mesh parts; the intact bike will remain visible.", this);
            return transform;
        }

        Vector3 bikeCenter = CalculateBikeCenter(pieces);
        Vector3 inheritedVelocity = sourceBody != null ? sourceBody.linearVelocity : Vector3.zero;
        Vector3 bikeForward = transform.forward;
        Vector3 bikeRight = transform.right;
        _focusTarget = FindLargestPiece(pieces).Transform;
        DisableSourceColliders(sourceBody);

        for (int i = 0; i < pieces.Count; i++)
        {
            Piece piece = pieces[i];
            Transform pieceTransform = piece.Transform;
            pieceTransform.SetParent(null, true);
            _detachedPieceCount++;

            EnsurePieceCollider(piece);
            Rigidbody body = pieceTransform.GetComponent<Rigidbody>();
            if (body == null)
            {
                body = pieceTransform.gameObject.AddComponent<Rigidbody>();
            }

            body.mass = tuning.BikeBreakupPieceMass;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, tuning.BikeBreakupAngularSpeed);

            float angle = i * GOLDEN_ANGLE_RADIANS;
            Vector3 ringDirection = bikeRight * Mathf.Cos(angle) + bikeForward * Mathf.Sin(angle);
            Vector3 centerDirection = Vector3.ProjectOnPlane(piece.Renderer.bounds.center - bikeCenter, Vector3.up);
            Vector3 outwardDirection = centerDirection.sqrMagnitude > 0.0001f
                ? (centerDirection.normalized + ringDirection * 0.55f).normalized
                : ringDirection.normalized;
            float variation = Mathf.Lerp(0.82f, 1.18f, Mathf.Repeat(i * 0.6180339f, 1f));
            float normalizedVariation = Mathf.InverseLerp(0.82f, 1.18f, variation);

            body.linearVelocity =
                inheritedVelocity +
                outwardDirection * (tuning.BikeBreakupOutwardSpeed * variation) +
                Vector3.up * (tuning.BikeBreakupUpwardSpeed * Mathf.Lerp(0.82f, 1.12f, normalizedVariation)) +
                bikeForward * tuning.BikeBreakupForwardSpeed;

            Vector3 angularAxis = (outwardDirection + Vector3.up * 0.65f).normalized;
            body.angularVelocity = angularAxis * (tuning.BikeBreakupAngularSpeed * variation);
        }

        return _focusTarget != null ? _focusTarget : transform;
    }

    static void DisableSourceColliders(Rigidbody sourceBody)
    {
        if (sourceBody == null)
        {
            return;
        }

        Collider[] sourceColliders = sourceBody.GetComponents<Collider>();
        for (int i = 0; i < sourceColliders.Length; i++)
        {
            if (sourceColliders[i] != null)
            {
                sourceColliders[i].enabled = false;
            }
        }
    }

    List<Piece> CollectSourcePieces()
    {
        List<Piece> pieces = new List<Piece>();
        if (_intactBikeVisual == null)
        {
            return pieces;
        }

        MeshRenderer[] renderers = _intactBikeVisual.GetComponentsInChildren<MeshRenderer>(false);
        HashSet<Transform> seenTransforms = new HashSet<Transform>();
        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer renderer = renderers[i];
            if (renderer == null || !renderer.enabled || !seenTransforms.Add(renderer.transform))
            {
                continue;
            }

            pieces.Add(new Piece(renderer.transform, renderer));
        }

        return pieces;
    }

    static Vector3 CalculateBikeCenter(List<Piece> pieces)
    {
        Bounds combinedBounds = pieces[0].Renderer.bounds;
        for (int i = 1; i < pieces.Count; i++)
        {
            combinedBounds.Encapsulate(pieces[i].Renderer.bounds);
        }

        return combinedBounds.center;
    }

    static Piece FindLargestPiece(List<Piece> pieces)
    {
        Piece largest = pieces[0];
        float largestVolume = GetBoundsVolume(largest.Renderer.bounds);
        for (int i = 1; i < pieces.Count; i++)
        {
            float volume = GetBoundsVolume(pieces[i].Renderer.bounds);
            if (volume <= largestVolume)
            {
                continue;
            }

            largest = pieces[i];
            largestVolume = volume;
        }

        return largest;
    }

    static float GetBoundsVolume(Bounds bounds)
    {
        Vector3 size = bounds.size;
        return size.x * size.y * size.z;
    }

    static void EnsurePieceCollider(Piece piece)
    {
        if (piece.Transform.GetComponent<Collider>() != null)
        {
            return;
        }

        BoxCollider boxCollider = piece.Transform.gameObject.AddComponent<BoxCollider>();
        MeshFilter meshFilter = piece.Transform.GetComponent<MeshFilter>();
        if (meshFilter != null && meshFilter.sharedMesh != null)
        {
            Bounds meshBounds = meshFilter.sharedMesh.bounds;
            boxCollider.center = meshBounds.center;
            boxCollider.size = ClampColliderSize(meshBounds.size);
            return;
        }

        Bounds worldBounds = piece.Renderer.bounds;
        boxCollider.center = piece.Transform.InverseTransformPoint(worldBounds.center);
        Vector3 lossyScale = piece.Transform.lossyScale;
        boxCollider.size = ClampColliderSize(new Vector3(
            DivideByScale(worldBounds.size.x, lossyScale.x),
            DivideByScale(worldBounds.size.y, lossyScale.y),
            DivideByScale(worldBounds.size.z, lossyScale.z)));
    }

    static Vector3 ClampColliderSize(Vector3 size)
    {
        return new Vector3(
            Mathf.Max(MIN_COLLIDER_SIZE, size.x),
            Mathf.Max(MIN_COLLIDER_SIZE, size.y),
            Mathf.Max(MIN_COLLIDER_SIZE, size.z));
    }

    static float DivideByScale(float value, float scale)
    {
        return value / Mathf.Max(MIN_COLLIDER_SIZE, Mathf.Abs(scale));
    }

    readonly struct Piece
    {
        public Piece(Transform transform, MeshRenderer renderer)
        {
            Transform = transform;
            Renderer = renderer;
        }

        public Transform Transform { get; }
        public MeshRenderer Renderer { get; }
    }
}
