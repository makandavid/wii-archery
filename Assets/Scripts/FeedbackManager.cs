using UnityEngine;
using WiimoteApi;

/// <summary>
/// LEDs and rumble on the Wii Remote. Lives on the persistent GameManager object and
/// does nothing when no remote is connected, so keyboard + mouse play is not affected.
/// LEDs show the draw power while drawing, otherwise the arrows left in the quiver.
/// Rumble warns when the draw is strong and plays short pulses for game events.
/// Every value is only sent to the remote when it changes, so there is no constant traffic.
/// </summary>
public class FeedbackManager : MonoBehaviour
{
    public static FeedbackManager Instance { get; private set; }

    [Header("Rumble")]
    [Tooltip("Rumble turns on when the draw power reaches this value (0..1).")]
    [SerializeField] private float tensionDrawThreshold = 0.9f;
    [Tooltip("Release pulse length in seconds.")]
    [SerializeField] private float releasePulseSeconds = 0.15f;
    [Tooltip("Short buzz when an arrow hits the target, in seconds.")]
    [SerializeField] private float hitBuzzSeconds = 0.08f;
    [Tooltip("Bullseye double pulse: on, off, on (seconds).")]
    [SerializeField] private float[] bullseyePattern = { 0.07f, 0.07f, 0.14f };
    [Tooltip("Out of arrows: three short pulses, on / off / on / off / on (seconds).")]
    [SerializeField] private float[] outOfArrowsPattern = { 0.1f, 0.1f, 0.1f, 0.1f, 0.1f };

    [Header("LEDs")]
    [Tooltip("Blink time in seconds: on for this long, then off for this long.")]
    [SerializeField] private float blinkSeconds = 0.3f;

    private Wiimote remote;
    private int lastLedMask = -1;
    private bool rumbleOn;

    private float[] pattern;
    private int patternStep;
    private float patternTimer;

    private BowController bow;

    private void Awake()
    {
        if (Instance != null && Instance != this)
            return;

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void PlayRelease()
    {
        PlayPattern(releasePulseSeconds);
    }

    public void PlayHit()
    {
        PlayPattern(hitBuzzSeconds);
    }

    public void PlayBullseye()
    {
        PlayPattern(bullseyePattern);
    }

    public void PlayOutOfArrows()
    {
        PlayPattern(outOfArrowsPattern);
    }

    private void Update()
    {
        Wiimote wiimote = InputManager.wiimote;
        if (wiimote == null || !WiimoteManager.HasWiimote())
        {
            remote = null;
            lastLedMask = -1;
            rumbleOn = false;
            StopPattern();
            return;
        }

        if (wiimote != remote)
        {
            remote = wiimote;
            lastLedMask = -1;
            rumbleOn = false;
        }

        WaveManager wave = WaveManager.Instance;
        bool paused = PauseMenu.IsPaused;
        bool playing = wave != null && wave.IsRunActive && !paused;

        bool drawing = false;
        float drawAmount = 0f;
        if (playing && InputRouter.Instance != null && InputRouter.Instance.Current != null)
        {
            IInputProvider input = InputRouter.Instance.Current;
            drawing = input.NockHeld && input.DrawAmount > 0f;
            drawAmount = input.DrawAmount;
        }

        if (paused || wave == null)
            StopPattern();

        bool outOfBreath = false;
        if (wave != null)
        {
            if (bow == null)
                bow = FindAnyObjectByType<BowController>();
            outOfBreath = playing && bow != null && bow.IsOutOfBreath;
        }

        UpdateRumble(playing && drawing && drawAmount >= tensionDrawThreshold);
        UpdateLeds(wave, playing, drawing, drawAmount, outOfBreath);
    }

    private void UpdateRumble(bool drawTension)
    {
        bool wanted = drawTension;

        if (pattern != null)
        {
            patternTimer -= Time.unscaledDeltaTime;
            while (patternTimer <= 0f)
            {
                patternStep++;
                if (patternStep >= pattern.Length)
                {
                    pattern = null;
                    break;
                }
                patternTimer += pattern[patternStep];
            }

            if (pattern != null)
                wanted = (patternStep % 2) == 0;
        }

        SetRumble(wanted);
    }

    private void UpdateLeds(WaveManager wave, bool playing, bool drawing, float drawAmount, bool outOfBreath)
    {
        int leds;
        if (wave == null)
        {
            leds = 1;
        }
        else if (playing && drawing)
        {
            leds = Mathf.CeilToInt(drawAmount * 4f);
        }
        else
        {
            float quiver = wave.StartingArrows > 0 ? (float)wave.ArrowsLeft / wave.StartingArrows : 0f;
            leds = Mathf.CeilToInt(quiver * 4f);
        }
        leds = Mathf.Clamp(leds, 0, 4);

        bool blink = playing && (wave.IsLastWave || outOfBreath);
        if (blink && blinkSeconds > 0f && Mathf.FloorToInt(Time.unscaledTime / blinkSeconds) % 2 == 1)
            leds = 0;

        int mask = leds == 0 ? 0 : (1 << leds) - 1;
        SetLeds(mask);
    }

    private void PlayPattern(params float[] onOffSeconds)
    {
        if (onOffSeconds == null || onOffSeconds.Length == 0)
            return;

        pattern = onOffSeconds;
        patternStep = 0;
        patternTimer = onOffSeconds[0];
    }

    private void StopPattern()
    {
        pattern = null;
        patternStep = 0;
        patternTimer = 0f;
    }

    private void SetRumble(bool on)
    {
        if (on == rumbleOn)
            return;

        rumbleOn = on;
        remote.RumbleOn = on;
        remote.SendStatusInfoRequest(); // the rumble bit travels with every report to the remote
    }

    private void SetLeds(int mask)
    {
        if (mask == lastLedMask)
            return;

        lastLedMask = mask;
        remote.SendPlayerLED((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0);
    }
}
