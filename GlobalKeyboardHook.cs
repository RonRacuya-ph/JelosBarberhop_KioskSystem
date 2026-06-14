using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public class GlobalKeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook,
            LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode,
            IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        public event EventHandler<KeyPressedEventArgs> KeyPressed;
        public event EventHandler<KeyPressedEventArgs> KeyReleased;

        private LowLevelKeyboardProc _proc;
        private IntPtr _hookID = IntPtr.Zero;
        private bool _isHooked = false;

        // Button cooldown tracking
        private Dictionary<Keys, DateTime> lastPressTimes = new Dictionary<Keys, DateTime>();
        private int cooldownSeconds = 3; // Default 3 seconds

        public GlobalKeyboardHook()
        {
            _proc = HookCallback;
            LoadCooldownFromDatabase();
        }

        // Load cooldown from database
        private void LoadCooldownFromDatabase()
        {
            try
            {
                cooldownSeconds = Database.GetButtonCooldown();
            }
            catch
            {
                cooldownSeconds = 3; // Default fallback
            }
        }

        // Update cooldown setting
        public void UpdateCooldown(int seconds)
        {
            cooldownSeconds = Math.Max(1, Math.Min(60, seconds));
        }

        // Check if key is in cooldown
        private bool IsInCooldown(Keys key)
        {
            if (!lastPressTimes.ContainsKey(key))
            {
                return false; // Never pressed before
            }

            TimeSpan timeSinceLastPress = DateTime.Now - lastPressTimes[key];
            return timeSinceLastPress.TotalSeconds < cooldownSeconds;
        }

        // Get remaining cooldown time
        private double GetRemainingCooldown(Keys key)
        {
            if (!lastPressTimes.ContainsKey(key))
            {
                return 0;
            }

            TimeSpan timeSinceLastPress = DateTime.Now - lastPressTimes[key];
            double remaining = cooldownSeconds - timeSinceLastPress.TotalSeconds;
            return Math.Max(0, remaining);
        }

        // Record key press for cooldown tracking
        private void RecordKeyPress(Keys key)
        {
            lastPressTimes[key] = DateTime.Now;
        }

        // Clear all cooldowns (can be called from settings)
        public void ClearAllCooldowns()
        {
            lastPressTimes.Clear();
        }

        public void Hook()
        {
            if (_isHooked) return;

            _hookID = SetHook(_proc);
            _isHooked = true;
        }

        public void Unhook()
        {
            if (!_isHooked) return;

            UnhookWindowsHookEx(_hookID);
            _isHooked = false;
        }

        private IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (var curProcess = System.Diagnostics.Process.GetCurrentProcess())
            using (var curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc,
                    GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                var keyData = (Keys)vkCode;

                // Check if queue display is running
                bool queueDisplayRunning = Application.OpenForms
                    .OfType<frmQueueDisplay>()
                    .Any(f => f.Visible && !f.IsDisposed);

                // Check if admin form is running (for settings)
                bool adminFormRunning = Application.OpenForms
                    .OfType<frmAdmin>()
                    .Any();

                // Only process if either form is running
                if (queueDisplayRunning || adminFormRunning)
                {
                    if (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN)
                    {
                        // Check if this is a Pico button (F13-F24)
                        if (IsPicoKey(keyData))
                        {
                            // Check cooldown before processing
                            if (IsInCooldown(keyData))
                            {
                                // NO SOUND during cooldown - just block the key
                                return (IntPtr)1;
                            }

                            // Record the press for cooldown
                            RecordKeyPress(keyData);

                            // Play success sound - only when button is pressed (not in cooldown)
                            System.Media.SystemSounds.Beep.Play();

                            KeyPressed?.Invoke(this, new KeyPressedEventArgs(keyData));
                            return (IntPtr)1; // Block from other apps
                        }
                    }
                    else if (wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP)
                    {
                        if (IsPicoKey(keyData))
                        {
                            KeyReleased?.Invoke(this, new KeyPressedEventArgs(keyData));
                        }
                    }
                }
            }

            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        private bool IsPicoKey(Keys key)
        {
            // Check for F13-F24 (Pico buttons)
            return (key >= Keys.F13 && key <= Keys.F24);
        }

        // Method to check if regular keyboard key is in cooldown
        public bool IsKeyInCooldown(Keys key)
        {
            return IsInCooldown(key);
        }

        // Method to get remaining cooldown for any key
        public double GetKeyRemainingCooldown(Keys key)
        {
            return GetRemainingCooldown(key);
        }

        // Method to manually record a key press (for non-Pico buttons)
        public void ManuallyRecordKeyPress(Keys key)
        {
            RecordKeyPress(key);
        }

        public void Dispose()
        {
            Unhook();
        }
    }

    public class KeyPressedEventArgs : EventArgs
    {
        public Keys KeyCode { get; private set; }

        public KeyPressedEventArgs(Keys keyCode)
        {
            KeyCode = keyCode;
        }
    }
}