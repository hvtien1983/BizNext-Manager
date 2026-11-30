using System;
using System.IO;
using BizNext.Contracts;

namespace BizNext.Infrastructure;

public sealed class AppPaths : IAppPaths
{
    private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();
    private static readonly char[] InvalidPathChars = Path.GetInvalidPathChars();

    public AppPaths()
        : this(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))
    {
    }

    public AppPaths(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        Root = Path.GetFullPath(Path.Combine(rootDirectory, "BizNext-Manager"));
        LegacyQuickScanDirectory = Path.GetFullPath(Path.Combine(rootDirectory, "QuickScanManager"));
    }

    public string Root { get; }

    public string ShellSettingsFile => Path.Combine(Root, "shell-settings.json");

    public string UsersDirectory => Path.Combine(Root, "users");

    public string PackagesDirectory => Path.Combine(Root, "packages");

    public string ThemesDirectory => Path.Combine(Root, "themes");

    public string CacheDirectory => Path.Combine(Root, "cache");

    public string LogsDirectory => Path.Combine(Root, "logs");

    public string LegacyQuickScanDirectory { get; }

    public string GetUserDirectory(string userKey)
    {
        ValidateSegment(userKey, nameof(userKey));
        return Path.Combine(UsersDirectory, userKey);
    }

    public string GetModuleDirectory(string moduleId)
    {
        ValidateSegment(moduleId, nameof(moduleId));
        return Path.Combine(PackagesDirectory, moduleId);
    }

    private static void ValidateSegment(string segment, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(segment, paramName);

        if (segment == "." || segment == "..")
        {
            throw new ArgumentException("Segment cannot be '.' or '..'.", paramName);
        }

        if (segment.EndsWith('.') || segment.EndsWith(' '))
        {
            throw new ArgumentException("Segment cannot end with '.' or space.", paramName);
        }

        foreach (var c in segment)
        {
            if (Array.IndexOf(InvalidFileNameChars, c) >= 0 || Array.IndexOf(InvalidPathChars, c) >= 0)
            {
                throw new ArgumentException($"Segment contains invalid character '{c}'.", paramName);
            }
        }
    }
}