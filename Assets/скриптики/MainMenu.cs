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

    public static bool IsOpen { get; private set; }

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
        if (!IsOpen) return;

        Camera camera = Camera.main;
        if (camera != null && camera.TryGetComponent(out SeatedVR vr))
            vr.LogRaceStart(camera);

        music.Stop();
        menuPanel.SetActive(false);
        settingsPanel.SetActive(false);
        IsOpen = false;
        Time.timeScale = 1f;
    }

    public void OpenSettings()
    {
        menuPanel.SetActive(false);
        settingsPanel.SetActive(true);
        musicSlider.Select();
    }

    public void Back()
    {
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
        PlayerPrefs.Save();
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
        if (!IsOpen) return;
        IsOpen = false;
        Time.timeScale = 1f;
    }
}
