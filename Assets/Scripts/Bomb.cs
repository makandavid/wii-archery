using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A bomb floating beside the targets on some waves. It works like a small round target:
/// an arrow hits it when its path crosses the bomb's plane inside the bomb's radius.
/// Hitting a bomb costs points (the WaveManager does that) and the bomb shrinks away.
/// The WaveManager creates the live bombs from an inactive template object, so scaling
/// the template root scales both the model and the hit area.
/// </summary>
public class Bomb : MonoBehaviour
{
    [Tooltip("Hit radius in metres at scale 1. Should match the visible round body of the bomb.")]
    [SerializeField] private float radius = 0.5f;
    [Tooltip("How long the bomb takes to shrink away after it is hit.")]
    [SerializeField] private float popSeconds = 0.2f;

    private bool isHit;
    private float popTimer;
    private float popStartScale;

    private static readonly List<Bomb> allBombs = new List<Bomb>();

    private void OnEnable()
    {
        allBombs.Add(this);
    }

    private void OnDisable()
    {
        allBombs.Remove(this);
    }

    public void PrepareForSpawn()
    {
        isHit = false;
        popTimer = 0f;
    }

    public void MarkHit()
    {
        isHit = true;
        popTimer = popSeconds;
        popStartScale = transform.localScale.x;
    }

    private void Update()
    {
        if (popTimer <= 0f)
            return;

        popTimer -= Time.deltaTime;
        float shrunk = Mathf.Clamp01(popTimer / popSeconds) * popStartScale;
        transform.localScale = Vector3.one * shrunk;
        if (popTimer <= 0f)
            Destroy(gameObject);
    }

    public static bool TryHitSegment(Vector3 from, Vector3 to, out Bomb hitBomb, out Vector3 hitPoint)
    {
        foreach (Bomb bomb in allBombs)
        {
            if (!bomb.isHit && bomb.TryHit(from, to, out hitPoint))
            {
                hitBomb = bomb;
                return true;
            }
        }

        hitBomb = null;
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
        Vector3 local = transform.InverseTransformPoint(crossingPoint);
        if (new Vector2(local.x, local.y).magnitude > radius)
            return false;

        hitPoint = crossingPoint;
        return true;
    }
}
