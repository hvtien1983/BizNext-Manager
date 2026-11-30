using BizNext.Modules.QuickScan.Services;
using ScanCore.Models;
using ScanCore.Services;
using BizNext.Tests.TestSupport;
using System.IO;

namespace BizNext.Tests.Modules;

public sealed class PdfLibraryFileOperationsTests
{
    [Fact]
    public void PathsEqual_IgnoresCaseAndNormalizes()
    {
        using var temp = new TemporaryDirectory();
        var a = Path.Combine(temp.Path, "A.pdf");
        var b = Path.Combine(temp.Path, "a.pdf");
        File.WriteAllText(a, "x");
        Assert.True(PdfLibraryFileOperations.PathsEqual(a, b));
    }

    [Fact]
    public void MovePdfFile_RenamesFile()
    {
        using var temp = new TemporaryDirectory();
        var src = Path.Combine(temp.Path, "old.pdf");
        var dst = Path.Combine(temp.Path, "new.pdf");
        File.WriteAllText(src, "x");
        PdfLibraryFileOperations.MovePdfFile(src, dst);
        Assert.False(File.Exists(src));
        Assert.True(File.Exists(dst));
    }

    [Fact]
    public void MovePdfFile_HandlesCaseOnlyRename()
    {
        using var temp = new TemporaryDirectory();
        var src = Path.Combine(temp.Path, "File.pdf");
        var dst = Path.Combine(temp.Path, "file.pdf");
        File.WriteAllText(src, "x");
        PdfLibraryFileOperations.MovePdfFile(src, dst);
        Assert.True(File.Exists(dst));
    }

    [Fact]
    public async Task UpdatePdfMetadataPathAsync_UpdatesMatchingEntries()
    {
        using var temp = new TemporaryDirectory();
        var oldPath = Path.Combine(temp.Path, "old.pdf");
        var newPath = Path.Combine(temp.Path, "new.pdf");
        var library = new JsonLibraryService(Path.Combine(temp.Path, "library.json"));
        await library.SaveAsync([new DocumentItem { Name = "old.pdf", FilePath = oldPath, PageCount = 1 }]);
        await PdfLibraryFileOperations.UpdatePdfMetadataPathAsync(library, oldPath, newPath);
        var docs = await library.LoadAsync();
        Assert.Equal("new.pdf", docs[0].Name);
        Assert.Equal(newPath, docs[0].FilePath);
    }

    [Fact]
    public async Task UpdatePdfMetadataPathAsync_NoMatchDoesNotSave()
    {
        using var temp = new TemporaryDirectory();
        var library = new JsonLibraryService(Path.Combine(temp.Path, "library.json"));
        await library.SaveAsync([new DocumentItem { Name = "x.pdf", FilePath = Path.Combine(temp.Path, "x.pdf"), PageCount = 1 }]);
        var before = File.GetLastWriteTimeUtc(Path.Combine(temp.Path, "library.json"));
        await Task.Delay(10);
        await PdfLibraryFileOperations.UpdatePdfMetadataPathAsync(library, Path.Combine(temp.Path, "nope.pdf"), Path.Combine(temp.Path, "other.pdf"));
        var after = File.GetLastWriteTimeUtc(Path.Combine(temp.Path, "library.json"));
        Assert.Equal(before, after);
    }
}
