using TMPro;
using UnityEngine;

/// <summary>
/// Options panel: music and sound effects volume.
/// Up/Down chooses a row, Left/Right changes the value in 10% steps.
/// The values are saved with PlayerPrefs so they are remembered after a restart;
/// the upcoming AudioManager reads them with the same keys.
/// </summary>
public class OptionsMenu : MonoBehaviour
{
    public const string MusicVolumeKey = "MusicVolume";
    public const string SfxVolumeKey = "SfxVolume";
    public const float DefaultMusicVolume = 0.7f;
    public const float DefaultSfxVolume = 0.8f;

    [SerializeField] private TMP_Text[] rowLabels = new TMP_Text[2];
    [SerializeField] private Color selectedColor = new Color(1f, 0.8f, 0.2f, 1f);
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.75f);

    private static readonly string[] rowNames = { "Music", "Sound Effects" };
    private static readonly string[] settingKeys = { MusicVolumeKey, SfxVolumeKey };
    private static readonly float[] defaultValues = { DefaultMusicVolume, DefaultSfxVolume };

    private readonly float[] values = new float[2];
    private int selectedRow;

    private void OnEnable()
    {
        for (int i = 0; i < values.Length; i++)
            values[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(settingKeys[i], defaultValues[i]));

        selectedRow = 0;
        Refresh();
    }

    private void Update()
    {
        IInputProvider input = InputRouter.Instance != null ? InputRouter.Instance.Current : null;
        if (input == null)
            return;

        Vector2 navigate = input.NavigatePressed;
        if (navigate.y > 0.5f)
            SelectRow(selectedRow - 1);
        else if (navigate.y < -0.5f)
            SelectRow(selectedRow + 1);

        if (navigate.x < -0.5f)
            ChangeValue(-1);
        else if (navigate.x > 0.5f)
            ChangeValue(1);
    }

    private void SelectRow(int row)
    {
        selectedRow = (row + rowNames.Length) % rowNames.Length;
        Refresh();
    }

    private void ChangeValue(int direction)
    {
        int percent = Mathf.RoundToInt(values[selectedRow] * 100f);
        percent = Mathf.Clamp(percent + direction * 10, 0, 100);
        values[selectedRow] = percent / 100f;

        PlayerPrefs.SetFloat(settingKeys[selectedRow], values[selectedRow]);
        PlayerPrefs.Save();
        if (AudioManager.Instance != null)
            AudioManager.Instance.ApplyVolumes();
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < rowLabels.Length; i++)
        {
            int percent = Mathf.RoundToInt(values[i] * 100f);
            rowLabels[i].text = rowNames[i] + ": " + percent + "%";
            rowLabels[i].color = (i == selectedRow) ? selectedColor : normalColor;
        }
    }
}
