using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DungeonCrawler.Core;
using DungeonCrawler.Player;

namespace DungeonCrawler.UI
{
    // shown when the player dies (GameManager opens it a moment after death, so the greyed-out player is seen first),
    // or when they choose End Run in the pause menu. pauses the game, shows how long the run lasted and how many enemies were defeated, and offers try again or
    // back to the main menu. same look as the level complete screen, in red. builds itself the first time it's needed
    public class GameOverScreen : MonoBehaviour
    {
        public const string MainMenuScene = "Main Menu";

        private static readonly Color Backdrop = new Color(0.08f, 0f, 0f, 0.78f);
        private static readonly Color Fill = new Color(0.13f, 0.1f, 0.1f, 0.97f);
        private static readonly Color Light = new Color(0.75f, 0.22f, 0.2f);
        private static readonly Color Dark = new Color(0.36f, 0.08f, 0.07f);
        private static readonly Color Outline = new Color(0.02f, 0.01f, 0.01f);
        private static readonly Color Red = new Color(0.95f, 0.28f, 0.25f);
        private static readonly Color Cream = new Color(0.93f, 0.88f, 0.8f);
        private static readonly Color ButtonFill = new Color(0.24f, 0.19f, 0.17f, 0.97f);
        private static readonly Color ButtonLight = new Color(0.36f, 0.3f, 0.26f);
        private static readonly Color ButtonDark = new Color(0.06f, 0.05f, 0.05f);

        public static GameOverScreen Instance { get; private set; }
        public static bool IsShowing => Instance != null && Instance.root != null && Instance.root.activeSelf;

        public string TimeText => timeText != null ? timeText.text : "";
        public string EnemiesText => enemiesText != null ? enemiesText.text : "";
        public Button TryAgainButton { get; private set; }
        public Button MainMenuButton { get; private set; }

        private GameObject root;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI timeText;
        private TextMeshProUGUI enemiesText;
        private PlayerController player;
        private float timeScaleBefore = 1f;

        public string Title => titleText != null ? titleText.text : "";

        // died: false when the player ended the run themselves from the pause menu
        public static void Show(PlayerController player, bool died = true)
        {
            if (Instance == null)
            {
                var go = new GameObject("GameOverScreen");
                Instance = go.AddComponent<GameOverScreen>();
                Instance.Build();
            }
            Instance.Open(player, died);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            if (root != null && root.activeSelf) Time.timeScale = timeScaleBefore; // never leave the game frozen
            Instance = null;
        }

        private void Open(PlayerController deadPlayer, bool died)
        {
            if (root.activeSelf) return; // one screen per death
            player = deadPlayer;
            if (player != null) player.InputEnabled = false;

            titleText.text = died ? "YOU DIED" : "RUN ENDED";
            timeText.text = "Survived  " + RunStats.FormatTime(RunStats.Elapsed);
            enemiesText.text = "Enemies defeated  " + RunStats.EnemiesDefeated;

            if (ChestPanel.Instance != null) ChestPanel.Instance.Hide();
            timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f; // enemies stop while the screen is up
            root.SetActive(true);
            EnsureEventSystem();
        }

        public void Close()
        {
            if (!root.activeSelf) return;
            root.SetActive(false);
            Time.timeScale = timeScaleBefore;
            player = null; // the run is over, so input stays off until the level reloads
        }

        // dying loses your loot and sends you back to the start of the level, the same as before this screen existed
        public void TryAgain()
        {
            Close();
            if (GameManager.Instance != null) GameManager.Instance.ResetRun();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void GoToMainMenu()
        {
            Close();
            SceneManager.LoadScene(MainMenuScene);
        }

        // buttons need an event system, and a scene started on its own in a test might not have one
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450; // over the hud and the chest screen, under the room transition
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            TMP_FontAsset font = ChestPanel.Instance != null ? ChestPanel.Instance.Font : null;

            root = new GameObject("Root", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            Stretch((RectTransform)root.transform);

            var backdrop = NewImage("Backdrop", root.transform, PixelUI.Solid(Backdrop));
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true; // nothing behind it can be clicked

            var panel = NewImage("Panel", root.transform, PixelUI.Bevel(Fill, Light, Dark, Outline, 2));
            panel.type = Image.Type.Sliced;
            panel.pixelsPerUnitMultiplier = 0.25f;
            panel.rectTransform.sizeDelta = new Vector2(620f, 400f);

            titleText = NewText(panel.transform, font, "YOU DIED", 52f, Red);
            Place(titleText.rectTransform, new Vector2(0f, 128f), new Vector2(560f, 64f));

            timeText = NewText(panel.transform, font, "", 26f, Cream);
            Place(timeText.rectTransform, new Vector2(0f, 46f), new Vector2(560f, 40f));
            enemiesText = NewText(panel.transform, font, "", 26f, Cream);
            Place(enemiesText.rectTransform, new Vector2(0f, 4f), new Vector2(560f, 40f));

            TryAgainButton = NewButton(panel.transform, font, "TRY AGAIN", new Vector2(-138f, -112f), TryAgain);
            MainMenuButton = NewButton(panel.transform, font, "MAIN MENU", new Vector2(138f, -112f), GoToMainMenu);

            root.SetActive(false);
        }

        private Button NewButton(Transform parent, TMP_FontAsset font, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var body = NewImage(label, parent, PixelUI.Bevel(ButtonFill, ButtonLight, ButtonDark, Outline, 2));
            body.type = Image.Type.Sliced;
            body.pixelsPerUnitMultiplier = 0.25f;
            body.raycastTarget = true;
            Place(body.rectTransform, pos, new Vector2(240f, 64f));

            var button = body.gameObject.AddComponent<Button>();
            button.targetGraphic = body;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.95f, 0.85f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.7f);
            button.colors = colors;
            button.onClick.AddListener(onClick);

            var text = NewText(body.transform, font, label, 24f, Cream);
            Stretch(text.rectTransform);
            return button;
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI NewText(Transform parent, TMP_FontAsset font, string text, float size, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }

        private static void Place(RectTransform r, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
