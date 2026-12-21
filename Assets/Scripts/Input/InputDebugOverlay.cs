using UnityEngine;

/// <summary>
/// TEMPORARY test helper: draws what InputRouter currently reports on screen.
/// Press F3 to show or hide it. Delete this file before the final build.
/// It creates itself automatically, so no Inspector setup is needed.
/// </summary>
public class InputDebugOverlay : MonoBehaviour
{
    private bool visible = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureExists()
    {
        if (FindAnyObjectByType<InputDebugOverlay>() != null)
            return;

        var go = new GameObject("InputDebugOverlay (auto)");
        go.AddComponent<InputDebugOverlay>();
        DontDestroyOnLoad(go);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3))
            visible = !visible;
    }

    private void OnGUI()
    {
        if (!visible)
            return;

        InputRouter router = InputRouter.Instance;
        if (router == null || router.Current == null)
            return;

        IInputProvider input = router.Current;

        GUILayout.BeginArea(new Rect(10, 10, 460, 250), GUI.skin.box);
        GUILayout.Label("Provider: " + input.DisplayName);
        GUILayout.Label("Aim: " + input.AimScreenPosition + "   valid: " + input.IsAimValid);
        GUILayout.Label("NockHeld: " + input.NockHeld + "   Draw: " + input.DrawAmount.ToString("0.00"));
        GUILayout.Label("Release: " + input.ReleasePressed + "   HoldBreath: " + input.HoldBreathHeld);
        GUILayout.Label("Submit: " + input.SubmitPressed + "   Back: " + input.BackPressed + "   Pause: " + input.PausePressed);
        GUILayout.Label("Recalibrate: " + input.RecalibratePressed + "   Navigate: " + input.NavigatePressed);
        GUILayout.Label("F3: show/hide this overlay");
        GUILayout.EndArea();
    }
}
