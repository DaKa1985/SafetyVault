using System.Windows;
using Microsoft.Win32;

namespace SafetyVault.Wpf.Services
{
    public class DialogService : IDialogService
    {
        public bool Confirm(string message)
        {
            return MessageBox.Show(message, "Bestätigung", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        }

        public void ShowError(string message)
        {
            MessageBox.Show(message, "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public string? ShowOpenFileDialog(string filter)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = filter
            };
            bool? result = openFileDialog.ShowDialog();
            return result == true ? openFileDialog.FileName : null;
        }

        public string? ShowSaveFileDialog(string suggestedFileName)
        {
            var saveFileDialog = new SaveFileDialog
            {
                FileName = suggestedFileName
            };
            bool? result = saveFileDialog.ShowDialog();
            return result == true ? saveFileDialog.FileName : null;
        }
    }
}
