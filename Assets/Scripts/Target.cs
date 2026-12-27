using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A round archery target facing the player. An arrow hits it when its path crosses the
/// target's plane inside the radius. Ring limits are fractions of the radius:
/// 0-25% bullseye, 25-50% inner, 50-75% outer, 75-100% edge.
///
/// The WaveManager moves and scales this one object for every target, so all hit tests
/// are done in the target's local space: scaling the root also scales the hit area.
/// No colliders or Rigidbody are needed.
/// </summary>
public class Target : MonoBehaviour
{
    [Tooltip("Radius of the target in metres at scale 1: half of the outer ring's diameter (3 / 2 = 1.5).")]
    [SerializeField] private float radius = 1.5f;

    [Header("Ring scores (bullseye to edge)")]
    [SerializeField] private int bullseyeScore = 100;
    [SerializeField] private int innerScore = 50;
    [SerializeField] private int outerScore = 25;
    [SerializeField] private int edgeScore = 10;

    public const int BullseyeRing = 0;
    public const int InnerRing = 1;
    public const int OuterRing = 2;
    public const int EdgeRing = 3;

    private const float BullseyeLimit = 0.25f;
    private const float InnerLimit = 0.5f;
    private const float OuterLimit = 0.75f;

    private bool isHit;

    private static readonly List<Target> allTargets = new List<Target>();

    private void OnEnable()
    {
        allTargets.Add(this);
    }

    private void OnDisable()
    {
        allTargets.Remove(this);
    }

    public void PrepareForSpawn()
    {
        isHit = false;
    }

    public void MarkHit()
    {
        isHit = true;
    }

    public static bool TryHitSegment(Vector3 from, Vector3 to, out Target hitTarget, out Vector3 hitPoint)
    {
        foreach (Target target in allTargets)
        {
            if (!target.isHit && target.TryHit(from, to, out hitPoint))
            {
                hitTarget = target;
                return true;
            }
        }

        hitTarget = null;
        hitPoint = Vector3.zero;
        return false;
    }

    private bool TryHit(Vector3 from, Vector3 to, out Vector3 hitPoint)
    {
        hitPoint = Vector3.zero;

        Vector3 normal = transform.forward;
        Vector3 segment = to - from;
        float denominator = Vector3.Dot(normal, segment);
        if (Mathf.Abs(denominator) < 0.0001f)
            return false; // arrow moves parallel to the plane

        float t = Vector3.Dot(normal, transform.position - from) / denominator;
        if (t < 0f || t > 1f)
            return false; // plane is not crossed during this step

        Vector3 crossingPoint = from + segment * t;
        if (ScoreAt(crossingPoint) == 0)
            return false; // crossed the plane outside the rings

        hitPoint = crossingPoint;
        return true;
    }

    public int RingIndexAt(Vector3 worldHitPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldHitPoint);
        float distance = new Vector2(local.x, local.y).magnitude / radius;

        if (distance <= BullseyeLimit) return BullseyeRing;
        if (distance <= InnerLimit) return InnerRing;
        if (distance <= OuterLimit) return OuterRing;
        if (distance <= 1f) return EdgeRing;
        return -1;
    }

    public int ScoreAt(Vector3 worldHitPoint)
    {
        switch (RingIndexAt(worldHitPoint))
        {
            case BullseyeRing: return bullseyeScore;
            case InnerRing: return innerScore;
            case OuterRing: return outerScore;
            case EdgeRing: return edgeScore;
            default: return 0;
        }
    }
}
