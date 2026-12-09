using SafetyVault.Shared.Models;
using SafetyVault.Wpf.Common;
using SafetyVault.Wpf.Services;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text.Json;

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
    }
}
