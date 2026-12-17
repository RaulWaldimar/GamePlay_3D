using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    private const string VolumePrefKey = "MasterVolume";
    private const string FullscreenPrefKey = "Fullscreen";

    [Header("Paneles")]
    public GameObject optionsMenu;
    public GameObject mainMenu;

    [Header("Opciones")]
    public Slider volumeSlider;
    public Toggle fullscreenToggle;
    public AudioSource menuMusic;

    [Header("Escena siguiente")]
    public string escenaInicio = "Cinematica_mini";

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AudioListener.pause = false;

        if (mainMenu != null) mainMenu.SetActive(true);
        if (optionsMenu != null) optionsMenu.SetActive(false);

        if (menuMusic == null)
            menuMusic = FindFirstObjectByType<AudioSource>();

        if (volumeSlider != null && volumeSlider.onValueChanged.GetPersistentEventCount() == 0)
            volumeSlider.onValueChanged.AddListener(SetVolume);

        if (fullscreenToggle != null && fullscreenToggle.onValueChanged.GetPersistentEventCount() == 0)
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);

        // Cargar y aplicar volumen guardado (por defecto 0.6)
        float savedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, 0.6f));
        ApplyVolume(savedVolume);
        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.SetValueWithoutNotify(savedVolume);
        }

        if (menuMusic != null && !menuMusic.isPlaying)
            menuMusic.Play();

        // Cargar y aplicar pantalla completa guardada
        bool savedFullscreen = PlayerPrefs.GetInt(FullscreenPrefKey, Screen.fullScreen ? 1 : 0) == 1;
        ApplyFullscreen(savedFullscreen);
        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(savedFullscreen);
        }
    }

    public void OpenOptionsPanel()
    {
        if (mainMenu != null) mainMenu.SetActive(false);
        if (optionsMenu != null) optionsMenu.SetActive(true);
    }

    public void OpenMainMenuPanel()
    {
        if (mainMenu != null) mainMenu.SetActive(true);
        if (optionsMenu != null) optionsMenu.SetActive(false);
    }

    public void SetVolume(float value)
    {
        float clamped = Mathf.Clamp01(value);
        ApplyVolume(clamped);
        PlayerPrefs.SetFloat(VolumePrefKey, clamped);
        PlayerPrefs.Save();
    }

    public void SetFullscreen(bool isFullscreen)
    {
        ApplyFullscreen(isFullscreen);
        PlayerPrefs.SetInt(FullscreenPrefKey, isFullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ApplyVolume(float volume)
    {
        AudioListener.volume = volume;
        if (menuMusic != null)
        {
            menuMusic.volume = 1f;
            menuMusic.mute = volume <= 0.0001f;
        }
    }

    private void ApplyFullscreen(bool isFullscreen)
    {
        Screen.fullScreenMode = isFullscreen
            ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;
        Screen.fullScreen = isFullscreen;
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void PlayGame()
    {
        SceneManager.LoadScene(escenaInicio);
    }
}
