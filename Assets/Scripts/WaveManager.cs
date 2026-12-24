using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs one game on the range: sends targets in waves, counts the arrows left, handles
/// hits and misses, and shows the end screen when the range is cleared or arrows run out.
/// Put it on the "WaveManager" object in the Game scene and assign the HUD fields.
/// The waves themselves are a list you can edit in the Inspector.
/// </summary>
public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    // One wave of targets. The scene has one Target object; the WaveManager moves and
    // scales it for every target, so a wave only says how many targets it has and how they behave.
    [System.Serializable]
    public class Wave
    {
        public string title = "Wave";
        public int targetCount = 3;
        [Tooltip("1 = full size target (3 m diameter), 0.5 = half size bonus target.")]
        public float targetScale = 1f;
        [Tooltip("How far the target slides left and right in metres. 0 = it stays still.")]
        public float moveRange = 0f;
        [Tooltip("How fast the target slides in metres per second.")]
        public float moveSpeed = 0f;
    }

    [Header("Waves (edit the list here)")]
    [SerializeField] private Wave[] waves =
    {
        new Wave { title = "Warm-up", targetCount = 3, targetScale = 1f, moveRange = 0f, moveSpeed = 0f },
        new Wave { title = "Moving Targets", targetCount = 3, targetScale = 1f, moveRange = 4f, moveSpeed = 1.6f },
        new Wave { title = "Faster Targets", targetCount = 3, targetScale = 1f, moveRange = 4.5f, moveSpeed = 3f },
        new Wave { title = "Bonus Target", targetCount = 1, targetScale = 0.5f, moveRange = 4.5f, moveSpeed = 4.5f }
    };

    [Header("Rules")]
    [SerializeField] private int startingArrows = 12;
    [Tooltip("How long the wave title banner stays on screen before the first target appears.")]
    [SerializeField] private float waveIntroSeconds = 1.3f;
    [Tooltip("How long a hit target takes to shrink away.")]
    [SerializeField] private float popSeconds = 0.2f;
    [Tooltip("Short pause between two targets of the same wave.")]
    [SerializeField] private float nextTargetDelay = 0.45f;
    [Tooltip("Static targets are placed at -spread, 0, +spread, ... in metres.")]
    [SerializeField] private float staticSpread = 3.2f;
    [Tooltip("Height of the target centre above the ground in metres.")]
    [SerializeField] private float targetHeight = 1.7f;
    [Tooltip("How long a hit/miss message stays under the crosshair.")]
    [SerializeField] private float feedSeconds = 1.1f;

    [Header("HUD references")]
    [SerializeField] private Target target;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text arrowsText;
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private TMP_Text feedText;

    [Header("End screen")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endStatsText;
    [SerializeField] private TMP_Text playAgainText;
    [SerializeField] private TMP_Text mainMenuText;
    [SerializeField] private Color selectedOptionColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color optionColor = new Color(1f, 1f, 1f, 0.55f);

    // What the game is doing right now.
    private enum State
    {
        WaveIntro,    // showing the wave banner, waiting to show the first target
        TargetActive, // a target is on screen: it can be hit and it moves if the wave says so
        TargetHit,    // the target was hit and is shrinking away
        NextTarget,   // short pause before the next target in the same wave appears
        RunEnded      // the end screen is shown
    }

    private State state = State.WaveIntro;
    private int waveIndex;
    private int targetIndex;      // which target of the current wave is on screen (0..targetCount-1)
    private int arrowsLeft;
    private float stateTimer;     // counts down during WaveIntro / TargetHit / NextTarget
    private float feedTimer;      // counts down for the hit/miss message
    private float moveDirection = 1f; // +1 = sliding right, -1 = sliding left
    private float popStartScale;  // scale of the target when it was hit (1 or 0.5)
    private Arrow stuckArrow;     // the arrow that hit the target; removed when the pop ends
    private int arrowsInFlight;   // arrows that were fired and have not hit or landed yet
    private int endChoice;        // 0 = Play Again, 1 = Main Menu

    // The bow checks this: no aiming or shooting while the end screen is open.
    public bool IsRunActive => state != State.RunEnded;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        if (waves == null || waves.Length == 0)
        {
            Debug.LogError("WaveManager needs at least one wave.");
            enabled = false;
            return;
        }

        StartRun();
    }

    private void StartRun()
    {
        if (ScoreManager.Instance != null)
            ScoreManager.Instance.ResetRun();
        if (endPanel != null)
            endPanel.SetActive(false);
        if (feedText != null)
            feedText.text = "";
        if (target != null)
            target.gameObject.SetActive(false);

        waveIndex = 0;
        targetIndex = 0;
        arrowsLeft = startingArrows;
        arrowsInFlight = 0;
        stuckArrow = null;

        UpdateHud();
        BeginWave();
    }

    private void BeginWave()
    {
        Wave wave = waves[waveIndex];
        state = State.WaveIntro;
        stateTimer = waveIntroSeconds;
        UpdateHud();
        ShowBanner("Wave " + (waveIndex + 1) + " - " + wave.title);
    }

    private void Update()
    {
        UpdateFeed();

        if (state == State.RunEnded)
        {
            UpdateEndMenu();
            return;
        }

        switch (state)
        {
            case State.WaveIntro:
                // Show the banner for a moment, then the first target of this wave.
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                    SpawnTarget();
                break;

            case State.TargetActive:
                MoveTarget();
                break;

            case State.TargetHit:
                // Shrink the hit target from its full size to zero over popSeconds.
                stateTimer -= Time.deltaTime;
                float progress = 1f - Mathf.Clamp01(stateTimer / popSeconds);
                target.transform.localScale = Vector3.one * Mathf.Lerp(popStartScale, 0f, progress);
                if (stateTimer <= 0f)
                    FinishTarget();
                break;

            case State.NextTarget:
                // Short pause, then the next target of the same wave.
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                    SpawnTarget();
                break;
        }
    }

    // Puts the next target of the current wave at its starting position and size.
    private void SpawnTarget()
    {
        HideBanner();
        Wave wave = waves[waveIndex];

        // Moving targets start at one edge of their range and slide across. Every other
        // target starts from the opposite side. Static targets are spread left / center / right.
        moveDirection = (targetIndex % 2 == 0) ? 1f : -1f;
        float startX;
        if (wave.moveRange > 0f)
            startX = -wave.moveRange * moveDirection;
        else
            startX = StaticX(targetIndex, wave.targetCount);

        // The root's local space is what the ring hit test uses, so scaling the root
        // also scales the actual target size (0.5 = half-size target).
        target.transform.localPosition = new Vector3(startX, targetHeight, 0f);
        target.transform.localRotation = Quaternion.identity;
        target.transform.localScale = Vector3.one * wave.targetScale;
        target.PrepareForSpawn();
        target.gameObject.SetActive(true);

        state = State.TargetActive;
    }

    // For 3 static targets this returns -staticSpread, 0, +staticSpread.
    private float StaticX(int index, int count)
    {
        if (count <= 1)
            return 0f;

        return Mathf.Lerp(-staticSpread, staticSpread, index / (float)(count - 1));
    }

    // Slides the target left and right between -moveRange and +moveRange (a ping-pong move).
    private void MoveTarget()
    {
        Wave wave = waves[waveIndex];
        if (wave.moveRange <= 0f || wave.moveSpeed <= 0f)
            return; // static wave

        Vector3 position = target.transform.localPosition;
        position.x += moveDirection * wave.moveSpeed * Time.deltaTime;

        if (position.x >= wave.moveRange)
        {
            position.x = wave.moveRange;
            moveDirection = -1f; // turn around at the right edge
        }
        else if (position.x <= -wave.moveRange)
        {
            position.x = -wave.moveRange;
            moveDirection = 1f;  // turn around at the left edge
        }

        target.transform.localPosition = position;
    }

    // Called by BowController.Fire right before an arrow is created.
    // Returns false when there is no target to shoot at or the quiver is empty.
    public bool TryUseArrow()
    {
        if (state != State.TargetActive || arrowsLeft <= 0)
            return false;

        arrowsLeft--;
        arrowsInFlight++;
        if (ScoreManager.Instance != null)
            ScoreManager.Instance.RegisterShot();
        UpdateHud();
        return true;
    }

    // Called by the arrow when its path crossed the target.
    public void ArrowHitTarget(Arrow arrow, Target hitTarget, Vector3 hitPoint)
    {
        arrowsInFlight--; // this arrow has arrived

        if (state != State.TargetActive || hitTarget != target)
        {
            // Safety: the target was already hit or the run is over. Drop the arrow.
            if (arrow != null)
                Destroy(arrow.gameObject);
            return;
        }

        int ringPoints = target.ScoreAt(hitPoint);
        int gained = ringPoints;
        if (ScoreManager.Instance != null)
            gained = ScoreManager.Instance.RegisterHit(ringPoints);

        ShowFeed(RingName(ringPoints) + " +" + gained);

        // The target can no longer be hit, and Update() shrinks it away in State.TargetHit.
        target.MarkHit();
        stuckArrow = arrow;
        popStartScale = target.transform.localScale.x;
        state = State.TargetHit;
        stateTimer = popSeconds;
    }

    // Called by the arrow when it touched the ground or the back wall without hitting the target.
    public void ArrowMissed()
    {
        arrowsInFlight--; // this arrow has landed (or the run already ended)

        if (state == State.RunEnded)
            return;

        if (ScoreManager.Instance != null)
            ScoreManager.Instance.RegisterMiss();
        ShowFeed("MISS");

        // If that was the last arrow and no other arrow is still flying, there is nothing
        // left to shoot with. (A slower last arrow may still be on its way to the target.)
        if (arrowsLeft <= 0 && arrowsInFlight <= 0)
            EndRun(false);
    }

    // Called when the shrink animation of a hit target has finished.
    private void FinishTarget()
    {
        if (stuckArrow != null)
        {
            Destroy(stuckArrow.gameObject);
            stuckArrow = null;
        }
        target.gameObject.SetActive(false);

        targetIndex++;
        Wave wave = waves[waveIndex];

        if (targetIndex < wave.targetCount)
        {
            // More targets in this wave: short pause, then the next one.
            if (arrowsLeft <= 0)
            {
                EndRun(false);
                return;
            }
            state = State.NextTarget;
            stateTimer = nextTargetDelay;
            return;
        }

        // This wave is finished. Move on to the next wave, or win after the last one.
        waveIndex++;
        targetIndex = 0;

        if (waveIndex >= waves.Length)
        {
            EndRun(true);
            return;
        }
        if (arrowsLeft <= 0)
        {
            EndRun(false);
            return;
        }

        BeginWave();
    }

    private void EndRun(bool won)
    {
        if (state == State.RunEnded)
            return;

        state = State.RunEnded;
        if (stuckArrow != null)
        {
            Destroy(stuckArrow.gameObject);
            stuckArrow = null;
        }
        if (target != null)
            target.gameObject.SetActive(false);
        HideBanner();

        int score = ScoreManager.Instance != null ? ScoreManager.Instance.Score : 0;
        int hits = ScoreManager.Instance != null ? ScoreManager.Instance.Hits : 0;
        int bestCombo = ScoreManager.Instance != null ? ScoreManager.Instance.BestCombo : 0;
        int shots = ScoreManager.Instance != null ? ScoreManager.Instance.Shots : 0;

        if (endTitleText != null)
            endTitleText.text = won ? "Range Cleared!" : "Out of Arrows";
        if (endStatsText != null)
            endStatsText.text =
                "Score: " + score + "\n" +
                "Targets hit: " + hits + " / " + TotalTargets() + "\n" +
                "Best combo: " + bestCombo + "\n" +
                "Arrows used: " + shots + " / " + startingArrows + "\n\n" +
                "Left / Right to choose, A / Enter to confirm";

        endChoice = 0;
        if (endPanel != null)
            endPanel.SetActive(true);
        UpdateEndOptions();
    }

    // Reads the input while the end screen is open: left/right picks an option, submit confirms.
    private void UpdateEndMenu()
    {
        if (InputRouter.Instance == null || InputRouter.Instance.Current == null)
            return;

        IInputProvider input = InputRouter.Instance.Current;

        if (input.NavigatePressed.x < -0.5f)
        {
            endChoice = 0;
            UpdateEndOptions();
        }
        else if (input.NavigatePressed.x > 0.5f)
        {
            endChoice = 1;
            UpdateEndOptions();
        }

        if (!input.SubmitPressed)
            return;

        if (endChoice == 0)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name); // Play Again
        else
            SceneManager.LoadScene("MainMenu");
    }

    private void UpdateEndOptions()
    {
        if (playAgainText != null)
            playAgainText.color = endChoice == 0 ? selectedOptionColor : optionColor;
        if (mainMenuText != null)
            mainMenuText.color = endChoice == 1 ? selectedOptionColor : optionColor;
    }

    private int TotalTargets()
    {
        int total = 0;
        foreach (Wave wave in waves)
            total += wave.targetCount;
        return total;
    }

    private static string RingName(int ringPoints)
    {
        if (ringPoints >= 100) return "BULLSEYE!";
        if (ringPoints >= 50) return "INNER RING";
        if (ringPoints >= 25) return "OUTER RING";
        return "EDGE";
    }

    private void ShowBanner(string message)
    {
        if (bannerText == null)
            return;

        bannerText.text = message;
        bannerText.gameObject.SetActive(true);
    }

    private void HideBanner()
    {
        if (bannerText != null)
            bannerText.gameObject.SetActive(false);
    }

    private void ShowFeed(string message)
    {
        if (feedText == null)
            return;

        feedText.text = message;
        feedTimer = feedSeconds;
    }

    private void UpdateFeed()
    {
        if (feedTimer <= 0f)
            return;

        feedTimer -= Time.deltaTime;
        if (feedTimer <= 0f && feedText != null)
            feedText.text = "";
    }

    private void UpdateHud()
    {
        if (waveText != null)
            waveText.text = waveIndex < waves.Length ? "Wave " + (waveIndex + 1) + " / " + waves.Length : "";
        if (arrowsText != null)
            arrowsText.text = "Arrows: " + arrowsLeft;
    }
}
