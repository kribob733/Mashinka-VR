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
    private bool exiting;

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
        var panel = settingsPanel.activeSelf ? settingsPanel : menuPanel;
        var controls = panel.GetComponentsInChildren<Selectable>();
        if (controls.Length == 0) return;
        int index = System.Array.IndexOf(controls, current);
        int delta = direction == Up || direction == Left ? -1 : 1;
        controls[(index + delta + controls.Length) % controls.Length].Select();
    }

    public void ConfirmSelection()
    {
        if (!IsOpen || exiting) return;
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
        music.volume = volume;
        volumeLabel.text = AudioListener.volume == 0f ? "Без звука" : $"{Mathf.RoundToInt(volume * 100f)}% ♫";
    }

    private void OnDestroy()
    {
        IsOpen = false;
        Time.timeScale = 1f;
    }
}
