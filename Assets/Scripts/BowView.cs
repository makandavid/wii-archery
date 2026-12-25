using UnityEngine;

/// <summary>
/// First-person bow look. It only moves the bow models: the bow turns a little towards
/// the aim point, the nocked arrow slides back while the bow is drawn and disappears
/// for a moment after a shot. The gameplay is untouched - BowController still fires
/// the real arrows from FirePoint.
/// </summary>
public class BowView : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The bow model and its nocked arrow. The script moves and turns this object.")]
    [SerializeField] private Transform bowRig;
    [SerializeField] private Transform nockedArrow;

    [Header("Aim")]
    [Tooltip("How many degrees the bow turns when the aim is at the left or right screen edge.")]
    [SerializeField] private float aimYawDegrees = 8f;
    [Tooltip("How many degrees the bow tilts when the aim is at the top or bottom screen edge.")]
    [SerializeField] private float aimPitchDegrees = 6f;

    [Header("Draw")]
    [Tooltip("How far the nocked arrow is pulled back at full draw, in metres.")]
    [SerializeField] private float pullDistance = 0.16f;
    [Tooltip("How long the nocked arrow is hidden after a shot before a new one appears.")]
    [SerializeField] private float reloadSeconds = 0.35f;

    private Vector3 restPosition;
    private Quaternion restRotation;
    private Vector3 arrowRestPosition;
    private float reloadTimer;

    private void Awake()
    {
        if (bowRig == null)
            return;

        restPosition = bowRig.localPosition;
        restRotation = bowRig.localRotation;
        if (nockedArrow != null)
            arrowRestPosition = nockedArrow.localPosition;
    }

    private void Update()
    {
        if (bowRig == null)
            return;

        bool runActive = WaveManager.Instance == null || WaveManager.Instance.IsRunActive;
        if (bowRig.gameObject.activeSelf != runActive)
            bowRig.gameObject.SetActive(runActive);
        if (!runActive)
            return;

        InputRouter router = InputRouter.Instance;
        if (router == null || router.Current == null)
            return;
        IInputProvider input = router.Current;

        float aimX = 0f;
        float aimY = 0f;
        if (input.IsAimValid && Screen.width > 0 && Screen.height > 0)
        {
            aimX = Mathf.Clamp(input.AimScreenPosition.x / Screen.width * 2f - 1f, -1f, 1f);
            aimY = Mathf.Clamp(input.AimScreenPosition.y / Screen.height * 2f - 1f, -1f, 1f);
        }

        Quaternion aimRotation = Quaternion.Euler(-aimY * aimPitchDegrees, aimX * aimYawDegrees, 0f);
        bowRig.localPosition = restPosition;
        bowRig.localRotation = restRotation * aimRotation;

        float draw = input.NockHeld ? Mathf.Clamp01(input.DrawAmount) : 0f;
        if (nockedArrow == null)
            return;

        if (input.ReleasePressed)
            reloadTimer = reloadSeconds;
        else if (reloadTimer > 0f)
            reloadTimer -= Time.deltaTime;

        nockedArrow.gameObject.SetActive(reloadTimer <= 0f);
        nockedArrow.localPosition = arrowRestPosition + Vector3.back * (draw * pullDistance);
    }
}
