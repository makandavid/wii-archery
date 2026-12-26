using TMPro;
using UnityEngine;

/// <summary>
/// Keeps the score, combo and statistics for one run, and shows score + combo in the HUD.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public const string HighScoreKey = "HighScore";

    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text comboText;

    [Header("Combo")]
    [Tooltip("Bonus for each hit already in the current streak: 2nd hit +10, 3rd +20, ...")]
    [SerializeField] private int comboBonusPerHit = 10;
    [Tooltip("The combo bonus added to one hit never goes above this.")]
    [SerializeField] private int maxComboBonus = 30;

    public int Score { get; private set; }
    public int HighScore { get; private set; }
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }
    public int Hits { get; private set; }
    public int Shots { get; private set; }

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
        HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        UpdateHud();
    }

    public bool SaveHighScoreIfBetter()
    {
        if (Score <= HighScore)
            return false;

        HighScore = Score;
        PlayerPrefs.SetInt(HighScoreKey, HighScore);
        PlayerPrefs.Save();
        return true;
    }

    public void ResetRun()
    {
        Score = 0;
        Combo = 0;
        BestCombo = 0;
        Hits = 0;
        Shots = 0;
        UpdateHud();
    }

    public void RegisterShot()
    {
        Shots++;
    }

    public int RegisterHit(int ringPoints)
    {
        int comboBonus = Mathf.Min(Combo * comboBonusPerHit, maxComboBonus);
        int gained = ringPoints + comboBonus;

        Score += gained;
        Combo++;
        Hits++;
        if (Combo > BestCombo)
            BestCombo = Combo;

        UpdateHud();
        return gained;
    }

    public void RegisterMiss()
    {
        Combo = 0;
        UpdateHud();
    }

    public int RegisterBombHit(int penalty)
    {
        int lost = Mathf.Min(Score, Mathf.Max(0, penalty));
        Score -= lost;
        Combo = 0;
        UpdateHud();
        return lost;
    }

    private void UpdateHud()
    {
        if (scoreText != null)
            scoreText.text = "Score: " + Score;

        if (comboText != null)
        {
            if (Combo >= 2)
            {
                int nextBonus = Mathf.Min(Combo * comboBonusPerHit, maxComboBonus);
                comboText.text = "Combo " + Combo + "  (next hit +" + nextBonus + ")";
            }
            else
            {
                comboText.text = "";
            }
        }
    }
}
