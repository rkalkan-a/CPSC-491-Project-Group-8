using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using DungeonCrawler.Combat;
using DungeonCrawler.Core;
using DungeonCrawler.Player;
using DungeonCrawler.UI;

namespace DungeonCrawler.Tests
{
    // SCRUM-167: Play Mode coverage for the game over screen.
    //
    // Dying is a state change (playing -> dead -> game over screen), so these check the screen opens when it should
    // and only once, that it shows the run's stats, and that the game is paused while it's up and never left paused
    // afterwards (closing it or destroying it both have to restore the time scale). The last test runs the real
    // path: the GameManager sees the player die and opens the screen after its delay.
    public class GameOverScreenTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            RunStats.Reset();

            // start in an empty scene so nothing from an earlier test (a loaded level, a door) gets in the way.
            // the test runner's own scene has to stay: unloading it stops the coroutine running this setup, and the
            // run hangs (that happened when these tests ran first)
            var runner = GameObject.Find("Code-based tests runner");
            Scene runnerScene = runner != null ? runner.scene : default;
            Scene empty = SceneManager.CreateScene("GameOverScreenTests_" + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene other = SceneManager.GetSceneAt(i);
                if (other != empty && other != runnerScene && other.isLoaded) yield return SceneManager.UnloadSceneAsync(other);
            }
        }

        [TearDown]
        public void TearDown()
        {
            // right away, not at the end of the frame, or the next test can start with this one's screen still up
            if (GameOverScreen.Instance != null) Object.DestroyImmediate(GameOverScreen.Instance.gameObject);
            foreach (var go in spawned)
                if (go != null) Object.Destroy(go);
            spawned.Clear();
            Time.timeScale = 1f;
        }

        // ---------- opening ----------

        [UnityTest]
        public IEnumerator Show_OpensTheScreen_PausesTheGame_AndStopsInput()
        {
            var player = SpawnPlayer();
            yield return null;
            Assert.IsFalse(GameOverScreen.IsShowing, "nothing should be showing before the player dies");

            GameOverScreen.Show(player);

            Assert.IsTrue(GameOverScreen.IsShowing);
            Assert.AreEqual(0f, Time.timeScale, "enemies should stop while the screen is up");
            Assert.IsFalse(player.InputEnabled, "a dead player shouldn't move behind the screen");
        }

        [UnityTest]
        public IEnumerator Title_SaysYouDied_OrRunEnded()
        {
            var player = SpawnPlayer();
            yield return null;

            GameOverScreen.Show(player);
            Assert.AreEqual("YOU DIED", GameOverScreen.Instance.Title);
            GameOverScreen.Instance.Close();

            GameOverScreen.Show(player, died: false);
            Assert.AreEqual("RUN ENDED", GameOverScreen.Instance.Title);
        }

        [UnityTest]
        public IEnumerator Show_DisplaysHowLongTheRunLasted_AndEnemiesDefeated()
        {
            var player = SpawnPlayer();
            RunStats.EnemyDefeated();
            RunStats.EnemyDefeated();
            RunStats.EnemyDefeated();
            yield return null;

            GameOverScreen.Show(player);

            StringAssert.StartsWith("Survived", GameOverScreen.Instance.TimeText);
            StringAssert.IsMatch(@"\d+:\d\d$", GameOverScreen.Instance.TimeText, "time should read like 1:05");
            Assert.AreEqual("Enemies defeated  3", GameOverScreen.Instance.EnemiesText);
        }

        [UnityTest]
        public IEnumerator Screen_HasTryAgainAndMainMenuButtons()
        {
            var player = SpawnPlayer();
            yield return null;

            GameOverScreen.Show(player);

            Assert.IsNotNull(GameOverScreen.Instance.TryAgainButton);
            Assert.IsNotNull(GameOverScreen.Instance.MainMenuButton);
            Assert.IsTrue(GameOverScreen.Instance.TryAgainButton.gameObject.activeInHierarchy);
            Assert.IsTrue(GameOverScreen.Instance.MainMenuButton.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator ShowingTwice_OnlyOpensOneScreen()
        {
            var player = SpawnPlayer();
            yield return null;

            GameOverScreen.Show(player);
            GameOverScreen.Show(player);

            Assert.AreEqual(1, Object.FindObjectsByType<GameOverScreen>().Length);
            GameOverScreen.Instance.Close();
            Assert.AreEqual(1f, Time.timeScale, "a second Show while open must not overwrite the time scale to restore");
        }

        // ---------- never left paused ----------

        [UnityTest]
        public IEnumerator Close_UnpausesTheGame()
        {
            var player = SpawnPlayer();
            yield return null;
            GameOverScreen.Show(player);

            GameOverScreen.Instance.Close();

            Assert.IsFalse(GameOverScreen.IsShowing);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator DestroyingTheScreenWhileItsUp_UnpausesTheGame()
        {
            var player = SpawnPlayer();
            yield return null;
            GameOverScreen.Show(player);

            // what happens when the scene changes under it, e.g. after Try Again reloads the level
            Object.DestroyImmediate(GameOverScreen.Instance.gameObject);

            Assert.IsNull(GameOverScreen.Instance);
            Assert.AreEqual(1f, Time.timeScale, "the next scene must not start frozen");
        }

        // ---------- the real path: the player dies ----------

        [UnityTest]
        public IEnumerator PlayerDying_ShowsTheScreen_AfterTheGameManagersDelay()
        {
            var spawn = new GameObject("StartSpawn");
            spawn.AddComponent<PlayerSpawnPoint>();
            spawned.Add(spawn);
            var player = SpawnPlayer();
            var health = player.GetComponent<Health>();

            var managerObject = new GameObject("TestGameManager");
            spawned.Add(managerObject);
            var manager = managerObject.AddComponent<GameManager>();
            SetField(manager, "gameOverDelay", 0.2f);
            yield return null; // GameManager.Start finds the player and listens for its death
            Assert.IsTrue(manager.RunActive);

            health.TakeDamage(health.Max);
            Assert.IsFalse(GameOverScreen.IsShowing, "the greyed-out player should be seen for a moment first");

            float giveUp = Time.realtimeSinceStartup + 2f;
            while (!GameOverScreen.IsShowing && Time.realtimeSinceStartup < giveUp) yield return null;

            Assert.IsTrue(GameOverScreen.IsShowing, "dying should open the game over screen");
            Assert.IsFalse(manager.RunActive);
            Assert.AreEqual(0f, Time.timeScale);
        }

        // ---------- fixtures ----------

        private PlayerController SpawnPlayer()
        {
            var go = new GameObject("TestPlayer");
            go.AddComponent<Rigidbody2D>().gravityScale = 0f;
            go.AddComponent<CircleCollider2D>().radius = 0.4f;
            go.AddComponent<Health>();

            // the controller complains that it has no input asset. movement isn't under test here
            LogAssert.Expect(LogType.Error, new Regex("PlayerController needs the InputSystem_Actions"));
            var player = go.AddComponent<PlayerController>();
            spawned.Add(go);
            return player;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name} has no field '{name}', the test needs updating");
            field.SetValue(target, value);
        }
    }
}
