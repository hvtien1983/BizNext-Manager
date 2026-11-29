namespace BizNext.Infrastructure;

public sealed class AppPaths : Contracts.IAppPaths
{
    public AppPaths()
        : this(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))
    {
    }

    public AppPaths(string localAppDataDirectory, string documentsDirectory)
    {
        LocalAppDataDirectory = localAppDataDirectory;
        DocumentsDirectory = documentsDirectory;
    }

    public string LocalAppDataDirectory { get; }

    public string DocumentsDirectory { get; }
}