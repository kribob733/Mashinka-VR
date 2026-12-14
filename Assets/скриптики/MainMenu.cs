using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class MainMenu : MonoBehaviour {
    [SerializeField] private GameObject menuPanel, sessionPanel, standCanvas, standPanel;
    [SerializeField] private Button playButton, exitButton, resumeButton, returnButton;
    [SerializeField] private AudioSource music, buttons;
    [SerializeField] private RaceHud raceHud;
    private bool exiting;
    public static bool IsOpen { get; private set; }
    internal const byte Down = 4;

    private void Awake() {
        IsOpen = true;
        Time.timeScale = 0f;
        buttons.ignoreListenerPause = true;
    }
    private void Pause() {
        IsOpen = AudioListener.pause = true;
        Time.timeScale = 0f;
        sessionPanel.SetActive(true);
        standCanvas.SetActive(true);
        resumeButton.Select();
    }
    private void ClosePanels() {
        buttons.Play();
        standPanel.SetActive(false);
        standCanvas.SetActive(false);
        menuPanel.SetActive(false);
        sessionPanel.SetActive(false);
        IsOpen = AudioListener.pause = false;
    }
    public void Resume() {
        ClosePanels();
        Time.timeScale = 1f;
    }
    public void ReturnToMenu() {
        if (sessionPanel.activeSelf) buttons.Play();
        AudioListener.pause = false;
        raceHud.ResetRace();
        IsOpen = true;
        sessionPanel.SetActive(false);
        standPanel.SetActive(false);
        standCanvas.SetActive(true);
        menuPanel.SetActive(true);
        playButton.Select();
        music.Play();
    }
    private Button Selected() {
        var current = EventSystem.current.currentSelectedGameObject;
        if (sessionPanel.activeSelf) return current == returnButton.gameObject ? returnButton : resumeButton;
        return current == exitButton.gameObject ? exitButton : playButton;
    }
    public void MoveSelection(byte direction) {
        if (!IsOpen || exiting) return;
        var first = sessionPanel.activeSelf ? resumeButton : playButton;
        var second = sessionPanel.activeSelf ? returnButton : exitButton;
        (Selected() == first ? second : first).Select();
    }
    public void ConfirmSelection() {
        if (exiting) return;
        if (IsOpen) Selected().onClick.Invoke();
        else if (raceHud.Racing) Pause();
    }
    public void Play() {
        if (!menuPanel.activeSelf || exiting) return;
        ClosePanels();
        music.Stop();
        raceHud.BeginCountdown();
    }
    public void Exit() {
        if (exiting) return;
        exiting = true;
        buttons.Play();
        StartCoroutine(ExitAfterClick());
    }
    private IEnumerator ExitAfterClick() {
        yield return new WaitForSecondsRealtime(buttons.clip.length);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    private void OnDestroy() {
        AudioListener.pause = IsOpen = false;
        Time.timeScale = 1f;
    }
}
