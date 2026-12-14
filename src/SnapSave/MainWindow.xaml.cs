using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using WinForms = System.Windows.Forms;

namespace SnapSave;

public partial class MainWindow : Window
{
    private const int HotkeyId = 0x5155;
    private const int WmHotkey = 0x0312;

    private AppSettings _settings = null!;
    private bool _isRecording;
    private bool _exiting;
    private WinForms.NotifyIcon? _tray;
    private Storyboard? _pulse;
    private nint _hookHandle;
    private NativeMethods.LowLevelKeyboardProc? _hookProc; // keep delegate alive

    public MainWindow()
    {
        InitializeComponent();
        _settings = AppSettings.Load();
        Loaded += OnLoaded;
        Closing += OnClosing;
    }

    // ---------- lifecycle ----------

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        FolderText.Text = _settings.SaveFolder;
        StatusText.Text = "Готово к работе";

        switch (_settings.Format.ToUpperInvariant())
        {
            case "JPG": JpgToggle.IsChecked = true; break;
            case "BMP": BmpToggle.IsChecked = true; break;
            default: PngToggle.IsChecked = true; break;
        }
        NotifySwitch.IsChecked = _settings.ShowNotifications;

        UpdateHotkeyDisplay();
        CreateTrayIcon();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var helper = new WindowInteropHelper(this);
        HwndSource.FromHwnd(helper.Handle)?.AddHook(WndProc);
        InstallKeyboardHook();
        RegisterCurrentHotkey();
    }

    // ---------- low-level keyboard hook (handles bare keys like PrintScreen / F12) ----------

    private void InstallKeyboardHook()
    {
        _hookProc = HookCallback;
        _hookHandle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL, _hookProc, 0, 0);
    }

    private nint HookCallback(int nCode, nint wParam, ref NativeMethods.KBDLLHOOKSTRUCT info)
    {
        if (nCode >= 0 &&
            (wParam == NativeMethods.WM_KEYDOWN || wParam == NativeMethods.WM_SYSKEYDOWN ||
             wParam == NativeMethods.WM_KEYUP || wParam == NativeMethods.WM_SYSKEYUP))
        {
            bool isDown = wParam == NativeMethods.WM_KEYDOWN || wParam == NativeMethods.WM_SYSKEYDOWN;

            // bare (modifier-less) hotkeys are handled here instead of RegisterHotKey,
            // so they work even when Windows or another app grabs the key first
            if (_settings.Modifiers == 0 && !_isRecording && info.vkCode == _settings.VirtualKey &&
                !AnyModifierPressed())
            {
                if (isDown)
                    Dispatcher.Invoke(TakeScreenshot);
                return 1; // swallow: prevent Snipping Tool / other apps from seeing the key
            }
        }
        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, ref info);
    }

    private static bool AnyModifierPressed()
    {
        return (NativeMethods.GetAsyncKeyState(0x10) & 0x8000) != 0 // Shift
            || (NativeMethods.GetAsyncKeyState(0x11) & 0x8000) != 0 // Ctrl
            || (NativeMethods.GetAsyncKeyState(0x12) & 0x8000) != 0 // Alt
            || (NativeMethods.GetAsyncKeyState(0x5B) & 0x8000) != 0; // Win
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_exiting)
        {
            // close to tray instead of exiting
            e.Cancel = true;
            Hide();
            return;
        }
        if (_hookHandle != nint.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = nint.Zero;
        }
        _tray?.Dispose();
    }

    // ---------- tray ----------

    private void CreateTrayIcon()
    {
        try
        {
            var icon = SystemIcons.Application;
            _tray = new WinForms.NotifyIcon
            {
                Icon = icon,
                Visible = true,
                Text = "SnapSave — скриншоты по горячей клавише",
            };

            var menu = new WinForms.ContextMenuStrip();
            var showItem = new WinForms.ToolStripMenuItem("Показать SnapSave", null, (_, _) => ShowFromTray());
            var captureItem = new WinForms.ToolStripMenuItem("Сделать скриншот", null, (_, _) => Dispatcher.Invoke(TakeScreenshot));
            var exitItem = new WinForms.ToolStripMenuItem("Выход", null, (_, _) =>
            {
                _exiting = true;
                Close();
            });
            menu.Items.Add(showItem);
            menu.Items.Add(captureItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(exitItem);

            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += (_, _) => ShowFromTray();
        }
        catch
        {
            // tray is optional
        }
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    // ---------- hotkeys ----------

    private void RegisterCurrentHotkey()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;

        NativeMethods.UnregisterHotKey(handle, HotkeyId);

        if (_settings.Modifiers == 0)
        {
            // bare key: handled by the low-level keyboard hook, no need to register
            StatusText.Text = "Горячая клавиша активна: " + RecordText.Text;
            return;
        }

        bool ok = NativeMethods.RegisterHotKey(handle, HotkeyId,
            _settings.Modifiers | NativeMethods.MOD_NOREPEAT, _settings.VirtualKey);

        if (!ok)
            StatusText.Text = "⚠ Не удалось зарегистрировать сочетание — клавишу, скорее всего, уже заняла другая программа. Попробуйте другое.";
        else
            StatusText.Text = "Горячая клавиша активна: " + RecordText.Text;
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam == HotkeyId)
        {
            handled = true;
            Dispatcher.Invoke(TakeScreenshot);
        }
        return nint.Zero;
    }

    private static uint MapModifiers(ModifierKeys mods)
    {
        uint result = 0;
        if (mods.HasFlag(ModifierKeys.Control)) result |= NativeMethods.MOD_CONTROL;
        if (mods.HasFlag(ModifierKeys.Alt)) result |= NativeMethods.MOD_ALT;
        if (mods.HasFlag(ModifierKeys.Shift)) result |= NativeMethods.MOD_SHIFT;
        if (mods.HasFlag(ModifierKeys.Windows)) result |= NativeMethods.MOD_WIN;
        return result;
    }

    private static string ModifiersToText(uint modifiers)
    {
        var parts = new List<string>();
        if ((modifiers & NativeMethods.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((modifiers & NativeMethods.MOD_ALT) != 0) parts.Add("Alt");
        if ((modifiers & NativeMethods.MOD_SHIFT) != 0) parts.Add("Shift");
        if ((modifiers & NativeMethods.MOD_WIN) != 0) parts.Add("Win");
        return string.Join(" + ", parts);
    }

    private static string KeyToText(uint vk)
    {
        var key = KeyInterop.KeyFromVirtualKey((int)vk);
        string name = key.ToString();
        if (name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1]))
            name = name.Substring(1); // D3 -> 3
        return name switch
        {
            "OemPlus" => "+",
            "OemMinus" => "-",
            "OemTilde" => "`",
            "OemOpenBrackets" => "[",
            "OemCloseBrackets" => "]",
            "OemSemicolon" => ";",
            "OemQuotes" => "'",
            "OemComma" => ",",
            "OemPeriod" => ".",
            "Oem2" => "/",
            "OemQuestion" => "/",
            "Oem5" => "\\",
            "Return" => "Enter",
            "Space" => "Space",
            _ => name,
        };
    }

    private void UpdateHotkeyDisplay()
    {
        var mods = ModifiersToText(_settings.Modifiers);
        var key = KeyToText(_settings.VirtualKey);
        RecordText.Text = mods.Length > 0 ? mods + " + " + key : key;
    }

    // ---------- hotkey recording ----------

    protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (!_isRecording) return;
        e.Handled = true;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Escape)
        {
            StopRecording();
            StatusText.Text = "Запись сочетания клавиш отменена";
            return;
        }

        // wait until a real (non-modifier) key is pressed
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LWin or Key.RWin
                 or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift)
            return;

        var modifiers = MapModifiers(Keyboard.Modifiers);
        // одиночные клавиши (F11, PrintScreen и т.п.) тоже разрешены

        _settings.Modifiers = modifiers;
        _settings.VirtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
        _settings.Save();

        RegisterCurrentHotkey();
        UpdateHotkeyDisplay();
        StopRecording();
        StatusText.Text = "Горячая клавиша обновлена: " + RecordText.Text;
    }

    private void StartRecording()
    {
        _isRecording = true;
        RecordRing.Visibility = Visibility.Visible;
        RecordText.Text = "Ожидание нажатия…";
        RecordText.Foreground = new System.Windows.Media.SolidColorBrush(
            System.Windows.Media.Color.FromRgb(0xA7, 0x8B, 0xFA));
        RecordBox.BorderBrush = (System.Windows.Media.Brush)FindResource("AccentBrush");
        Focusable = true;
        Focus();

        _pulse = (Storyboard?)Resources["PulseStoryboard"];
        _pulse?.Begin(this);
        StatusText.Text = "Нажмите сочетание клавиш… (Esc — отмена)";
    }

    private void StopRecording()
    {
        _isRecording = false;
        _pulse?.Stop();
        RecordRing.Visibility = Visibility.Collapsed;
        RecordText.Foreground = (System.Windows.Media.Brush)FindResource("TextPrimary");
        RecordBox.BorderBrush = (System.Windows.Media.Brush)FindResource("InputBorder");
        UpdateHotkeyDisplay();
    }

    // ---------- screenshot ----------

    private void TakeScreenshot()
    {
        try
        {
            string path = ScreenshotService.Save(_settings);
            var fileName = Path.GetFileName(path);

            if (_settings.ShowNotifications)
            {
                ToastService.Notify(path, () =>
                    _tray?.ShowBalloonTip(2500, "SnapSave", "Скриншот сохранён: " + fileName, WinForms.ToolTipIcon.Info));
            }

            StatusText.Text = $"Сохранено: {fileName}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка: " + ex.Message;
        }
    }

    // ---------- UI events ----------

    private void HotkeyGrid_Click(object sender, MouseButtonEventArgs e) => StartRecording();

    private void BrowseButton_Click(object sender, RoutedEventArgs e) => PickFolder();

    private void FolderDisplay_Click(object sender, MouseButtonEventArgs e) => PickFolder();

    private void PickFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Выберите папку для скриншотов",
            InitialDirectory = Directory.Exists(_settings.SaveFolder) ? _settings.SaveFolder : AppSettings.DefaultFolder,
        };
        if (dialog.ShowDialog(this) == true)
        {
            _settings.SaveFolder = dialog.FolderName;
            _settings.Save();
            FolderText.Text = _settings.SaveFolder;
            StatusText.Text = "Папка сохранения обновлена";
        }
    }

    private void FormatToggle_Checked(object sender, RoutedEventArgs e)
    {
        if (_settings == null) return;
        _settings.Format = (sender as System.Windows.Controls.RadioButton)?.Content?.ToString() ?? "PNG";
        _settings.Save();
    }

    private void NotifySwitch_Changed(object sender, RoutedEventArgs e)
    {
        if (_settings == null) return;
        _settings.ShowNotifications = NotifySwitch.IsChecked == true;
        _settings.Save();
    }

    private void CaptureButton_Click(object sender, RoutedEventArgs e) => TakeScreenshot();

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_settings.SaveFolder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = _settings.SaveFolder,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            StatusText.Text = "Не удалось открыть папку: " + ex.Message;
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        _exiting = true;
        Close();
    }
}