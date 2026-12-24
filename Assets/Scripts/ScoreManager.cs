using TMPro;
using UnityEngine;

/// <summary>
/// Keeps the score, combo and statistics for one run, and shows score + combo in the HUD.
/// Put it on the "ScoreManager" object in the Game scene and assign both HUD texts.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text comboText;

    [Header("Combo")]
    [Tooltip("Bonus for each hit already in the current streak: 2nd hit +10, 3rd +20, ...")]
    [SerializeField] private int comboBonusPerHit = 10;
    [Tooltip("The combo bonus added to one hit never goes above this.")]
    [SerializeField] private int maxComboBonus = 30;

    public int Score { get; private set; }
    public int Combo { get; private set; }       // consecutive hits without a miss
    public int BestCombo { get; private set; }
    public int Hits { get; private set; }
    public int Shots { get; private set; }       // arrows actually fired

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
        UpdateHud();
    }

    // Called by the WaveManager when a run starts: everything back to zero.
    public void ResetRun()
    {
        Score = 0;
        Combo = 0;
        BestCombo = 0;
        Hits = 0;
        Shots = 0;
        UpdateHud();
    }

    // Called when the bow launches an arrow.
    public void RegisterShot()
    {
        Shots++;
    }

    // Called when an arrow lands inside the target. Returns the total points gained
    // (ring points + combo bonus).
    public int RegisterHit(int ringPoints)
    {
        // Combo is the number of hits in a row BEFORE this one, so the first hit has no bonus.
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

    // Called when a fired arrow misses: the combo streak starts over.
    public void RegisterMiss()
    {
        Combo = 0;
        UpdateHud();
    }

    private void UpdateHud()
    {
        if (scoreText != null)
            scoreText.text = "Score: " + Score;

        if (comboText != null)
        {
            // Only show the combo once it is a real streak (2 or more hits in a row).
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
