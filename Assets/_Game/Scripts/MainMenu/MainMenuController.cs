using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DungeonCrawler.Core;

public class MainMenuController : MonoBehaviour
{
    [Header("Menu Panels")]
    public GameObject mainMenuPanel;
    public GameObject optionsPanel;

    [Header("Option Settings")]
    public Slider volumeSlider;
    public Toggle fullscreenToggle;
    public TMP_Dropdown resolutionDropdown;
    public Slider brightnessSlider;

    private Resolution[] resolutions;

    void Start()
    {
        AudioListener.volume = GameSettings.Volume;
        if (volumeSlider != null)
            volumeSlider.SetValueWithoutNotify(GameSettings.Volume);

        // The brightness slider UI has not been built in the Main Menu scene yet, so
        // this reference is unassigned and dereferencing it threw on every Start().
        // SettingsApplier still applies the saved brightness at runtime via its
        // overlay, so nothing is lost by skipping the slider until the UI exists.
        if (brightnessSlider != null)
            brightnessSlider.SetValueWithoutNotify(GameSettings.Brightness);

        // Set fullscreen toggle to current fullscreen state
        if (fullscreenToggle != null)
            fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);

        // Set up resolution dropdown (one entry per unique width x height)
        resolutions = Screen.resolutions
            .GroupBy(r => (r.width, r.height))
            .Select(g => g.First())
            .OrderByDescending(r => r.width * r.height)
            .ToArray();

        if (resolutionDropdown != null)
        {
            resolutionDropdown.ClearOptions();

            List<string> resolutionOptions = new List<string>();
            int currentResolutionIndex = 0;

            for (int i = 0; i < resolutions.Length; i++)
            {
                string option = resolutions[i].width + " x " + resolutions[i].height;
                resolutionOptions.Add(option);

                if (resolutions[i].width == Screen.width &&
                    resolutions[i].height == Screen.height)
                {
                    currentResolutionIndex = i;
                }
            }

            resolutionDropdown.AddOptions(resolutionOptions);
            resolutionDropdown.SetValueWithoutNotify(currentResolutionIndex);
            resolutionDropdown.RefreshShownValue();
        }
    }

    void Update()
    {
        if (optionsPanel != null && optionsPanel.activeSelf &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseOptions();
        }
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("Level_01");
    }

    public void PlayInfiniteMode()
    {
        SceneManager.LoadScene("InfiniteMode");
    }

    public void OpenOptions()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
        Debug.Log("Quit Game");
    }

    // -------------------------
    // VOLUME
    // -------------------------

    public void SetVolume(float volume)
    {
        GameSettings.Volume = volume;
        AudioListener.volume = volume;
        GameSettings.Save();
    }

    // -------------------------
    // BRIGHTNESS
    // -------------------------

    public void SetBrightness(float brightness)
    {
        GameSettings.Brightness = brightness;
        GameSettings.Save();
    }

    // -------------------------
    // FULLSCREEN
    // -------------------------

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
    }

    // -------------------------
    // RESOLUTION
    // -------------------------

    public void SetResolution(int resolutionIndex)
    {
        if (resolutions == null || resolutionIndex < 0 || resolutionIndex >= resolutions.Length)
            return;

        Resolution resolution = resolutions[resolutionIndex];

        Screen.SetResolution(
            resolution.width,
            resolution.height,
            Screen.fullScreen
        );
    }
}