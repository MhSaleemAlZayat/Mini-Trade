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
    bool Confirm(string message, string? title = null);
    string? BrowseFolder(string? initialPath = null);
    string? SaveFile(string defaultFileName, string filter, string? initialDirectory = null);
    string? OpenFile(string filter, string? initialDirectory = null);
    void OpenFolderInExplorer(string folderPath);
    void OpenFileInShell(string filePath);
}

public sealed class DialogService(ILocalizationService localization) : IDialogService
{
    public void ShowInfo(string message, string? title = null)
    {
        ShowMessage(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void ShowError(string message, string? title = null)
    {
        ShowMessage(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public bool Confirm(string message, string? title = null)
    {
        return ShowMessage(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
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

    public string? SaveFile(string defaultFileName, string filter, string? initialDirectory = null)
    {
        var dialog = new SaveFileDialog
        {
            FileName = defaultFileName,
            Filter = filter,
            InitialDirectory = Directory.Exists(initialDirectory) ? initialDirectory : string.Empty
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? OpenFile(string filter, string? initialDirectory = null)
    {
        var dialog = new OpenFileDialog
        {
            Filter = filter,
            Multiselect = false,
            InitialDirectory = Directory.Exists(initialDirectory) ? initialDirectory : string.Empty
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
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

    public void OpenFileInShell(string filePath)
    {
        if (!File.Exists(filePath)) return;
        Process.Start(new ProcessStartInfo
        {
            FileName = filePath,
            UseShellExecute = true
        });
    }

    private MessageBoxResult ShowMessage(string message, string? title, MessageBoxButton buttons, MessageBoxImage icon)
    {
        var options = localization.CurrentLanguage == AppLanguage.Ar
            ? MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading
            : MessageBoxOptions.None;

        return MessageBox.Show(
            message,
            title ?? localization.GetString("App.Title", "Mini-Trade"),
            buttons,
            icon,
            MessageBoxResult.No,
            options);
    }
}
