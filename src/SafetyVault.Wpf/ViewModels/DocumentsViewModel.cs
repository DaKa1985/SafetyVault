using SafetyVault.Shared.Models;
using SafetyVault.Wpf.Common;
using SafetyVault.Wpf.Services;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Input;

namespace SafetyVault.Wpf.ViewModels
{
    public class DocumentsViewModel : NotifyPropertyChangedBase
    {
        private readonly IDialogService _dialogService;
        private readonly IDocumentApiClient _apiClient;
        private DocumentDto? _selectedDocument;
        private bool _isBusy;

        public DocumentsViewModel(IDialogService dialogService, IDocumentApiClient apiClient)
        {
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
            DeleteCommand = new AsyncRelayCommand(DeleteAsync, CanDelete);
            DownloadCommand = new AsyncRelayCommand(DownloadAsync, CanDownload);
            UploadCommand = new AsyncRelayCommand(UploadAsync, () => !IsBusy);
        }

        public ObservableCollection<DocumentDto> Documents { get; } = new();
        public DocumentDto? SelectedDocument
        {
            get => _selectedDocument;
            set
            {
                if (_selectedDocument == value) return;
                _selectedDocument = value;
                OnPropertyChanged();
            }
        }
        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (_isBusy == value) return;
                _isBusy = value;
                OnPropertyChanged();
            }
        }

        public async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var documents = await _apiClient.GetDocumentsAsync();
                Documents.Clear();
                foreach (var document in documents)
                {
                    Documents.Add(document);
                }
            }
            catch (HttpRequestException)
            {
                _dialogService.ShowError("Die Anwendung konnte den Server nicht erreichen. Prüfen Sie, ob die API läuft.");
            }
            catch (JsonException)
            {
                _dialogService.ShowError("Die Antwort des Servers war nicht lesbar.");
            }
            finally
            {
                IsBusy = false;
            }
        }

        public ICommand DeleteCommand { get; }
        public ICommand DownloadCommand { get; }
        public ICommand UploadCommand { get; }

        private bool CanDelete() => SelectedDocument != null && !IsBusy;
        private async Task DeleteAsync()
        {
            var document = SelectedDocument;
            if (document == null) return;

            if (!_dialogService.Confirm($"Möchten Sie das Dokument '{document.FileName}' wirklich löschen?")) return;
            IsBusy = true;
            try
            {
                await _apiClient.DeleteDocumentAsync(document.Id);
                Documents.Remove(document);
            }
            catch (HttpRequestException)
            {
                _dialogService.ShowError("Die Anwendung konnte den Server nicht erreichen. Prüfen Sie, ob die API läuft.");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool CanDownload() =>
            SelectedDocument != null && !IsBusy;

        private async Task DownloadAsync()
        {
            var document = SelectedDocument;
            if (document == null) return;
            var savePath = _dialogService.ShowSaveFileDialog(document.FileName);
            if (string.IsNullOrEmpty(savePath)) return;
            IsBusy = true;
            try
            {
                var fileBytes = await _apiClient.DownloadDocumentAsync(document.Id);
                if (fileBytes != null)
                {
                    await File.WriteAllBytesAsync(savePath, fileBytes);
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = savePath,
                        UseShellExecute = true
                    });
                }
                else
                {
                    _dialogService.ShowError("Das Dokument ist nicht mehr vorhanden.");
                    Documents.Remove(document);
                }
            }
            catch (IOException)
            {
                _dialogService.ShowError("Die Datei konnte nicht gespeichert werden. Ist sie möglicherweise schreibgeschützt oder wird von einer anderen Anwendung verwendet?");
            }
            catch (UnauthorizedAccessException)
            {
                _dialogService.ShowError("Die Datei konnte nicht gespeichert werden. Prüfen Sie die Berechtigungen.");
            }
            catch (HttpRequestException)
            {
                _dialogService.ShowError("Die Anwendung konnte den Server nicht erreichen. Prüfen Sie, ob die API läuft.");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task UploadAsync()
        {
            var filePath = _dialogService.ShowOpenFileDialog("Dokumente(*.pdf; *.jpg; *.jpeg; *.png)|*.pdf;*.jpg;*.jpeg;*.png");
            if (string.IsNullOrEmpty(filePath)) return;
            IsBusy = true;
            try
            {
                await _apiClient.UploadDocumentAsync(filePath);
                await LoadAsync(); // Dokumentenliste nach dem Hochladen aktualisieren
            }
            catch (IOException)
            {
                _dialogService.ShowError("Die Datei konnte nicht gelesen werden. Ist sie möglicherweise schreibgeschützt oder wird von einer anderen Anwendung verwendet?");
            }
            catch (UnauthorizedAccessException)
            {
                _dialogService.ShowError("Die Datei konnte nicht gelesen werden. Prüfen Sie die Berechtigungen.");
            }
            catch (HttpRequestException)
            {
                _dialogService.ShowError("Die Anwendung konnte den Server nicht erreichen. Prüfen Sie, ob die API läuft.");
            }
            catch (InvalidOperationException ex)
            {
                _dialogService.ShowError($"Hochladen nicht möglich: {ex.Message}");
            }
            catch (JsonException)
            {
                _dialogService.ShowError("Die Antwort des Servers war nicht lesbar.");
            }
            finally
            {
                IsBusy = false;
            }
        }

        public void Clear()
        {
            Documents.Clear();
            SelectedDocument = null;
        }
    }
}
