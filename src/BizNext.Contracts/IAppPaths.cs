namespace BizNext.Contracts;

public interface IAppPaths
{
    string Root { get; }

    string ShellSettingsFile { get; }

    string UsersDirectory { get; }

    string PackagesDirectory { get; }

    string ThemesDirectory { get; }

    string CacheDirectory { get; }

    string LogsDirectory { get; }

    string LegacyQuickScanDirectory { get; }

    string GetUserDirectory(string userKey);

    string GetModuleDirectory(string moduleId);
}