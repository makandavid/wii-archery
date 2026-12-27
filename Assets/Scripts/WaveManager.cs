using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs one game on the range: sends targets in waves, counts the arrows left, handles
/// hits and misses, and shows the end screen when the range is cleared or arrows run out.
/// The waves themselves are a list you can edit in the Inspector.
/// </summary>
public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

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
        [Tooltip("How many bombs float beside the target on this wave (0 = none). They use the bomb positions in order.")]
        public int bombCount = 0;
        [Tooltip("Which rings count on this wave: 0 = any ring, 50 = red rings only (inner or edge), 100 = bullseye only.")]
        public int minRingPoints = 0;
    }

    [Header("Waves (edit the list here)")]
    [SerializeField] private Wave[] waves =
    {
        new Wave { title = "Warm-up", targetCount = 3, targetScale = 1f, moveRange = 0f, moveSpeed = 0f },
        new Wave { title = "Moving Targets", targetCount = 3, targetScale = 1f, moveRange = 4f, moveSpeed = 1.6f },
        new Wave { title = "Faster Targets", targetCount = 3, targetScale = 1f, moveRange = 4.5f, moveSpeed = 3f },
        new Wave { title = "Bombs!", targetCount = 3, targetScale = 1f, moveRange = 0f, moveSpeed = 0f, bombCount = 2 },
        new Wave { title = "Red Rings Only", targetCount = 3, targetScale = 1f, moveRange = 4f, moveSpeed = 2.5f, bombCount = 3, minRingPoints = 50 },
        new Wave { title = "Bullseye Only", targetCount = 3, targetScale = 1f, moveRange = 4.5f, moveSpeed = 3.5f, bombCount = 3, minRingPoints = 100 },
        new Wave { title = "Bonus Target", targetCount = 1, targetScale = 0.5f, moveRange = 4.5f, moveSpeed = 4.5f, bombCount = 3 }
    };

    [Header("Rules")]
    [SerializeField] private int startingArrows = 26;
    [Tooltip("Points taken away when an arrow hits a bomb. The score never goes below zero.")]
    [SerializeField] private int bombPenalty = 40;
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

    [Header("Bombs")]
    [Tooltip("Inactive bomb in the scene. The WaveManager copies it for every bomb a wave shows.")]
    [SerializeField] private Bomb bombTemplate;
    [Tooltip("Where bombs float in world metres. One bomb uses position 0, two bombs positions 0 and 1, and so on.")]
    [SerializeField] private Vector3[] bombPositions =
    {
        new Vector3(-2.5f, 1.5f, -0.5f),
        new Vector3(2.5f, 1.5f, -0.5f),
        new Vector3(0f, 2f, -0.5f)
    };

    [Header("End screen")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endStatsText;
    [SerializeField] private TMP_Text playAgainText;
    [SerializeField] private TMP_Text mainMenuText;
    [SerializeField] private Color selectedOptionColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color optionColor = new Color(1f, 1f, 1f, 0.55f);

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
    private int targetIndex;
    private int arrowsLeft;
    private float stateTimer;
    private float feedTimer;
    private float moveDirection = 1f; // +1 = sliding right, -1 = sliding left
    private float popStartScale;
    private Arrow stuckArrow;
    private readonly List<Bomb> activeBombs = new List<Bomb>();
    private int arrowsInFlight;
    private int endChoice;

    public bool IsRunActive => state != State.RunEnded;
    public int ArrowsLeft => arrowsLeft;
    public int StartingArrows => startingArrows;
    public bool IsLastWave => waves != null && waves.Length > 0 && waveIndex >= waves.Length - 1;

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
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                    SpawnTarget();
                break;

            case State.TargetActive:
                MoveTarget();
                break;

            case State.TargetHit:
                stateTimer -= Time.deltaTime;
                float progress = 1f - Mathf.Clamp01(stateTimer / popSeconds);
                target.transform.localScale = Vector3.one * Mathf.Lerp(popStartScale, 0f, progress);
                if (stateTimer <= 0f)
                    FinishTarget();
                break;

            case State.NextTarget:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                    SpawnTarget();
                break;
        }
    }

    private void SpawnTarget()
    {
        HideBanner();
        Wave wave = waves[waveIndex];

        moveDirection = (targetIndex % 2 == 0) ? 1f : -1f;
        float startX;
        if (wave.moveRange > 0f)
            startX = -wave.moveRange * moveDirection;
        else
            startX = StaticX(targetIndex, wave.targetCount);

        target.transform.localPosition = new Vector3(startX, targetHeight, 0f);
        target.transform.localRotation = Quaternion.identity;
        target.transform.localScale = Vector3.one * wave.targetScale;
        target.PrepareForSpawn();
        target.gameObject.SetActive(true);

        state = State.TargetActive;
        SpawnBombs(wave);
    }

    private void SpawnBombs(Wave wave)
    {
        if (bombTemplate == null || bombPositions == null)
            return;

        int count = Mathf.Min(wave.bombCount, bombPositions.Length);
        for (int i = 0; i < count; i++)
        {
            Bomb bomb = Instantiate(bombTemplate, bombPositions[i], Quaternion.identity);
            bomb.name = "Bomb " + (i + 1);
            bomb.PrepareForSpawn();
            bomb.gameObject.SetActive(true);
            activeBombs.Add(bomb);
        }
    }

    private void ClearBombs()
    {
        foreach (Bomb bomb in activeBombs)
        {
            if (bomb != null)
                Destroy(bomb.gameObject);
        }
        activeBombs.Clear();
    }

    private float StaticX(int index, int count)
    {
        if (count <= 1)
            return 0f;

        return Mathf.Lerp(-staticSpread, staticSpread, index / (float)(count - 1));
    }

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

    public void ArrowHitTarget(Arrow arrow, Target hitTarget, Vector3 hitPoint)
    {
        arrowsInFlight--;

        if (state != State.TargetActive || hitTarget != target)
        {
            if (arrow != null)
                Destroy(arrow.gameObject);
            return;
        }

        int ringPoints = target.ScoreAt(hitPoint);

        // Some waves only accept certain rings: 100 = bullseye only, 50 = red rings only (inner or edge).
        int minRingPoints = waves[waveIndex].minRingPoints;
        int ring = target.RingIndexAt(hitPoint);
        bool ringAccepted = true;
        if (minRingPoints >= 100)
            ringAccepted = ring == Target.BullseyeRing;
        else if (minRingPoints >= 50)
            ringAccepted = ring == Target.InnerRing || ring == Target.EdgeRing;

        if (!ringAccepted)
        {
            if (ScoreManager.Instance != null)
                ScoreManager.Instance.RegisterMiss();
            ShowFeed("MISS - " + RingRequirement(minRingPoints));
            Destroy(arrow.gameObject);

            if (arrowsLeft <= 0 && arrowsInFlight <= 0)
                EndRun(false);
            return;
        }

        int gained = ringPoints;
        if (ScoreManager.Instance != null)
            gained = ScoreManager.Instance.RegisterHit(ringPoints);

        ShowFeed(RingName(ringPoints) + " +" + gained);
        AudioManager.Instance?.PlayTargetHit();
        if (ringPoints >= 100)
            FeedbackManager.Instance?.PlayBullseye();
        else
            FeedbackManager.Instance?.PlayHit();

        target.MarkHit();
        stuckArrow = arrow;
        popStartScale = target.transform.localScale.x;
        state = State.TargetHit;
        stateTimer = popSeconds;
    }

    public void ArrowHitBomb(Arrow arrow, Bomb bomb, Vector3 hitPoint)
    {
        arrowsInFlight--;

        if (arrow != null)
            Destroy(arrow.gameObject);

        if (state != State.TargetActive || !activeBombs.Contains(bomb))
            return;

        activeBombs.Remove(bomb);
        bomb.MarkHit();
        AudioManager.Instance?.PlayBombExplosion();

        int lost = bombPenalty;
        if (ScoreManager.Instance != null)
            lost = ScoreManager.Instance.RegisterBombHit(bombPenalty);
        ShowFeed("BOMB! -" + lost);

        if (arrowsLeft <= 0 && arrowsInFlight <= 0)
            EndRun(false);
    }

    public void ArrowMissed()
    {
        arrowsInFlight--;

        if (state == State.RunEnded)
            return;

        if (ScoreManager.Instance != null)
            ScoreManager.Instance.RegisterMiss();
        ShowFeed("MISS");

        if (arrowsLeft <= 0 && arrowsInFlight <= 0)
            EndRun(false);
    }

    private void FinishTarget()
    {
        ClearBombs();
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
            if (arrowsLeft <= 0)
            {
                EndRun(false);
                return;
            }
            state = State.NextTarget;
            stateTimer = nextTargetDelay;
            return;
        }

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
        ClearBombs();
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

        bool newHighScore = ScoreManager.Instance != null && ScoreManager.Instance.SaveHighScoreIfBetter();
        int highScore = ScoreManager.Instance != null ? ScoreManager.Instance.HighScore : score;

        if (endTitleText != null)
            endTitleText.text = won ? "Range Cleared!" : "Out of Arrows";
        if (endStatsText != null)
            endStatsText.text =
                "Score: " + score + "\n" +
                "High score: " + highScore + (newHighScore ? "  (New best!)" : "") + "\n" +
                "Targets hit: " + hits + " / " + TotalTargets() + "\n" +
                "Best combo: " + bestCombo + "\n" +
                "Arrows used: " + shots + " / " + startingArrows + "\n\n" +
                "Left / Right to choose, A / Enter to confirm";

        if (won)
        {
            AudioManager.Instance?.PlayWinJingle();
        }
        else
        {
            AudioManager.Instance?.PlayLoseSound();
            FeedbackManager.Instance?.PlayOutOfArrows(); // losing always means the arrows ran out
        }

        endChoice = 0;
        if (endPanel != null)
            endPanel.SetActive(true);
        UpdateEndOptions();
    }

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

    private static string RingRequirement(int minRingPoints)
    {
        if (minRingPoints >= 100) return "NEED BULLSEYE";
        if (minRingPoints >= 50) return "NEED RED RINGS";
        return "NEED " + minRingPoints + "+ RING";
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
