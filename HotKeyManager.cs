using System;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public static class HotkeyManager
    {
        private static Dictionary<string, Action> _hotkeyActions = new Dictionary<string, Action>();

        public static void RegisterHotkey(string formName, string hotkey, Action action)
        {
            string key = $"{formName}_{hotkey}";
            _hotkeyActions[key] = action;
        }

        public static bool ProcessHotkey(Form form, KeyEventArgs e)
        {
            string formName = form.GetType().Name;

            // Pi Pico Hotkeys - Ctrl+Shift+Number
            if (e.Control && e.Shift && !e.Alt)
            {
                string hotkey = $"CtrlShift{GetKeyNumber(e.KeyCode)}";
                string key = $"{formName}_{hotkey}";

                if (_hotkeyActions.ContainsKey(key))
                {
                    _hotkeyActions[key].Invoke();
                    e.Handled = true;
                    return true;
                }
            }

            return false;
        }

        private static int GetKeyNumber(Keys keyCode)
        {
            switch (keyCode)
            {
                case Keys.D0:
                case Keys.NumPad0:
                    return 0;
                case Keys.D1:
                case Keys.NumPad1:
                    return 1;
                case Keys.D2:
                case Keys.NumPad2:
                    return 2;
                case Keys.D3:
                case Keys.NumPad3:
                    return 3;
                case Keys.D4:
                case Keys.NumPad4:
                    return 4;
                case Keys.D5:
                case Keys.NumPad5:
                    return 5;
                case Keys.D6:
                case Keys.NumPad6:
                    return 6;
                case Keys.D7:
                case Keys.NumPad7:
                    return 7;
                case Keys.D8:
                case Keys.NumPad8:
                    return 8;
                case Keys.D9:
                case Keys.NumPad9:
                    return 9;
                default:
                    return -1;
            }
        }

        public static void CleanupFormHotkeys(string formName)
        {
            // Remove all hotkeys for a specific form
            var keysToRemove = new List<string>();
            foreach (var key in _hotkeyActions.Keys)
            {
                if (key.StartsWith(formName + "_"))
                {
                    keysToRemove.Add(key);
                }
            }

            foreach (var key in keysToRemove)
            {
                _hotkeyActions.Remove(key);
            }
        }
    }
}