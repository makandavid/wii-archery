using UnityEngine;

/// <summary>
/// A fired arrow. Flies in a ballistic arc (simple gravity, no Rigidbody and no colliders)
/// and each frame checks whether its path crossed a target plane, so hits are exact:
/// an arrow only scores if it passes through the visible rings.
/// Attach to the arrow prefab.
/// </summary>
public class Arrow : MonoBehaviour
{
    [SerializeField] private float gravity = 9.81f;
    [SerializeField] private float maxFlightTime = 6f;
    [SerializeField] private float stickTime = 2f;

    private Vector3 velocity;
    private bool flying;
    private float flightTimeLeft;

    public void Launch(Vector3 direction, float speed)
    {
        velocity = direction.normalized * speed;
        transform.rotation = Quaternion.LookRotation(direction);
        flying = true;
        flightTimeLeft = maxFlightTime;
    }

    private void Update()
    {
        if (!flying)
            return;

        flightTimeLeft -= Time.deltaTime;
        if (flightTimeLeft <= 0f)
        {
            Destroy(gameObject); // flew off into the sky
            return;
        }

        // Move in a straight step for this frame, then bend the velocity with gravity.
        Vector3 step = velocity * Time.deltaTime;
        Vector3 nextPosition = transform.position + step;

        if (Target.TryHitSegment(transform.position, nextPosition, out Target target, out Vector3 hitPoint))
        {
            target.Hit(hitPoint);
            transform.position = hitPoint; // stick exactly where it crossed the target
            flying = false;
            Destroy(gameObject, stickTime);
            return;
        }

        transform.position = nextPosition;
        velocity += Vector3.down * (gravity * Time.deltaTime);
        transform.rotation = Quaternion.LookRotation(velocity);
    }
}
