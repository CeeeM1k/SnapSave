using Microsoft.Toolkit.Uwp.Notifications;

namespace SnapSave;

/// <summary>Shows a Windows toast notification; falls back to a tray balloon tip.</summary>
public static class ToastService
{
    public static void Notify(string filePath, Action? fallback = null)
    {
        var fileName = System.IO.Path.GetFileName(filePath);
        try
        {
            new ToastContentBuilder()
                .AddText("SnapSave — скриншот сохранён")
                .AddText(fileName)
                .Show();
        }
        catch
        {
            fallback?.Invoke();
        }
    }
}