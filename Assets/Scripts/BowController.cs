using UnityEngine;

/// <summary>
/// The player's bow. Reads input through InputRouter, moves the crosshair (with sway and
/// hold-breath), and fires an arrow when the draw is released.
/// Attach this to the Main Camera.
/// </summary>
public class BowController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera aimCamera;
    [SerializeField] private RectTransform crosshair;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Arrow arrowPrefab;
    [Tooltip("Crosshair width and height in pixels.")]
    [SerializeField] private float crosshairSize = 24f;

    [Header("Shooting")]
    [Tooltip("Distance in metres to the plane the crosshair aims at (roughly the target plane).")]
    [SerializeField] private float aimDistance = 10f;
    [SerializeField] private float minLaunchSpeed = 18f;
    [SerializeField] private float maxLaunchSpeed = 32f;
    [Tooltip("Releases weaker than this do not fire (0..1).")]
    [SerializeField] private float minimumFireDraw = 0.15f;

    [Header("Sway and breath")]
    [Tooltip("How far the crosshair drifts in pixels at full draw.")]
    [SerializeField] private float maxSwayPixels = 60f;
    [SerializeField] private float swaySpeed = 1.5f;
    [Tooltip("Sway multiplier while holding breath: smaller means steadier.")]
    [SerializeField] private float holdBreathSteadyFactor = 0.2f;
    [SerializeField] private float breathSeconds = 3f;
    [SerializeField] private float breathRecoverySeconds = 2f;

    private Vector2 aimScreenPosition;
    private float breathRemaining;
    private bool breathAvailable = true;

    // Read by the HUD and feedback later.
    public bool IsSteadying { get; private set; }
    public float BreathRemaining => breathRemaining;

    private void Start()
    {
        if (aimCamera == null)
            aimCamera = Camera.main;

        if (crosshair != null)
            crosshair.sizeDelta = new Vector2(crosshairSize, crosshairSize);

        breathRemaining = breathSeconds;
        aimScreenPosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }

    private void Update()
    {
        InputRouter router = InputRouter.Instance;
        if (router == null || router.Current == null)
            return;

        IInputProvider input = router.Current;

        UpdateBreath(input);
        UpdateAim(input);

        if (input.ReleasePressed)
            Fire(input.DrawAmount);
    }

    private void UpdateBreath(IInputProvider input)
    {
        // Holding C (Shift) steadies the aim while drawing, until the breath runs out.
        IsSteadying = input.HoldBreathHeld && input.NockHeld && breathAvailable && breathRemaining > 0f;

        if (IsSteadying)
        {
            breathRemaining -= Time.deltaTime;
            if (breathRemaining <= 0f)
            {
                breathRemaining = 0f;
                breathAvailable = false; // must let go of C and recover fully before steadying again
            }
        }
        else if (!input.HoldBreathHeld)
        {
            breathRemaining += Time.deltaTime * (breathSeconds / breathRecoverySeconds);
            if (breathRemaining >= breathSeconds)
            {
                breathRemaining = breathSeconds;
                breathAvailable = true;
            }
        }
    }

    private void UpdateAim(IInputProvider input)
    {
        // While the pointer is invalid (Wii IR lost), keep the last valid aim and hide the crosshair.
        if (crosshair != null)
            crosshair.gameObject.SetActive(input.IsAimValid);
        if (!input.IsAimValid)
            return;

        // Sway grows with the draw power. DrawAmount is still set on the release frame,
        // so the arrow flies exactly where the crosshair is shown on that frame.
        float swayPixels = maxSwayPixels * input.DrawAmount;
        if (IsSteadying)
            swayPixels *= holdBreathSteadyFactor;

        // Two smooth pseudo-random drifts, one for X and one for Y.
        float t = Time.time * swaySpeed;
        Vector2 sway = new Vector2(
            Mathf.PerlinNoise(t, 0.37f) - 0.5f,
            Mathf.PerlinNoise(1.73f, t) - 0.5f) * (2f * swayPixels);

        aimScreenPosition = input.AimScreenPosition + sway;
        aimScreenPosition.x = Mathf.Clamp(aimScreenPosition.x, 0f, Screen.width);
        aimScreenPosition.y = Mathf.Clamp(aimScreenPosition.y, 0f, Screen.height);

        if (crosshair != null)
            crosshair.position = new Vector3(aimScreenPosition.x, aimScreenPosition.y, 0f);
    }

    private void Fire(float drawPower)
    {
        if (drawPower < minimumFireDraw)
        {
            Debug.Log("Bow: released too early, no shot (draw " + drawPower.ToString("0.00") + ")");
            return;
        }

        // Aim at the point where the crosshair ray reaches the target plane.
        Ray aimRay = aimCamera.ScreenPointToRay(aimScreenPosition);
        Vector3 aimPoint = aimRay.GetPoint(aimDistance);
        Vector3 direction = (aimPoint - firePoint.position).normalized;

        // A full draw launches the arrow faster, so it drops less on the way to the target.
        float speed = Mathf.Lerp(minLaunchSpeed, maxLaunchSpeed, drawPower);

        Arrow arrow = Instantiate(arrowPrefab, firePoint.position, Quaternion.LookRotation(direction));
        arrow.Launch(direction, speed);
    }
}
