using System.Collections;
using QuestVR;
using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenu : MonoBehaviour
{
    private const string MusicVolumeKey = "MusicVolume";

    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button playButton;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Text volumeLabel;
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioSource buttons;
    [SerializeField] private RaceHud raceHud;

    public static bool IsOpen { get; private set; }
    internal static float MusicVolume { get; private set; } = 1f;
    private bool exiting;
    private GameObject sessionPanel;
    private Text sessionTitle;
    private Button resumeButton;
    private Button restartButton;

    private void Awake()
    {
        IsOpen = true;
        Time.timeScale = 0f;
        float volume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, music.volume));
        AudioListener.volume = PlayerPrefs.GetInt("MuteAll", 0) == 1 ? 0f : 1f;
        volumeLabel.raycastTarget = true;
        var muteButton = volumeLabel.gameObject.AddComponent<Button>();
        muteButton.targetGraphic = volumeLabel;
        muteButton.onClick.AddListener(ToggleMute);
        musicSlider.SetValueWithoutNotify(volume);
        ApplyVolume(volume);
        buttons.ignoreListenerPause = true;
        CreateSessionMenu();
        raceHud.Finished += ShowFinish;
    }

    private void CreateSessionMenu()
    {
        sessionPanel = Instantiate(menuPanel, menuPanel.transform.parent);
        sessionPanel.name = "Пауза и финиш";
        sessionPanel.SetActive(false);
        sessionTitle = sessionPanel.GetComponentInChildren<Text>(true);
        var choices = sessionPanel.GetComponentsInChildren<Button>(true);
        resumeButton = choices[0];
        restartButton = choices[1];
        SetChoice(resumeButton, "Продолжить", Resume);
        SetChoice(restartButton, "Начать заново", Play);
        SetChoice(choices[2], "В главное меню", ReturnToMenu);
    }

    private static void SetChoice(Button button, string label, UnityEngine.Events.UnityAction action)
    {
        button.GetComponentInChildren<Text>(true).text = label;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        var colors = button.colors;
        colors.selectedColor = new Color(1f, 0.75f, 0.35f);
        button.colors = colors;
    }

    private void ShowFinish() => ShowSessionMenu(true);

    private void ShowSessionMenu(bool finished)
    {
        IsOpen = true;
        Time.timeScale = 0f;
        AudioListener.pause = !finished;
        sessionTitle.text = finished ? "Финиш!" : "Пауза";
        resumeButton.gameObject.SetActive(!finished);
        sessionPanel.SetActive(true);
        (finished ? restartButton : resumeButton).Select();
    }

    private void Resume()
    {
        buttons.Play();
        sessionPanel.SetActive(false);
        IsOpen = false;
        AudioListener.pause = false;
        Time.timeScale = 1f;
    }

    private void ReturnToMenu()
    {
        buttons.Play();
        raceHud.ResetRace();
        AudioListener.pause = false;
        sessionPanel.SetActive(false);
        menuPanel.SetActive(true);
        playButton.Select();
        music.Play();
    }

    private void Start()
    {
        playButton.Select();
    }

    private Selectable CurrentSelection()
    {
        var events = UnityEngine.EventSystems.EventSystem.current;
        var selected = events == null ? null : events.currentSelectedGameObject;
        if (selected != null && selected.activeInHierarchy && selected.TryGetComponent<Selectable>(out var control))
            return control;
        if (sessionPanel.activeSelf) return resumeButton.gameObject.activeSelf ? resumeButton : restartButton;
        return settingsPanel.activeSelf ? (Selectable)musicSlider : playButton;
    }

    private const byte Up = 1, Right = 2, Left = 8;
    internal const byte Down = 4;

    public void MoveSelection(byte direction)
    {
        if (!IsOpen || exiting) return;
        var current = CurrentSelection();
        if (current == musicSlider && (direction == Right || direction == Left))
        {
            musicSlider.value += direction == Right ? 0.1f : -0.1f;
            return;
        }
        var panel = sessionPanel.activeSelf ? sessionPanel : settingsPanel.activeSelf ? settingsPanel : menuPanel;
        var controls = panel.GetComponentsInChildren<Selectable>();
        if (controls.Length == 0) return;
        int index = System.Array.IndexOf(controls, current);
        int delta = direction == Up || direction == Left ? -1 : 1;
        controls[(index + delta + controls.Length) % controls.Length].Select();
    }

    public void ConfirmSelection()
    {
        if (exiting) return;
        if (!IsOpen)
        {
            if (raceHud.Racing) ShowSessionMenu(false);
            return;
        }
        var selected = CurrentSelection();
        if (selected is Button button && button.IsInteractable()) button.onClick.Invoke();
        else if (selected == musicSlider)
            musicSlider.value = musicSlider.value >= 0.99f ? 0f : musicSlider.value + 0.1f;
    }

    public void Play()
    {
        if (!IsOpen || exiting) return;
        buttons.Play();

        Camera camera = Camera.main;
        if (camera != null && camera.TryGetComponent(out SeatedVR vr))
            vr.LogRaceStart(camera);

        music.Stop();
        sessionPanel.SetActive(false);
        AudioListener.pause = false;
        menuPanel.SetActive(false);
        settingsPanel.SetActive(false);
        IsOpen = false;
        raceHud.BeginCountdown();
    }

    public void OpenSettings()
    {
        if (exiting) return;
        buttons.Play();
        menuPanel.SetActive(false);
        settingsPanel.SetActive(true);
        musicSlider.Select();
    }

    public void Back()
    {
        if (exiting) return;
        buttons.Play();
        PlayerPrefs.Save();
        settingsPanel.SetActive(false);
        menuPanel.SetActive(true);
        playButton.Select();
    }

    public void ChangeMusicVolume(float volume)
    {
        ApplyVolume(volume);
        PlayerPrefs.SetFloat(MusicVolumeKey, volume);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M)) ToggleMute();
        if (Input.GetKeyDown(KeyCode.Escape) && raceHud.Racing)
        {
            if (sessionPanel.activeSelf) Resume();
            else ShowSessionMenu(false);
        }
    }

    private void ToggleMute()
    {
        bool muted = AudioListener.volume > 0f;
        AudioListener.volume = muted ? 0f : 1f;
        PlayerPrefs.SetInt("MuteAll", muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyVolume(music.volume);
    }

    public void Exit()
    {
        if (exiting) return;
        exiting = true;
        PlayerPrefs.Save();
        buttons.Play();
        StartCoroutine(ExitAfterClick());
    }

    private IEnumerator ExitAfterClick()
    {
        yield return new WaitForSecondsRealtime(buttons.clip.length);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ApplyVolume(float volume)
    {
        MusicVolume = volume;
        music.volume = volume;
        volumeLabel.text = AudioListener.volume == 0f ? "Без звука" : $"{Mathf.RoundToInt(volume * 100f)}% ♫";
    }

    private void OnDestroy()
    {
        raceHud.Finished -= ShowFinish;
        AudioListener.pause = false;
        IsOpen = false;
        Time.timeScale = 1f;
    }
}
