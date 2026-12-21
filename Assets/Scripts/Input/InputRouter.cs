using UnityEngine;

/// <summary>
/// Single access point for player input. Gameplay scripts read
/// InputRouter.Instance.Current and never call UnityEngine.Input or WiimoteApi directly.
/// The router survives scene loads and is created automatically, so it needs no Inspector setup.
/// </summary>
public class InputRouter : PersistentSingleton<InputRouter>
{
    [SerializeField] private float mouseFullDrawSeconds = 1f;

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

        // For now always use keyboard + mouse.
        // Later a WiiInputProvider will be created here and selected when a remote + Nunchuk are ready.
        Current = new KeyboardMouseProvider(mouseFullDrawSeconds);
    }

    private void Update()
    {
        if (Current != null)
            Current.Poll();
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
