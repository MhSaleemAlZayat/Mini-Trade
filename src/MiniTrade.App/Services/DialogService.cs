using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using MiniTrade.Domain.Enums;

namespace MiniTrade.App.Services;

public interface IDialogService
{
    void ShowInfo(string message, string? title = null);
    void ShowError(string message, string? title = null);
    string? BrowseFolder(string? initialPath = null);
    void OpenFolderInExplorer(string folderPath);
}

public sealed class DialogService(ILocalizationService localization) : IDialogService
{
    public void ShowInfo(string message, string? title = null)
    {
        ShowMessage(message, title, MessageBoxImage.Information);
    }

    public void ShowError(string message, string? title = null)
    {
        ShowMessage(message, title, MessageBoxImage.Error);
    }

    public string? BrowseFolder(string? initialPath = null)
    {
        var dialog = new OpenFolderDialog
        {
            Multiselect = false,
            InitialDirectory = Directory.Exists(initialPath) ? initialPath : string.Empty
        };

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public void OpenFolderInExplorer(string folderPath)
    {
        Directory.CreateDirectory(folderPath);
        Process.Start(new ProcessStartInfo
        {
            FileName = folderPath,
            UseShellExecute = true
        });
    }

    private void ShowMessage(string message, string? title, MessageBoxImage icon)
    {
        var options = localization.CurrentLanguage == AppLanguage.Ar
            ? MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading
            : MessageBoxOptions.None;

        MessageBox.Show(
            message,
            title ?? localization.GetString("App.Title", "Mini-Trade"),
            MessageBoxButton.OK,
            icon,
            MessageBoxResult.OK,
            options);
    }
}
