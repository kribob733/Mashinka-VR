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
        musicSlider.SetValueWithoutNotify(volume);
        ApplyVolume(volume);
    }

    private void Start()
    {
        playButton.Select();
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
        volumeLabel.text = $"{Mathf.RoundToInt(volume * 100f)}%";
    }

    private void OnDestroy()
    {
        IsOpen = false;
        Time.timeScale = 1f;
    }
}
