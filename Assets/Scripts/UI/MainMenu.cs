using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Main menu: Play, Instructions, Options, Quit.
/// Works with the Wii Remote (D-pad + A, B to go back) and with keyboard + mouse
/// (arrow keys/WASD + Enter, Esc/Backspace to go back, mouse hover + left click).
/// It also shows the safety notice the first time the menu opens in a play session.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Main option list")]
    [Tooltip("Labels in menu order: Play, Instructions, Options, Quit.")]
    [SerializeField] private TMP_Text[] optionLabels;

    [Header("Panels")]
    [SerializeField] private GameObject safetyPanel;
    [SerializeField] private GameObject instructionsPanel;
    [Tooltip("The Options panel; its GameObject is shown or hidden like the other panels.")]
    [SerializeField] private OptionsMenu optionsMenu;

    [Header("Option colours")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.8f, 0.2f, 1f);
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.75f);

    [Header("Bottom right corner")]
    [SerializeField] private TMP_Text inputText;

    private static bool safetyShown;

    private const int PlayOption = 0;
    private const int InstructionsOption = 1;
    private const int OptionsOption = 2;
    private const int QuitOption = 3;

    private int selectedOption;
    private Vector2 lastMousePosition;

    private void Start()
    {
        bool showSafety = !safetyShown;
        safetyShown = true;
        safetyPanel.SetActive(showSafety);
        instructionsPanel.SetActive(false);
        optionsMenu.gameObject.SetActive(false);

        selectedOption = PlayOption;
        lastMousePosition = Input.mousePosition;
        RefreshOptionColors();
    }

    private void Update()
    {
        IInputProvider input = InputRouter.Instance != null ? InputRouter.Instance.Current : null;

        if (inputText != null && input != null)
            inputText.text = "Input: " + input.DisplayName;

        if (safetyPanel.activeSelf)
        {
            if (ConfirmOrBackPressed(input) || Input.GetMouseButtonDown(0))
            {
                safetyPanel.SetActive(false);
                lastMousePosition = Input.mousePosition;
            }
            return;
        }

        if (instructionsPanel.activeSelf)
        {
            if (BackPressed(input))
                instructionsPanel.SetActive(false);
            return;
        }

        if (optionsMenu.gameObject.activeSelf)
        {
            if (BackPressed(input))
                optionsMenu.gameObject.SetActive(false);
            return;
        }

        UpdateMainList(input);
    }

    private void UpdateMainList(IInputProvider input)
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
            case PlayOption:
                SceneManager.LoadScene("Game");
                break;
            case InstructionsOption:
                instructionsPanel.SetActive(true);
                break;
            case OptionsOption:
                optionsMenu.gameObject.SetActive(true);
                break;
            case QuitOption:
                QuitGame();
                break;
        }
    }

    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static bool BackPressed(IInputProvider input)
    {
        return input != null && (input.BackPressed || input.PausePressed);
    }

    private static bool ConfirmOrBackPressed(IInputProvider input)
    {
        return BackPressed(input) || (input != null && input.SubmitPressed);
    }
}
