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

    // Ring limits as a fraction of the radius, matching the ring scales in the scene.
    private const float BullseyeLimit = 0.25f;
    private const float InnerLimit = 0.5f;
    private const float OuterLimit = 0.75f;

    // True after an arrow has hit this target, until the WaveManager prepares it for the next spawn.
    // A popping target cannot be hit a second time.
    private bool isHit;

    // All active targets in the scene, so arrows can check them without colliders.
    private static readonly List<Target> allTargets = new List<Target>();

    private void OnEnable()
    {
        allTargets.Add(this);
    }

    private void OnDisable()
    {
        allTargets.Remove(this);
    }

    // Makes the target hittable again. Called right before it is shown for a new target.
    public void PrepareForSpawn()
    {
        isHit = false;
    }

    // Marks the target as used, so another arrow flying through the pop does not score.
    public void MarkHit()
    {
        isHit = true;
    }

    // Checks whether the arrow's step from "from" to "to" crosses any hittable target's plane
    // inside its radius. Called once per arrow per frame.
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
        if (ScoreAt(crossingPoint) == 0)
            return false; // crossed the plane outside the rings: a miss

        hitPoint = crossingPoint;
        return true;
    }

    // How many points a hit at this world position is worth (0 = outside the target).
    public int ScoreAt(Vector3 worldHitPoint)
    {
        // Work in the target's own X/Y so a moved or scaled target is handled automatically.
        Vector3 local = transform.InverseTransformPoint(worldHitPoint);
        float distance = new Vector2(local.x, local.y).magnitude / radius;

        if (distance <= BullseyeLimit) return bullseyeScore;
        if (distance <= InnerLimit) return innerScore;
        if (distance <= OuterLimit) return outerScore;
        if (distance <= 1f) return edgeScore;
        return 0;
    }
}
