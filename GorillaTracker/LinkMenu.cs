using System;
using System.Collections;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Networking;

namespace GorillaTracker
{
    /// <summary>
    /// Small desktop window (press T): paste the /link token, Link / Unlink.
    /// Dark window with white edges. Drag the title bar to move it; the position is remembered.
    /// </summary>
    public partial class Plugin
    {
        private const int MenuWindowId = 0x47545452;
        private const float MenuWidth = 340f;
        private static readonly Regex TokenShape = new Regex(@"^\d{15,20}\.[A-Za-z0-9_-]{20,}$");

        private ConfigEntry<string> menuKey;
        private ConfigEntry<float> menuX, menuY;
        private bool menuOpen;
        private Rect menuRect;
        private string tokenInput = "";
        private string menuMsg = "";
        private bool linking;
        private bool inputSystemBroken;

        private GUIStyle winStyle, btnStyle, fieldStyle, labelStyle, smallStyle;
        private Texture2D texWin, texBtn, texBtnHover, texBtnActive, texField;

        private void InitMenu()
        {
            menuKey = Config.Bind("Menu", "Key", "T",
                "Key that opens/closes the GorillaTracker window (e.g. T, F8, Insert).");
            menuX = Config.Bind("Menu", "X", 40f, "Window position on the screen (saved when you move it).");
            menuY = Config.Bind("Menu", "Y", 40f, "Window position on the screen (saved when you move it).");
            menuRect = new Rect(menuX.Value, menuY.Value, MenuWidth, 10f);
        }

        // ---------------------------------------------------------------- open / close
        private void MenuKeyCheck()
        {
            // While typing in the token box, T is a letter, not the menu key.
            if (menuOpen && GUIUtility.keyboardControl != 0) return;
            if (!MenuKeyPressed()) return;

            menuOpen = !menuOpen;
            if (menuOpen)
            {
                menuMsg = "";
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else
            {
                SaveMenuPos();
            }
        }

        private bool MenuKeyPressed()
        {
            string keyName = (menuKey.Value ?? "T").Trim();
            if (!inputSystemBroken)
            {
                try
                {
                    var kb = UnityEngine.InputSystem.Keyboard.current;
                    if (kb == null) return false;
                    if (!Enum.TryParse(keyName, true, out UnityEngine.InputSystem.Key key))
                        key = UnityEngine.InputSystem.Key.T;
                    return kb[key].wasPressedThisFrame;
                }
                catch
                {
                    inputSystemBroken = true; // fall back to the old input manager
                }
            }
            try
            {
                if (!Enum.TryParse(keyName, true, out KeyCode code)) code = KeyCode.T;
                return Input.GetKeyDown(code);
            }
            catch
            {
                return false;
            }
        }

        private void SaveMenuPos()
        {
            if (menuX == null) return;
            menuX.Value = Mathf.Round(menuRect.x);
            menuY.Value = Mathf.Round(menuRect.y);
        }

        // ---------------------------------------------------------------- look: dark inside, white edges
        private static Texture2D Framed(Color fill, Color edge, int edgePx)
        {
            const int size = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool border = x < edgePx || y < edgePx || x >= size - edgePx || y >= size - edgePx;
                    tex.SetPixel(x, y, border ? edge : fill);
                }
            tex.Apply();
            return tex;
        }

        private void EnsureStyles()
        {
            if (winStyle != null && texWin != null) return;
            Color white = Color.white;
            texWin = Framed(new Color(0.10f, 0.10f, 0.11f, 0.97f), white, 2);
            texBtn = Framed(new Color(0.18f, 0.18f, 0.20f, 1f), white, 1);
            texBtnHover = Framed(new Color(0.28f, 0.28f, 0.31f, 1f), white, 1);
            texBtnActive = Framed(new Color(0.40f, 0.40f, 0.44f, 1f), white, 1);
            texField = Framed(new Color(0.05f, 0.05f, 0.06f, 1f), white, 1);

            winStyle = new GUIStyle(GUI.skin.window)
            {
                border = new RectOffset(3, 3, 3, 3),
                padding = new RectOffset(10, 10, 24, 10),
                fontStyle = FontStyle.Bold
            };
            winStyle.normal.background = winStyle.onNormal.background = texWin;
            winStyle.focused.background = winStyle.onFocused.background = texWin;
            winStyle.normal.textColor = winStyle.onNormal.textColor = white;
            winStyle.focused.textColor = winStyle.onFocused.textColor = white;

            btnStyle = new GUIStyle(GUI.skin.button) { border = new RectOffset(2, 2, 2, 2) };
            btnStyle.normal.background = texBtn;
            btnStyle.hover.background = texBtnHover;
            btnStyle.active.background = texBtnActive;
            btnStyle.normal.textColor = btnStyle.hover.textColor = btnStyle.active.textColor = white;

            fieldStyle = new GUIStyle(GUI.skin.textField) { border = new RectOffset(2, 2, 2, 2) };
            fieldStyle.normal.background = fieldStyle.hover.background = fieldStyle.focused.background = texField;
            fieldStyle.normal.textColor = fieldStyle.hover.textColor = fieldStyle.focused.textColor = white;

            labelStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
            labelStyle.normal.textColor = white;
            smallStyle = new GUIStyle(labelStyle) { fontSize = Mathf.Max(9, labelStyle.fontSize - 2) };
            smallStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
        }

        // ---------------------------------------------------------------- drawing
        private void OnGUI()
        {
            if (!menuOpen) return;
            EnsureStyles();
            menuRect = GUILayout.Window(MenuWindowId, menuRect, DrawMenu, "GorillaTracker", winStyle,
                GUILayout.Width(MenuWidth));
            // keep it on the screen
            menuRect.x = Mathf.Clamp(menuRect.x, 0f, Mathf.Max(0f, Screen.width - menuRect.width));
            menuRect.y = Mathf.Clamp(menuRect.y, 0f, Mathf.Max(0f, Screen.height - 40f));
        }

        private void DrawMenu(int id)
        {
            if (IsConfigured)
            {
                GUILayout.Label("Status: LINKED", labelStyle);
                GUILayout.Label(failStreak > 0 ? "Bot: can't reach it right now, retrying..."
                    : lastOkTime > 0f ? "Bot: connected" : "Bot: connecting...", labelStyle);
            }
            else
            {
                GUILayout.Label("Status: NOT LINKED", labelStyle);
                GUILayout.Label("In Discord type /link, copy the token and paste it here.", labelStyle);
            }

            GUILayout.Space(6);
            GUILayout.Label(IsConfigured ? "New token:" : "Token:", labelStyle);
            tokenInput = GUILayout.PasswordField(tokenInput ?? "", '*', 120, fieldStyle, GUILayout.Height(22));

            GUILayout.Space(2);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Paste", btnStyle, GUILayout.Height(24)))
            {
                tokenInput = (GUIUtility.systemCopyBuffer ?? "").Trim();
                GUIUtility.keyboardControl = 0;
            }
            GUI.enabled = !linking && !string.IsNullOrWhiteSpace(tokenInput);
            if (GUILayout.Button(linking ? "Checking..." : "Link", btnStyle, GUILayout.Height(24)))
                StartCoroutine(LinkToken(tokenInput.Trim()));
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            if (IsConfigured)
            {
                GUILayout.Space(2);
                if (GUILayout.Button("Unlink", btnStyle, GUILayout.Height(24)))
                    Unlink();
            }

            if (!string.IsNullOrEmpty(menuMsg))
            {
                GUILayout.Space(6);
                GUILayout.Label(menuMsg, labelStyle);
            }

            GUILayout.Space(6);
            GUILayout.Label($"{menuKey.Value} = open / close  ·  drag the title bar to move", smallStyle);
            if (GUILayout.Button("Close", btnStyle, GUILayout.Height(22)))
            {
                menuOpen = false;
                SaveMenuPos();
            }

            GUI.DragWindow(new Rect(0, 0, 10000, 22));
        }

        // ---------------------------------------------------------------- link / unlink
        private IEnumerator LinkToken(string candidate)
        {
            if (!TokenShape.IsMatch(candidate))
            {
                menuMsg = "That is not a full token. In Discord: /link, then triple-click the token to copy ALL of it.";
                yield break;
            }

            linking = true;
            menuMsg = "Checking token... (the bot may need up to a minute to wake up)";
            // /linked checks the token, marks you linked and sends you a DM
            using (var req = BuildRequest("{}", candidate, ApiBase + "/linked"))
            {
                req.timeout = 60;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    token.Value = candidate;
                    Config.Save();
                    tokenInput = "";
                    GUIUtility.keyboardControl = 0;
                    lastKey = null;
                    nextAllowedSend = 0f;
                    failStreak = 0;
                    warnedNotConfigured = false;
                    menuMsg = "Linked! You got a DM, and your Discord tracker updates in a few seconds.";
                    Logger.LogInfo("Linked from the in-game window.");
                }
                else if (req.responseCode == 401)
                {
                    menuMsg = "Wrong token. Run /link in Discord again and copy the whole token.";
                }
                else
                {
                    menuMsg = $"Can't reach the bot ({req.error}). Try again in a minute.";
                }
            }
            linking = false;
        }

        private void Unlink()
        {
            string old = TokenValue;
            if (old.Length > 0) StartCoroutine(SendUnlink(old));
            token.Value = "";
            Config.Save();
            lastKey = null;
            lastOkTime = -1f;
            warnedNotConfigured = true; // no "not linked" log spam, the user just did it
            menuMsg = "Unlinked. Your tracker shows offline and you got a DM about it. Paste a token to link again.";
            Logger.LogInfo("Unlinked from the in-game window.");
        }

        /// <summary>Tells the bot: show offline and DM the owner.</summary>
        private IEnumerator SendUnlink(string oldToken)
        {
            using (var req = BuildRequest("{}", oldToken, ApiBase + "/unlink"))
            {
                req.timeout = 30;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                    Logger.LogWarning($"Unlink message to the bot failed ({req.responseCode} {req.error}).");
            }
        }
    }
}
