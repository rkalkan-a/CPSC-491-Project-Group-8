using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DungeonCrawler.UI;
using DungeonCrawler.Core;

public class PauseMenu : MonoBehaviour
{
    public GameObject Container;

    [Header("Settings")]
    public Slider volumeSlider;

    public static bool IsPaused { get; private set; }

    void Awake()
    {
        // Ensure paused state and time scale are reset when the scene loads
        IsPaused = false;
        Time.timeScale = 1f;

        // Load the saved volume into the pause menu slider
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
        }

        // Make sure the actual game volume also matches the saved value
        AudioListener.volume = GameSettings.Volume;

        if (Container != null)
            Container.SetActive(false);

        AddEndRunButton();
    }

    // End Run is built from the Main Menu button so it matches the prefab's look. The buttons move up one slot
    // (Resume, Main Menu, End Run) so End Run takes Main Menu's old spot and nothing below it, like the volume slider, moves
    void AddEndRunButton()
    {
        if (Container == null || Container.transform.Find("EndRunButton") != null) return;
        var resume = Container.transform.Find("ResumeButton") as RectTransform;
        var mainMenu = Container.transform.Find("MainMenuButton") as RectTransform;
        if (resume == null || mainMenu == null) return;

        var endRun = Instantiate(mainMenu, mainMenu.parent);
        endRun.name = "EndRunButton";
        endRun.anchoredPosition = mainMenu.anchoredPosition;
        Vector2 step = resume.anchoredPosition - mainMenu.anchoredPosition;
        mainMenu.anchoredPosition = resume.anchoredPosition;
        resume.anchoredPosition += step;

        var button = endRun.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent(); // drop the copied Main Menu click
        button.onClick.AddListener(EndRun);
        var label = endRun.GetComponentInChildren<TMPro.TMP_Text>();
        if (label != null) label.text = "End Run";
    }

    void Update()
    {
        // no keyboard (controller only, or a headless test run) means there's no Esc to read
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            // the game over and level complete screens have their own buttons, so Esc doesn't pause on top of them
            if (GameOverScreen.IsShowing || LevelCompleteScreen.IsShowing)
                return;

            // Escape is closing the chest popup, don't pause too
            if (ChestPanel.Instance != null &&
                (ChestPanel.Instance.IsShowing ||
                 ChestPanel.ClosedOnFrame == Time.frameCount))
            {
                return;
            }

            if (Container.activeSelf)
            {
                Time.timeScale = 1f;
                Container.SetActive(false);
                IsPaused = false;
            }
            else
            {
                // Refresh slider every time pause menu opens
                if (volumeSlider != null)
                {
                    volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
                }

                Time.timeScale = 0f;
                Container.SetActive(true);
                IsPaused = true;
            }
        }
    }

    public void Resume()
    {
        Time.timeScale = 1f;
        Container.SetActive(false);
        IsPaused = false;
    }

    // ends the run on purpose and shows the game over screen, the same one as dying
    public void EndRun()
    {
        Resume(); // the game over screen does its own pausing
        if (GameManager.Instance != null) GameManager.Instance.EndRun();
        else GameOverScreen.Show(null, died: false);
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Main Menu");
    }

    public void SetVolume(float volume)
    {
        GameSettings.Volume = volume;
        AudioListener.volume = volume;
        GameSettings.Save();
    }
}