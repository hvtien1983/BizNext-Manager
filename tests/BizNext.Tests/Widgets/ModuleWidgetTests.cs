using System.IO;
using System.Threading;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure;
using BizNext.Infrastructure.Local;
using BizNext.Infrastructure.Storage;
using BizNext.Modules.Notes;
using BizNext.Modules.Notes.Core;

namespace BizNext.Tests.Widgets;

public sealed class ModuleWidgetTests
{
    private static NotesModule CreateNotesModule()
    {
        var dir = Path.Combine(
            Path.GetTempPath(),
            "BizNext-Tests-Notes",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var storage = new ModuleStorage(new LocalDatabase(Path.Combine(dir, "data.db")));
        var service = new NotesService(storage);
        return new NotesModule(service);
    }

    [Fact]
    public void NotesModuleRegistersModuleOwnedWidget()
    {
        var module = CreateNotesModule();
        var descriptor = Assert.Single(module.WidgetDescriptors);

        Assert.Equal(WidgetOwnerKind.Module, descriptor.Owner);
        Assert.Equal("biznext.module.notes", descriptor.OwnerModuleId);
        Assert.Equal("widget.notes.note", descriptor.Id);
    }

    [Fact]
    public void NotesModuleCreatesWidgetProviderUsingInstanceSettings()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var module = CreateNotesModule();
                var provider = module.CreateWidgetProvider("widget.notes.note");
                Assert.NotNull(provider);

                var instance = new WidgetInstance(
                    "i-1",
                    "widget.notes.note",
                    0,
                    0,
                    new WidgetSize(2, 3),
                    new Dictionary<string, string> { ["noteId"] = "note-123" });
                var widget = provider!.Create(instance);

                Assert.Equal("widget.notes.note", widget.Descriptor.Id);
                Assert.NotNull(widget.View);
            }
            catch (Exception exception)
            {
                error = exception;
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error is not null)
        {
            throw new InvalidOperationException("Module widget test failed.", error);
        }
    }

    [Fact]
    public void UnknownModuleWidgetProviderReturnsNull()
    {
        var module = CreateNotesModule();

        Assert.Null(module.CreateWidgetProvider("widget.unknown"));
    }
}