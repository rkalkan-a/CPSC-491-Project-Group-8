using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using DungeonCrawler.Core;
using DungeonCrawler.UI;

namespace DungeonCrawler.Tests
{
    // SCRUM-167: the End Run button the pause menu adds to the real Level_01 pause menu prefab, and that it ends the run
    // with the game over screen
    public class PauseMenuEndRunTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Level_01");
            yield return null; // PauseMenu.Awake and GameManager.Start run
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameOverScreen.Instance != null) Object.DestroyImmediate(GameOverScreen.Instance.gameObject);
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseMenu_HasEndRun_BelowResumeAndMainMenu()
        {
            var container = Object.FindAnyObjectByType<PauseMenu>().Container.transform;
            var resume = (RectTransform)container.Find("ResumeButton");
            var mainMenu = (RectTransform)container.Find("MainMenuButton");
            var endRun = (RectTransform)container.Find("EndRunButton");
            yield return null;

            Assert.IsNotNull(endRun, "the pause menu should add an End Run button");
            Assert.AreEqual("End Run", endRun.GetComponentInChildren<TMPro.TMP_Text>().text);
            Assert.Greater(resume.anchoredPosition.y, mainMenu.anchoredPosition.y, "order should be Resume, Main Menu, End Run");
            Assert.Greater(mainMenu.anchoredPosition.y, endRun.anchoredPosition.y);
            Assert.AreEqual(resume.anchoredPosition.y - mainMenu.anchoredPosition.y,
                mainMenu.anchoredPosition.y - endRun.anchoredPosition.y, 0.01f, "buttons should stay evenly spaced");
            Assert.AreEqual(1, container.GetComponentsInChildren<Button>(true).Length - 2,
                "only one End Run button should be added");
        }

        [UnityTest]
        public IEnumerator ClickingEndRun_ShowsRunEnded_AndEndsTheRun()
        {
            var pauseMenu = Object.FindAnyObjectByType<PauseMenu>();
            Assert.IsTrue(GameManager.Instance.RunActive);
            pauseMenu.Container.SetActive(true); // paused, like after pressing Esc
            Time.timeScale = 0f;

            pauseMenu.Container.transform.Find("EndRunButton").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.IsTrue(GameOverScreen.IsShowing, "End Run should show the game over screen");
            Assert.AreEqual("RUN ENDED", GameOverScreen.Instance.Title);
            Assert.IsFalse(pauseMenu.Container.activeSelf, "the pause menu should close");
            Assert.IsFalse(PauseMenu.IsPaused);
            Assert.IsFalse(GameManager.Instance.RunActive, "the run should be over");
            Assert.AreEqual(0f, Time.timeScale, "the game over screen keeps the game paused");

            GameOverScreen.Instance.Close();
            Assert.AreEqual(1f, Time.timeScale, "closing the screen must not leave the game frozen");
        }
    }
}
