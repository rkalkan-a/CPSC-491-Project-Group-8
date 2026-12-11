using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using DungeonCrawler.Loot;
using DungeonCrawler.Player;

namespace DungeonCrawler.Tests
{
    public class ChestInteractionPromptTests
    {
        private Chest chest;
        private PlayerController player;
        private GameObject prompt;
        private Scene testScene;
        private float previousTimeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;

            // Create an isolated scene for testing
            var runner = GameObject.Find("Code-based tests runner");
            var runnerScene = runner != null ? runner.scene : default;

            testScene = SceneManager.CreateScene(
                "ChestPromptTests_" + System.Guid.NewGuid().ToString("N")
            );

            SceneManager.SetActiveScene(testScene);

            // Remove other scenes to avoid interference
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);

                if (scene != testScene &&
                    scene != runnerScene &&
                    scene.isLoaded)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }

            // Create a chest at the origin
            GameObject chestObject = new GameObject("TestChest");

            chestObject.AddComponent<BoxCollider2D>();
            chest = chestObject.AddComponent<Chest>();

            // Find the interaction prompt
            Transform promptTransform =
                chest.transform.Find("ChestPrompt");

            Assert.IsNotNull(
                promptTransform,
                "Chest interaction prompt was not created."
            );

            prompt = promptTransform.gameObject;
        }

        // Test 1: Prompt starts hidden
        [UnityTest]
        public IEnumerator Prompt_HiddenInitially()
        {
            Assert.IsFalse(prompt.activeSelf);

            yield return null;

            Assert.IsFalse(prompt.activeSelf);
        }

        // Test 2: Prompt appears near the chest
        [UnityTest]
        public IEnumerator Prompt_VisibleWhenPlayerNearby()
        {
            SpawnPlayer(new Vector2(1.5f, 0f));

            yield return null;

            Assert.IsTrue(prompt.activeSelf);
        }

        // Test 3: Prompt stays hidden far away
        [UnityTest]
        public IEnumerator Prompt_HiddenWhenPlayerFarAway()
        {
            SpawnPlayer(new Vector2(5f, 0f));

            yield return null;

            Assert.IsFalse(prompt.activeSelf);
        }

        // Test 4: Prompt disappears when walking away
        [UnityTest]
        public IEnumerator Prompt_HiddenWhenPlayerMovesAway()
        {
            SpawnPlayer(new Vector2(1.5f, 0f));

            yield return null;

            Assert.IsTrue(prompt.activeSelf);

            player.TeleportTo(new Vector2(5f, 0f));

            yield return null;

            Assert.IsFalse(prompt.activeSelf);
        }

        // Test 5: Prompt disappears after opening
        [UnityTest]
        public IEnumerator Prompt_HiddenAfterChestOpened()
        {
            SpawnPlayer(new Vector2(1.5f, 0f));

            yield return null;

            Assert.IsTrue(prompt.activeSelf);

            chest.Open(player);

            yield return null;

            Assert.IsTrue(chest.IsOpen);
            Assert.IsFalse(prompt.activeSelf);
        }

        // Test 6: Prompt stays hidden without a player
        [UnityTest]
        public IEnumerator Prompt_HiddenWhenNoPlayerExists()
        {
            Assert.IsNull(
                Object.FindFirstObjectByType<PlayerController>()
            );

            yield return null;

            Assert.IsFalse(prompt.activeSelf);
        }

        // Create a player at a specific position
        private void SpawnPlayer(Vector2 position)
        {
            GameObject playerObject =
                new GameObject("TestPlayer");

            playerObject.transform.position = position;

            playerObject.AddComponent<Rigidbody2D>()
                .gravityScale = 0f;

            // Follow the existing PlayerSwordTests convention
            LogAssert.Expect(
                LogType.Error,
                new Regex("PlayerController needs the InputSystem_Actions")
            );

            player = playerObject.AddComponent<PlayerController>();

            player.InputEnabled = false;
        }

        // Clean up after each test
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (testScene.IsValid() && testScene.isLoaded)
            {
                Scene cleanupScene = SceneManager.CreateScene(
                    "ChestPromptCleanup"
                );

                SceneManager.SetActiveScene(cleanupScene);

                yield return SceneManager.UnloadSceneAsync(testScene);
            }

            Time.timeScale = previousTimeScale;
        }
    }
}