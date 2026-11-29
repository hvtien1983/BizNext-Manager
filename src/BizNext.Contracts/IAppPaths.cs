namespace BizNext.Contracts;

public interface IAppPaths
{
    string LocalAppDataDirectory { get; }

    string DocumentsDirectory { get; }
}