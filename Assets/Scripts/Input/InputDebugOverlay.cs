using UnityEngine;
using WiimoteApi;

/// <summary>
/// TEMPORARY test helper: draws what InputRouter currently reports on screen, plus raw Wii data.
/// Press F3 to show or hide it. Delete this file before the final build.
/// Add it to a scene object (for example the GameManager object) while testing.
/// </summary>
public class InputDebugOverlay : MonoBehaviour
{
    private bool visible = false;

    // Time (unscaled) when a one-frame event was last seen, so it stays readable for a moment.
    private float releaseTime = -10f;
    private float submitTime = -10f;
    private float backTime = -10f;
    private float pauseTime = -10f;
    private float recalibrateTime = -10f;
    private Vector2 lastNavigate;
    private float navigateTime = -10f;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3))
            visible = !visible;

        InputRouter router = InputRouter.Instance;
        if (router == null || router.Current == null)
            return;

        IInputProvider input = router.Current;
        float now = Time.unscaledTime;

        if (input.ReleasePressed) releaseTime = now;
        if (input.SubmitPressed) submitTime = now;
        if (input.BackPressed) backTime = now;
        if (input.PausePressed) pauseTime = now;
        if (input.RecalibratePressed) recalibrateTime = now;
        if (input.NavigatePressed != Vector2.zero)
        {
            lastNavigate = input.NavigatePressed;
            navigateTime = now;
        }
    }

    private void OnGUI()
    {
        if (!visible)
            return;

        InputRouter router = InputRouter.Instance;
        if (router == null || router.Current == null)
            return;

        IInputProvider input = router.Current;

        GUILayout.BeginArea(new Rect(10, 10, 640, 380), GUI.skin.box);
        GUILayout.Label("Provider: " + input.DisplayName);
        GUILayout.Label("Aim: " + input.AimScreenPosition + "   valid: " + input.IsAimValid);
        GUILayout.Label("NockHeld: " + input.NockHeld + "   Draw: " + input.DrawAmount.ToString("0.00"));
        GUILayout.Label("Release: " + Pulse("FIRE", releaseTime) + "   HoldBreath: " + input.HoldBreathHeld);
        GUILayout.Label("Submit: " + Pulse("A / Enter", submitTime)
            + "   Back: " + Pulse("B / Backspace", backTime)
            + "   Pause: " + Pulse("+ / Home / Esc", pauseTime));
        GUILayout.Label("Recalibrate: " + Pulse("1 / R", recalibrateTime)
            + "   Navigate: " + Pulse(lastNavigate.ToString(), navigateTime));

        // Extra detail while the Wii provider is active: did the pull-back start the draw?
        WiiInputProvider wii = input as WiiInputProvider;
        if (wii != null)
        {
            GUILayout.Label("Draw started: " + wii.DrawStarted
                + "   pull-back: " + wii.PullBackAmount.ToString("0")
                + " (starts at " + WiiInputProvider.PullBackThreshold.ToString("0")
                + " for " + WiiInputProvider.PullBackHoldSeconds.ToString("0.00") + " s)");
        }

        GUILayout.Label("F3: show/hide this overlay");

        GUILayout.Space(8f);
        GUILayout.Label("--- Wii diagnostics ---");
        GUILayout.Label(WiiStatusText());
        GUILayout.Label(WiiNunchukText());
        GUILayout.EndArea();
    }

    // Shows "[label]" for 0.4 s after the event, otherwise "-".
    private static string Pulse(string label, float lastTime)
    {
        return Time.unscaledTime - lastTime < 0.4f ? "[" + label + "]" : "-";
    }

    private static string WiiStatusText()
    {
        if (InputManager.inputs == null)
            return "InputManager.inputs is null (is the GameManager object in the scene?)";
        if (InputManager.wiimote == null)
            return "Remote: not found yet (searching every 2 s)";

        Wiimote wiimote = InputManager.wiimote;
        float age = Time.unscaledTime - InputManager.inputs.LastDataTime;
        return "Remote: found, extension: " + wiimote.current_ext + ", last data: " + age.ToString("0.00") + " s ago";
    }

    private string WiiNunchukText()
    {
        Wiimote wiimote = InputManager.wiimote;
        if (wiimote == null)
            return "IR: -   Nunchuk: -";

        float[] pointing = wiimote.Ir.GetPointingPosition();
        string text = "IR pointing: (" + pointing[0].ToString("0.00") + ", " + pointing[1].ToString("0.00") + ")";

        NunchuckData nunchuk = wiimote.Nunchuck;
        if (nunchuk == null)
            return text + "   Nunchuk: not detected";

        text += "   Nunchuk Z: " + nunchuk.z + "   C: " + nunchuk.c;
        text += "\nNunchuk accel: (" + nunchuk.accel[0] + ", " + nunchuk.accel[1] + ", " + nunchuk.accel[2] + ")"
            + "   stick: (" + nunchuk.stick[0] + ", " + nunchuk.stick[1] + ")";
        return text;
    }
}
