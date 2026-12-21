using UnityEngine;

/// <summary>
/// Keyboard + mouse input, used when no Wii Remote + Nunchuk is available.
/// Mouse aims, holding left mouse button (or Space) draws the bow,
/// releasing fires the arrow. Shift holds breath.
/// </summary>
public class KeyboardMouseProvider : IInputProvider
{
    private readonly float fullDrawSeconds;

    private bool wasHeld;            // was a draw in progress on the previous frame?
    private float drawStartTime = -1f; // unscaled time when the current draw began
    private float currentDraw;       // 0..1, last computed draw power

    public KeyboardMouseProvider(float fullDrawSeconds)
    {
        this.fullDrawSeconds = fullDrawSeconds;
    }

    public string DisplayName => "Keyboard + Mouse";
    public Vector2 AimScreenPosition => Input.mousePosition;
    public bool IsAimValid => true;

    public bool NockHeld { get; private set; }
    public float DrawAmount => currentDraw;
    public bool ReleasePressed { get; private set; }

    public bool HoldBreathHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
    public bool SubmitPressed => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    public bool BackPressed => Input.GetKeyDown(KeyCode.Backspace) || Input.GetMouseButtonDown(1);
    public bool PausePressed => Input.GetKeyDown(KeyCode.Escape);
    public bool RecalibratePressed => Input.GetKeyDown(KeyCode.R);
    public Vector2 NavigatePressed { get; private set; }

    public void Poll()
    {
        // Use unscaled time so drawing still works while the game is paused (timeScale = 0).
        bool heldNow = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);

        if (heldNow)
        {
            if (!wasHeld)
                drawStartTime = Time.unscaledTime; // first frame of a new draw
            currentDraw = Mathf.Clamp01((Time.unscaledTime - drawStartTime) / fullDrawSeconds);
        }

        // Fire only when a draw that was in progress ends this frame.
        ReleasePressed = wasHeld && !heldNow;

        // On the release frame keep currentDraw (power reached at release) for gameplay to read.
        // On every other frame where nothing is held, the bow is relaxed.
        if (!heldNow && !ReleasePressed)
        {
            currentDraw = 0f;
            drawStartTime = -1f;
        }

        wasHeld = heldNow;
        NockHeld = heldNow;

        // Edge-triggered direction: zero unless a direction key went down this frame.
        Vector2 navigate = Vector2.zero;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) navigate.y += 1f;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) navigate.y -= 1f;
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) navigate.x -= 1f;
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) navigate.x += 1f;
        NavigatePressed = navigate;
    }
}
