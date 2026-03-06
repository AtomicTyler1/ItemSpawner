using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ItemSpawner
{
    [BepInAutoPlugin]
    public partial class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log { get; private set; } = null!;

        public static ConfigEntry<KeyCode> toggleButton;

        public static List<PlayerInventory> playerList = new List<PlayerInventory>();

        public static Harmony harmony = null!;

        private bool showMenu = false;
        private Vector2 scrollPosition = Vector2.zero;
        private Vector2 playerScrollPosition = Vector2.zero;
        private Rect windowRect = new Rect(100, 100, 600, 400);
        private GUIStyle windowStyle;
        private GUIStyle buttonStyle;
        private GUIStyle playerButtonStyle;
        private GUIStyle labelStyle;
        private GUIStyle selectedPlayerStyle;
        private bool stylesInitialized = false;

        private PlayerInventory selectedPlayer = null;
        private bool isHost = false;

        private bool hasBeenDrawn = false;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo($"Plugin {Name} is loaded!");

            harmony = new Harmony(Id);
            harmony.PatchAll();
            toggleButton = Config.Bind("Keybinds", "Toggle Menu", KeyCode.H, "The button that is pressed to toggle the item spawner GUI.");
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            stylesInitialized = false;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (GameManager.instance != null)
            {
                if (GameManager.instance.localPlayerInventory == null) return;
                isHost = GameManager.instance.localPlayerInventory.isHost;
            }

            if (playerList.Count == 0) return;

            Key newSystemKey = (Key)Enum.Parse(typeof(Key), toggleButton.Value.ToString(), true);
            if (keyboard[newSystemKey].wasPressedThisFrame)
            {
                ToggleMenu();
            }
        }

        void ToggleMenu()
        {
            showMenu = !showMenu;
            if (showMenu)
            {
                hasBeenDrawn = false;

                selectedPlayer = GameManager.instance?.localPlayerInventory;

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void OnGUI()
        {
            if (!showMenu) return;

            InitializeStyles();

            if (!hasBeenDrawn)
            {
                GUI.color = new Color(1, 1, 1, 0.95f);
                hasBeenDrawn = true;
            }
            else
            {
                if (windowRect.Contains(Event.current.mousePosition))
                {
                    GUI.color = new Color(1, 1, 1, 0.95f);
                }
                else
                {
                    GUI.color = new Color(1, 1, 1, 0.3f);
                }
            }

            windowRect = GUILayout.Window(0, windowRect, DrawWindow, "Item Spawner", windowStyle);
        }

        void InitializeStyles()
        {
            if (stylesInitialized) return;

            windowStyle = new GUIStyle(GUI.skin.window);
            windowStyle.normal.background = MakeTexture(2, 2, new Color(0.1f, 0.1f, 0.1f, 0.9f));

            buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.normal.background = MakeTexture(2, 2, new Color(0.3f, 0.3f, 0.3f, 0.8f));
            buttonStyle.hover.background = MakeTexture(2, 2, new Color(0.4f, 0.4f, 0.4f, 0.9f));
            buttonStyle.active.background = MakeTexture(2, 2, new Color(0.2f, 0.2f, 0.2f, 0.9f));
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.yellow;
            buttonStyle.alignment = TextAnchor.MiddleLeft;
            buttonStyle.padding = new RectOffset(10, 10, 5, 5);

            playerButtonStyle = new GUIStyle(GUI.skin.button);
            playerButtonStyle.normal.background = MakeTexture(2, 2, new Color(0.25f, 0.25f, 0.25f, 0.8f));
            playerButtonStyle.hover.background = MakeTexture(2, 2, new Color(0.35f, 0.35f, 0.35f, 0.9f));
            playerButtonStyle.active.background = MakeTexture(2, 2, new Color(0.2f, 0.2f, 0.2f, 0.9f));
            playerButtonStyle.normal.textColor = Color.white;
            playerButtonStyle.hover.textColor = Color.yellow;
            playerButtonStyle.alignment = TextAnchor.MiddleLeft;
            playerButtonStyle.padding = new RectOffset(10, 10, 5, 5);

            selectedPlayerStyle = new GUIStyle(GUI.skin.button);
            selectedPlayerStyle.normal.background = MakeTexture(2, 2, new Color(0.4f, 0.8f, 0.4f, 0.8f));
            selectedPlayerStyle.hover.background = MakeTexture(2, 2, new Color(0.5f, 0.9f, 0.5f, 0.9f));
            selectedPlayerStyle.active.background = MakeTexture(2, 2, new Color(0.3f, 0.7f, 0.3f, 0.9f));
            selectedPlayerStyle.normal.textColor = Color.white;
            selectedPlayerStyle.hover.textColor = Color.yellow;
            selectedPlayerStyle.alignment = TextAnchor.MiddleLeft;
            selectedPlayerStyle.padding = new RectOffset(10, 10, 5, 5);

            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.normal.textColor = Color.white;
            labelStyle.fontSize = 14;
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.alignment = TextAnchor.MiddleCenter;

            stylesInitialized = true;
        }

        Texture2D MakeTexture(int width, int height, Color color)
        {
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = color;

            Texture2D texture = new Texture2D(width, height);
            texture.SetPixels(pixels);
            texture.Apply();

            texture.hideFlags = HideFlags.DontSave;

            return texture;
        }

        void DrawWindow(int windowID)
        {
            GUI.DragWindow(new Rect(0, 0, 10000, 30));

            if (!isHost)
            {
                GUILayout.BeginVertical();
                GUILayout.FlexibleSpace();
                GUILayout.Label("You must be the host to use this menu!", labelStyle);
                GUILayout.Space(10);
                if (GUILayout.Button("Close", GUILayout.Height(30)))
                {
                    ToggleMenu();
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndVertical();
                return;
            }

            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical(GUILayout.Width(300));

            GUILayout.Label("Available Items", labelStyle);
            GUILayout.Space(10);

            if (GameManager.instance?.allItems == null)
            {
                GUILayout.Label("Items not loaded yet...");
            }
            else
            {
                ItemData[] items = GameManager.instance.allItems.items;

                if (selectedPlayer == null)
                {
                    GUILayout.Label("Select a player first...");
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Giving to:", GUILayout.Width(70));
                    GUILayout.Label(GetPlayerName(selectedPlayer), buttonStyle, GUILayout.Height(25));
                    GUILayout.EndHorizontal();
                    GUILayout.Space(10);

                    scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Width(280), GUILayout.Height(250));

                    foreach (ItemData item in items)
                    {
                        if (item == null) continue;

                        GUILayout.BeginHorizontal();

                        if (item.Icon != null)
                        {
                            GUILayout.Box(item.Icon.texture, GUILayout.Width(32), GUILayout.Height(32));
                        }

                        if (GUILayout.Button(item.LocalizedName.GetLocalizedString(), buttonStyle, GUILayout.Height(40)))
                        {
                            GiveItem(item, selectedPlayer);
                        }

                        GUILayout.EndHorizontal();
                        GUILayout.Space(2);
                    }

                    GUILayout.EndScrollView();
                }
            }

            GUILayout.EndVertical();

            GUILayout.BeginVertical(GUILayout.Width(280));

            GUILayout.Label("Players", labelStyle);
            GUILayout.Space(10);

            playerScrollPosition = GUILayout.BeginScrollView(playerScrollPosition, GUILayout.Width(260), GUILayout.Height(300));

            var sortedPlayers = playerList
                .Where(p => p != null && p.PlayerInfo != null)
                .OrderByDescending(p => p == GameManager.instance?.localPlayerInventory)
                .ThenBy(p => GetPlayerName(p));

            foreach (PlayerInventory player in sortedPlayers)
            {
                if (player == null || player.PlayerInfo == null) continue;

                string playerName = GetPlayerName(player);

                if (player == GameManager.instance?.localPlayerInventory)
                {
                    playerName += " (You)";
                }

                GUIStyle style = (player == selectedPlayer) ? selectedPlayerStyle : playerButtonStyle;

                if (GUILayout.Button(playerName, style, GUILayout.Height(30)))
                {
                    selectedPlayer = player;
                    Log.LogInfo($"Selected player: {playerName}");
                }
            }

            GUILayout.EndScrollView();

            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close", GUILayout.Height(30)))
            {
                ToggleMenu();
            }
        }

        private string GetPlayerName(PlayerInventory player)
        {
            try
            {
                if (player?.PlayerInfo?.PlayerId != null)
                {
                    return player.PlayerInfo.PlayerId.PlayerNameNoRichText;
                }
            }
            catch (Exception ex)
            {
                Log.LogError($"Error getting player name: {ex.Message}");
            }
            return "Unknown Player";
        }

        private void GiveItem(ItemData item, PlayerInventory player)
        {
            if (player == null)
            {
                Log.LogError("PlayerInventory is null");
                return;
            }

            if (!isHost)
            {
                Log.LogWarning("Non-host attempted to spawn item");
                return;
            }

            player.ServerTryAddItem(item.Type, item.MaxUses);
            Log.LogInfo($"Spawned item: {item.LocalizedName.GetLocalizedString()} for player: {GetPlayerName(player)}");
        }
    }

    [HarmonyPatch]
    public static class ItemSpawnerPatches
    {

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.Awake))]
        public static void PlayerInventoryPatch(PlayerInventory __instance)
        {
            var playerList = Plugin.playerList;
            if (playerList.Contains(__instance)) return;
            __instance.gameObject.AddComponent<PlayerInventoryHelper>();
            playerList.Add(__instance);
            Plugin.Log.LogInfo($"Player: {GetPlayerNameSafe(__instance)} was added to the list.");
        }

        private static string GetPlayerNameSafe(PlayerInventory player)
        {
            try
            {
                if (player?.PlayerInfo?.PlayerId != null)
                {
                    return player.PlayerInfo.PlayerId.PlayerNameNoRichText;
                }
            }
            catch { }
            return "Unknown Player";
        }
    }

    public class PlayerInventoryHelper : MonoBehaviour
    {
        void OnDestroy()
        {
            var inv = gameObject.GetComponent<PlayerInventory>();
            if (inv != null)
            {
                string playerName = "Unknown Player";
                try
                {
                    if (inv.PlayerInfo?.PlayerId != null)
                    {
                        playerName = inv.PlayerInfo.PlayerId.PlayerNameNoRichText;
                    }
                }
                catch { }

                Plugin.Log.LogInfo($"Player: {playerName} was removed from the list.");
                Plugin.playerList.Remove(inv);
            }
        }
    }
}