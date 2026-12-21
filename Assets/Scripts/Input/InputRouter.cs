using UnityEngine;
using WiimoteApi;

/// <summary>
/// Single access point for player input. Gameplay scripts read
/// InputRouter.Instance.Current and never call UnityEngine.Input or WiimoteApi directly.
/// The router picks the Wii Remote + Nunchuk when they are ready, otherwise keyboard + mouse.
/// It survives scene loads and is created automatically, so it needs no Inspector setup.
/// </summary>
public class InputRouter : PersistentSingleton<InputRouter>
{
    [SerializeField] private float fullDrawSeconds = 1f;
    [SerializeField] private float providerCheckInterval = 0.5f;

    private KeyboardMouseProvider keyboardMouse;
    private WiiInputProvider wii;
    private float nextProviderCheckTime;

    // The provider gameplay should read this frame.
    public IInputProvider Current { get; private set; }

    protected override void Awake()
    {
        // A second copy (for example from a reloaded scene) must not replace the original.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        base.Awake();

        // Start with keyboard + mouse. UpdateProvider() switches to the Wii Remote when it is ready.
        keyboardMouse = new KeyboardMouseProvider(fullDrawSeconds);
        Current = keyboardMouse;
    }

    private void Update()
    {
        // Every half second, check whether the active provider should change.
        if (Time.unscaledTime >= nextProviderCheckTime)
        {
            nextProviderCheckTime = Time.unscaledTime + providerCheckInterval;
            UpdateProvider();
        }

        if (Current != null)
            Current.Poll();
    }

    private void UpdateProvider()
    {
        if (IsWiiReady())
        {
            if (Current != wii)
            {
                wii = new WiiInputProvider(InputManager.wiimote, fullDrawSeconds);
                Current = wii;
                Debug.Log("Input: using Wii Remote + Nunchuk");
            }
        }
        else if (Current != keyboardMouse)
        {
            Current = keyboardMouse;
            wii = null;
            Debug.Log("Input: using keyboard + mouse");
        }
    }

    private bool IsWiiReady()
    {
        if (InputManager.inputs == null || InputManager.wiimote == null)
            return false;
        if (!WiimoteManager.HasWiimote())
            return false;
        // The remote sends reports many times per second. If nothing arrived for 1.5 s it is gone.
        if (Time.unscaledTime - InputManager.inputs.LastDataTime > 1.5f)
            return false;
        // The Nunchuk is needed for nocking and drawing.
        return InputManager.wiimote.current_ext == ExtensionController.NUNCHUCK;
    }

    // Runs once after the first scene loads: create the router if the scene does not contain one.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureExists()
    {
        if (Instance != null)
            return;

        var go = new GameObject("InputRouter (auto)");
        go.AddComponent<InputRouter>();
    }
}
