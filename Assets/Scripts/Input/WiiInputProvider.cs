using UnityEngine;
using WiimoteApi;

/// <summary>
/// Wii Remote + Nunchuk input.
/// Right hand (Wii Remote): the IR pointer aims, A/B/+/Home/1 and the D-pad are menu buttons.
/// Left hand (Nunchuk): hold Z to nock an arrow, pull the Nunchuk back to start the draw,
/// release Z to fire. Hold C to hold your breath.
/// </summary>
public class WiiInputProvider : IInputProvider
{
    // A pull-back is detected when the Nunchuk accelerometer vector differs from the vector
    // at the moment Z was pressed by at least this much (about 100 raw units = 1 g).
    // The difference must last for PullBackHoldSeconds, so a stationary Nunchuk (sensor noise)
    // or a single bump cannot start a draw. Tune with the "pull-back" value in the debug overlay.
    public const float PullBackThreshold = 50f;
    public const float PullBackHoldSeconds = 0.08f;

    private readonly Wiimote wiimote;
    private readonly float fullDrawSeconds;

    // Previous frame values, used to detect button presses (edges).
    private bool prevA, prevB, prevPlusOrHome, prevOne;
    private bool prevUp, prevDown, prevLeft, prevRight;

    // Pull-back detection: accelerometer values stored when Z was pressed.
    private bool hasNockBaseline;
    private int nockBaseX, nockBaseY, nockBaseZ;
    private float pullBackHeldTime;

    // Draw state.
    private bool drawStarted;    // true after the pull-back gesture while Z is held
    private float drawStartTime; // unscaled time when the draw started
    private float currentDraw;   // 0..1, last computed draw power

    public WiiInputProvider(Wiimote wiimote, float fullDrawSeconds)
    {
        this.wiimote = wiimote;
        this.fullDrawSeconds = fullDrawSeconds;
        AimScreenPosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }

    public string DisplayName => "Wii Remote + Nunchuk";

    public Vector2 AimScreenPosition { get; private set; }
    public bool IsAimValid { get; private set; }

    public bool NockHeld { get; private set; }
    public float DrawAmount => currentDraw;
    public bool ReleasePressed { get; private set; }
    public bool HoldBreathHeld { get; private set; }

    public bool SubmitPressed { get; private set; }
    public bool BackPressed { get; private set; }
    public bool PausePressed { get; private set; }
    public bool RecalibratePressed { get; private set; }
    public Vector2 NavigatePressed { get; private set; }

    // Live pull-back amount and draw flag, shown in the debug overlay for tuning.
    public float PullBackAmount { get; private set; }
    public bool DrawStarted => drawStarted;

    public void Poll()
    {
        PollAim();
        PollButtons();
        PollNunchuk();
    }

    private void PollAim()
    {
        float[] pointing = wiimote.Ir.GetPointingPosition();

        // The library returns [-1, -1] when the sensor bar is not visible (pointer lost).
        IsAimValid = pointing[0] >= 0f && pointing[1] >= 0f;
        if (!IsAimValid)
            return; // keep the last known aim position

        // pointing is 0..1 with the origin in the bottom-left corner, the same as Input.mousePosition.
        // Clamp so the crosshair stays on screen when the remote points past the edges.
        float x = Mathf.Clamp01(pointing[0]) * Screen.width;
        float y = Mathf.Clamp01(pointing[1]) * Screen.height;
        AimScreenPosition = new Vector2(x, y);
    }

    private void PollButtons()
    {
        ButtonData b = wiimote.Button;

        // "Pressed" means the button went down this frame, not that it is being held.
        SubmitPressed = b.a && !prevA;
        BackPressed = b.b && !prevB;
        PausePressed = (b.plus || b.home) && !prevPlusOrHome;
        RecalibratePressed = b.one && !prevOne;

        Vector2 navigate = Vector2.zero;
        if (b.d_up && !prevUp) navigate.y += 1f;
        if (b.d_down && !prevDown) navigate.y -= 1f;
        if (b.d_left && !prevLeft) navigate.x -= 1f;
        if (b.d_right && !prevRight) navigate.x += 1f;
        NavigatePressed = navigate;

        prevA = b.a;
        prevB = b.b;
        prevPlusOrHome = b.plus || b.home;
        prevOne = b.one;
        prevUp = b.d_up;
        prevDown = b.d_down;
        prevLeft = b.d_left;
        prevRight = b.d_right;
    }

    private void PollNunchuk()
    {
        NunchuckData nunchuk = wiimote.Nunchuck;
        bool nockHeldNow = nunchuk != null && nunchuk.z;
        HoldBreathHeld = nunchuk != null && nunchuk.c;

        // Z was just pressed: nock a new arrow and remember the current accelerometer
        // values as the starting point for the pull-back gesture.
        if (nockHeldNow && !NockHeld)
        {
            drawStarted = false;
            currentDraw = 0f;
            PullBackAmount = 0f;
            pullBackHeldTime = 0f;

            if (nunchuk != null)
            {
                nockBaseX = nunchuk.accel[0];
                nockBaseY = nunchuk.accel[1];
                nockBaseZ = nunchuk.accel[2];
                hasNockBaseline = true;
            }
        }

        // Pull the Nunchuk back while holding Z: the accelerometer vector moves away from
        // the vector at the moment Z was pressed. The change has to stay above the threshold
        // for a moment, so a stationary Nunchuk (noise) or one accidental bump does nothing.
        if (nockHeldNow && hasNockBaseline)
        {
            Vector3 change = new Vector3(
                nunchuk.accel[0] - nockBaseX,
                nunchuk.accel[1] - nockBaseY,
                nunchuk.accel[2] - nockBaseZ);
            PullBackAmount = change.magnitude;

            if (!drawStarted)
            {
                if (PullBackAmount >= PullBackThreshold)
                    pullBackHeldTime += Time.unscaledDeltaTime;
                else
                    pullBackHeldTime = 0f;

                if (pullBackHeldTime >= PullBackHoldSeconds)
                {
                    drawStarted = true;
                    drawStartTime = Time.unscaledTime;
                }
            }
        }

        if (nockHeldNow && drawStarted)
            currentDraw = Mathf.Clamp01((Time.unscaledTime - drawStartTime) / fullDrawSeconds);

        // Releasing Z fires, but only if a pull-back started a draw and the Nunchuk is connected.
        ReleasePressed = NockHeld && !nockHeldNow && drawStarted && nunchuk != null;

        // On the release frame keep currentDraw (power reached at release) for gameplay to read.
        // On every other frame where nothing is held, the bow is relaxed.
        if (!nockHeldNow && !ReleasePressed)
        {
            currentDraw = 0f;
            drawStarted = false;
        }

        if (!nockHeldNow)
        {
            hasNockBaseline = false;
            PullBackAmount = 0f;
            pullBackHeldTime = 0f;
        }

        NockHeld = nockHeldNow;
    }
}
