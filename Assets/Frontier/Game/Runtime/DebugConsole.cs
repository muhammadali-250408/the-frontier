using System.Collections.Generic;
using Frontier.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Frontier.Game
{
    /// <summary>
    /// Minimal in-game console for the test scene. The backquote key (`) opens it; type a command such as
    /// <c>time.set 18:00</c>, <c>weather.set rain</c> or <c>help</c> and press Enter. While it is open the
    /// player behaviours listed in <see cref="disableWhileOpen"/> are switched off so typing doesn't move you.
    /// </summary>
    public sealed class DebugConsole : MonoBehaviour
    {
        [SerializeField] Behaviour[] disableWhileOpen;
        [SerializeField] int maxLines = 14;

        readonly List<string> _lines = new List<string> { "Debug console. Type help and press Enter. ` closes." };
        string _input = "";
        bool _open;
        bool _focus;
        GUIStyle _style;

        void Update()
        {
            if (TogglePressed()) SetOpen(!_open);
        }

        static bool TogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.backquoteKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.BackQuote);
#else
            return false;
#endif
        }

        void SetOpen(bool open)
        {
            _open = open;
            _focus = open;
            if (disableWhileOpen != null)
                foreach (var b in disableWhileOpen)
                    if (b != null) b.enabled = !open;
            if (open)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void OnGUI()
        {
            if (!_open) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };

            var e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    Submit();
                    e.Use();
                }
                else if (e.keyCode == KeyCode.BackQuote || e.character == '`')
                {
                    e.Use();   // don't type the toggle key into the field
                }
            }

            float w = Mathf.Min(Screen.width - 20f, 720f);
            float h = 24f + maxLines * 18f + 30f;
            var rect = new Rect(10f, Screen.height - h - 10f, w, h);
            GUI.Box(rect, GUIContent.none);
            GUI.Box(rect, GUIContent.none);   // drawn twice for a darker backing
            GUI.Label(new Rect(rect.x + 8f, rect.y + 6f, w - 16f, h - 40f), string.Join("\n", _lines), _style);

            GUI.SetNextControlName("FrontierConsoleInput");
            _input = GUI.TextField(new Rect(rect.x + 8f, rect.yMax - 30f, w - 16f, 22f), _input);
            if (_focus)
            {
                GUI.FocusControl("FrontierConsoleInput");
                _focus = false;
            }
        }

        void Submit()
        {
            string line = _input.Trim();
            _input = "";
            if (line.Length == 0) return;
            Add("> " + line);
            if (!Services.TryGet(out IDebugCommands commands))
            {
                Add("error: no debug command registry (is a GameBootstrap in the scene?)");
                return;
            }
            var result = commands.Execute(line);
            foreach (var l in result.ToString().Split('\n')) Add(l);
        }

        void Add(string line)
        {
            _lines.Add(line);
            while (_lines.Count > maxLines) _lines.RemoveAt(0);
        }
    }
}
