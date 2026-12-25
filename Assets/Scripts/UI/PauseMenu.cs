using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pause panel in the Game scene: Resume, Restart, Main Menu.
/// Opening it freezes the game (Time.timeScale = 0) and pauses all audio.
/// Works with the Wii Remote (D-pad + A, B or + to resume) and with keyboard + mouse
/// (arrow keys/WASD + Enter, Esc/Backspace to resume, mouse hover + left click).
/// Lives on the always-active HUD Canvas; the panel itself is a hidden child.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [Header("Pause panel")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Labels in menu order: Resume, Restart, Main Menu.")]
    [SerializeField] private TMP_Text[] optionLabels;

    [Header("Option colours")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.8f, 0.2f, 1f);
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.75f);

    private const int ResumeOption = 0;
    private const int RestartOption = 1;
    private const int MainMenuOption = 2;

    public static bool IsPaused { get; private set; }

    // True for the rest of the frame in which the game was resumed, so that releasing the
    // mouse button on "Resume" cannot fire an arrow.
    public static bool IgnoreInputThisFrame { get; private set; }

    private int selectedOption;
    private Vector2 lastMousePosition;

    private void Start()
    {
        IsPaused = false;
        pausePanel.SetActive(false);
        RefreshOptionColors();
    }

    private void Update()
    {
        IInputProvider input = InputRouter.Instance != null ? InputRouter.Instance.Current : null;

        if (!IsPaused)
        {
            // Do not open the pause panel on the end screen
            if (input != null && input.PausePressed && (WaveManager.Instance == null || WaveManager.Instance.IsRunActive))
                Pause();
            return;
        }

        if (input != null && (input.PausePressed || input.BackPressed))
        {
            Resume();
            return;
        }

        UpdateMenu(input);
    }

    private void LateUpdate()
    {
        IgnoreInputThisFrame = false;
    }

    private void UpdateMenu(IInputProvider input)
    {
        Vector2 navigate = input != null ? input.NavigatePressed : Vector2.zero;
        if (navigate.y > 0.5f)
            MoveSelection(-1);
        else if (navigate.y < -0.5f)
            MoveSelection(1);

        Vector2 mouse = Input.mousePosition;
        bool mouseHeld = Input.GetMouseButton(0);
        bool mouseReleased = Input.GetMouseButtonUp(0);
        if (mouse != lastMousePosition && !mouseHeld && !mouseReleased)
        {
            lastMousePosition = mouse;
            int hovered = OptionUnderMouse(mouse);
            if (hovered >= 0 && hovered != selectedOption)
            {
                selectedOption = hovered;
                RefreshOptionColors();
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            int clicked = OptionUnderMouse(mouse);
            if (clicked >= 0)
            {
                selectedOption = clicked;
                RefreshOptionColors();
            }
        }

        if (mouseReleased && OptionUnderMouse(mouse) == selectedOption)
        {
            ActivateSelected();
            return;
        }

        if (input != null && input.SubmitPressed)
            ActivateSelected();
    }

    private void MoveSelection(int step)
    {
        selectedOption = (selectedOption + step + optionLabels.Length) % optionLabels.Length;
        RefreshOptionColors();
    }

    private void RefreshOptionColors()
    {
        for (int i = 0; i < optionLabels.Length; i++)
            optionLabels[i].color = (i == selectedOption) ? selectedColor : normalColor;
    }

    private int OptionUnderMouse(Vector2 screenPosition)
    {
        for (int i = 0; i < optionLabels.Length; i++)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(optionLabels[i].rectTransform, screenPosition, null))
                return i;
        }
        return -1;
    }

    private void ActivateSelected()
    {
        switch (selectedOption)
        {
            case ResumeOption:
                Resume();
                break;
            case RestartOption:
                Resume();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name); // same as Play Again
                break;
            case MainMenuOption:
                Resume();
                SceneManager.LoadScene("MainMenu");
                break;
        }
    }

    private void Pause()
    {
        IsPaused = true;
        selectedOption = ResumeOption;
        RefreshOptionColors();
        pausePanel.SetActive(true);
        lastMousePosition = Input.mousePosition;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    private void Resume()
    {
        IsPaused = false;
        IgnoreInputThisFrame = true;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void OnDestroy()
    {
        if (IsPaused)
            Resume();
    }
}
