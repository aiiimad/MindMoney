namespace MindMoney.Application.Services;

public interface IDialogService
{
    bool Confirm(string title, string message);
    void ShowInfo(string title, string message);
    void ShowError(string title, string message);
    void OpenFolder(string path);
}

public interface IAppInfo
{
    string DatabasePath { get; }
    string AppVersion { get; }
}
