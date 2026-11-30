using System.Windows;
using BizNext.Modules.Notes.ViewModels;

namespace BizNext.Modules.Notes.Views;

public partial class NotesView
{
    public NotesView()
    {
        InitializeComponent();
    }

    private void DeleteNote_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not NotesViewModel vm || vm.SelectedNote is null)
            return;
        var note = vm.SelectedNote;
        if (MessageBox.Show($"Xóa vĩnh viễn ghi chú \"{note.Title}\"?", "Xác nhận xóa",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            vm.DeletePermanentlyCommand.Execute(note.Id);
        }
    }

    private void EmptyTrash_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not NotesViewModel vm) return;
        if (MessageBox.Show("Xóa vĩnh viễn tất cả ghi chú trong thùng rác?", "Xác nhận dọn thùng rác",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            vm.EmptyTrashCommand.Execute(null);
        }
    }
}
