using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A round archery target facing the player. An arrow scores when its path crosses the
/// target's plane inside the radius. Ring limits are fractions of the radius:
/// 0-25% bullseye, 25-50% inner, 50-75% outer, 75-100% edge.
///
/// Editor setup: this script goes on an empty root at the target centre, rotation (0,0,0),
/// scale (1,1,1). Add the visual rings as children (no colliders needed):
///   Ring_Edge      position (0, 0,  0.00)  scale (3.00, 3.00, 0.3)
///   Ring_Outer     position (0, 0, -0.16)  scale (2.25, 2.25, 0.2)
///   Ring_Inner     position (0, 0, -0.27)  scale (1.50, 1.50, 0.2)
///   Ring_Bullseye  position (0, 0, -0.38)  scale (0.75, 0.75, 0.2)
/// The X/Y scale is the ring's diameter in metres, so the edge ring is 3 m wide (radius 1.5).
/// </summary>
public class Target : MonoBehaviour
{
    [Tooltip("Radius of the target in metres: half of the outer ring's X/Y scale (3 / 2 = 1.5).")]
    [SerializeField] private float radius = 1.5f;

    [Header("Ring scores (bullseye to edge)")]
    [SerializeField] private int bullseyeScore = 100;
    [SerializeField] private int innerScore = 50;
    [SerializeField] private int outerScore = 25;
    [SerializeField] private int edgeScore = 10;

    // Ring limits as a fraction of the radius, matching the ring scales above.
    private const float BullseyeLimit = 0.25f;
    private const float InnerLimit = 0.5f;
    private const float OuterLimit = 0.75f;

    // All targets in the scene, so arrows can check them without any colliders.
    private static readonly List<Target> allTargets = new List<Target>();

    private void OnEnable()
    {
        allTargets.Add(this);
    }

    private void OnDisable()
    {
        allTargets.Remove(this);
    }

    // Checks whether the arrow's step from "from" to "to" crosses any target plane
    // inside the target radius. Called once per arrow per frame.
    public static bool TryHitSegment(Vector3 from, Vector3 to, out Target hitTarget, out Vector3 hitPoint)
    {
        foreach (Target target in allTargets)
        {
            if (target.TryHit(from, to, out hitPoint))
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

        // The target plane goes through the target centre and faces along its local Z.
        Vector3 normal = transform.forward;
        Vector3 segment = to - from;
        float denominator = Vector3.Dot(normal, segment);
        if (Mathf.Abs(denominator) < 0.0001f)
            return false; // arrow moves parallel to the plane

        // Where along this step (0 = from, 1 = to) does the arrow cross the plane?
        float t = Vector3.Dot(normal, transform.position - from) / denominator;
        if (t < 0f || t > 1f)
            return false; // plane is not crossed during this step

        Vector3 crossingPoint = from + segment * t;

        // Measure how far the crossing point is from the centre, in the target's own X/Y.
        Vector3 local = transform.InverseTransformPoint(crossingPoint);
        float distance = new Vector2(local.x, local.y).magnitude / radius;
        if (distance > 1f)
            return false; // crossed the plane outside the rings: a miss

        hitPoint = crossingPoint;
        return true;
    }

    public void Hit(Vector3 worldHitPoint)
    {
        Vector3 local = transform.InverseTransformPoint(worldHitPoint);
        float distance = new Vector2(local.x, local.y).magnitude / radius;

        int score = 0;
        if (distance <= BullseyeLimit) score = bullseyeScore;
        else if (distance <= InnerLimit) score = innerScore;
        else if (distance <= OuterLimit) score = outerScore;
        else if (distance <= 1f) score = edgeScore;

        if (score > 0 && ScoreManager.Instance != null)
            ScoreManager.Instance.AddScore(score);
    }
}
