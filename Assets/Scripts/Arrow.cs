using UnityEngine;

/// <summary>
/// A fired arrow. It flies in a simple ballistic arc (gravity only, no Rigidbody or colliders).
/// Each frame it checks whether its path crossed the target; if not, it is a miss once it
/// touches the ground or reaches the back wall, and it reports that to the WaveManager.
/// </summary>
public class Arrow : MonoBehaviour
{
    [SerializeField] private float gravity = 9.81f;
    [Tooltip("Z position of the back wall. An arrow that gets this far without a hit is a miss.")]
    [SerializeField] private float backWallZ = 35f;

    private Vector3 velocity;
    private bool flying;

    public void Launch(Vector3 direction, float speed)
    {
        velocity = direction.normalized * speed;
        transform.rotation = Quaternion.LookRotation(direction);
        flying = true;
    }

    private void Update()
    {
        if (!flying)
            return;

        Vector3 step = velocity * Time.deltaTime;
        Vector3 nextPosition = transform.position + step;

        if (Bomb.TryHitSegment(transform.position, nextPosition, out Bomb bomb, out Vector3 bombPoint))
        {
            transform.position = bombPoint;
            flying = false;
            if (WaveManager.Instance != null)
                WaveManager.Instance.ArrowHitBomb(this, bomb, bombPoint);
            return;
        }

        if (Target.TryHitSegment(transform.position, nextPosition, out Target target, out Vector3 hitPoint))
        {
            transform.position = hitPoint;
            flying = false;
            if (WaveManager.Instance != null)
                WaveManager.Instance.ArrowHitTarget(this, target, hitPoint);
            return;
        }

        if (nextPosition.y <= 0f || nextPosition.z >= backWallZ)
        {
            flying = false;
            if (WaveManager.Instance != null)
                WaveManager.Instance.ArrowMissed();
            Destroy(gameObject);
            return;
        }

        // Still flying
        transform.position = nextPosition;
        velocity += Vector3.down * (gravity * Time.deltaTime);
        transform.rotation = Quaternion.LookRotation(velocity);
    }
}
