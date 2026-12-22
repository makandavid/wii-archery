using TMPro;
using UnityEngine;

/// <summary>
/// Keeps the player's score and shows it in the HUD.
/// Put it on a "ScoreManager" object in the Game scene and assign the HUD text.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [SerializeField] private TMP_Text scoreText;

    public int Score { get; private set; }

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
        UpdateText();
    }

    public void AddScore(int points)
    {
        Score += points;
        UpdateText();
        Debug.Log("Score +" + points + " -> " + Score);
    }

    public void ResetScore()
    {
        Score = 0;
        UpdateText();
    }

    private void UpdateText()
    {
        if (scoreText != null)
            scoreText.text = "Score: " + Score;
    }
}
