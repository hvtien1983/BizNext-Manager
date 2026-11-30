using ScanCore.Models;
using ScanCore.Services;
using System.IO;
using System.Text.Json;

namespace BizNext.Modules.QuickScan.Services;

internal sealed class PdfLibraryFileOperations
{
    public static bool PathsEqual(string left, string right)
    {
        try
        {
            return string.Equals(
                Path.GetFullPath(left),
                Path.GetFullPath(right),
                StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (
            exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    public static void MovePdfFile(string sourcePath, string destinationPath)
    {
        if (!string.Equals(sourcePath, destinationPath, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(sourcePath, destinationPath, StringComparison.Ordinal))
        {
            File.Move(sourcePath, destinationPath);
            return;
        }

        var temporaryPath = Path.Combine(
            Path.GetDirectoryName(sourcePath)!,
            $".{Guid.NewGuid():N}.rename");
        File.Move(sourcePath, temporaryPath);
        try
        {
            File.Move(temporaryPath, destinationPath);
        }
        catch (Exception exception) when (IsLibraryFileOperationError(exception))
        {
            File.Move(temporaryPath, sourcePath);
            throw;
        }
    }

    public static bool IsLibraryFileOperationError(Exception exception) =>
        exception is IOException or
            UnauthorizedAccessException or
            System.Security.SecurityException or
            ArgumentException or
            NotSupportedException or
            InvalidOperationException or
            JsonException;

    public static async Task UpdatePdfMetadataPathAsync(JsonLibraryService metadataService, string oldPath, string newPath)
    {
        var documents = await metadataService.LoadAsync();
        var hasChanges = false;
        var updatedDocuments = documents
            .Select(document =>
            {
                if (!PathsEqual(document.FilePath, oldPath))
                {
                    return document;
                }

                hasChanges = true;
                return document with
                {
                    Name = Path.GetFileName(newPath),
                    FilePath = newPath
                };
            })
            .ToArray();

        if (hasChanges)
        {
            await metadataService.SaveAsync(updatedDocuments);
        }
    }
}
