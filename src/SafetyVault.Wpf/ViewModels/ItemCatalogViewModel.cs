using SafetyVault.Shared.Models;
using SafetyVault.Wpf.Common;
using SafetyVault.Wpf.Exceptions;
using SafetyVault.Wpf.Services;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text.Json;

namespace SafetyVault.Wpf.ViewModels
{
    public class ItemCatalogViewModel : ValidatableBase
    {
        private string _newItemName = string.Empty;
        private string _newItemDescription = string.Empty;
        private readonly IItemApiClient _itemApiClient;
        private readonly IDialogService _dialogService;
        private readonly IItemCatalogStore _itemCatalogStore;
        private bool _isBusy;
        public ItemCatalogViewModel(IItemApiClient itemApiClient, IDialogService dialogService, IItemCatalogStore itemCatalogStore)
        {
            _itemApiClient = itemApiClient ?? throw new ArgumentNullException(nameof(itemApiClient));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _itemCatalogStore = itemCatalogStore ?? throw new ArgumentNullException(nameof(itemCatalogStore));
            CreateItemCommand = new AsyncRelayCommand(CreateItemAsync, CanCreateItem);
        }

        public AsyncRelayCommand CreateItemCommand { get; }
        public ReadOnlyObservableCollection<ItemDto> Items => _itemCatalogStore.Items;
        public string NewItemName
        {
            get => _newItemName;
            set
            {
                if (_newItemName == value) return;
                _newItemName = value;
                OnPropertyChanged();
                ValidateNewItemName();
            }
        }
        public string NewItemDescription
        {
            get => _newItemDescription;
            set
            {
                if (_newItemDescription == value) return;
                _newItemDescription = value;
                OnPropertyChanged();
                ValidateNewItemDescription();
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

        private void ValidateNewItemName()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(NewItemName))
            {
                errors.Add("Der Artikelname darf nicht leer sein.");
            }
            else if (NewItemName.Trim().Length > 100)
            {
                errors.Add("Der Artikelname darf nicht länger als 100 Zeichen sein.");
            }
            SetErrors(nameof(NewItemName), errors);
        }
        private void ValidateNewItemDescription()
        {
            var errors = new List<string>();
            if (!string.IsNullOrWhiteSpace(NewItemDescription) && NewItemDescription.Trim().Length > 500)
            {
                errors.Add("Die Artikelbeschreibung darf nicht länger als 500 Zeichen sein.");
            }
            SetErrors(nameof(NewItemDescription), errors);
        }

        private bool CanCreateItem() =>
            !IsBusy && !HasErrors && !string.IsNullOrWhiteSpace(NewItemName);

        private async Task CreateItemAsync()
        {
            if (!CanCreateItem())
            {
                return;
            }
            IsBusy = true;
            try
            {
                var newItemDto = new CreateItemDto
                {
                    Name = NewItemName.Trim(),
                    Description = string.IsNullOrWhiteSpace(NewItemDescription)
                    ? null
                    : NewItemDescription.Trim()
                };
                await _itemApiClient.CreateItemAsync(newItemDto);
                await LoadItemsAsync();
                NewItemName = string.Empty;
                NewItemDescription = string.Empty;
                ClearErrors(nameof(NewItemName));
                ClearErrors(nameof(NewItemDescription));
            }
            catch (ItemAlreadyExistsException)
            {
                _dialogService.ShowError($"Ein Artikel mit dem Namen „{NewItemName.Trim()}“ existiert bereits.");
            }
            catch (HttpRequestException)
            {
                _dialogService.ShowError("Der Artikel konnte nicht angelegt werden, weil der Server nicht erreichbar ist.");
            }
            catch (JsonException)
            {
                _dialogService.ShowError("Der Artikel konnte nicht angelegt werden, weil die Antwort des Servers ungültig war.");
            }
            catch (InvalidOperationException)
            {
                _dialogService.ShowError("Der Artikel konnte nicht angelegt werden, weil der Server keine Daten zurückgegeben hat.");
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task LoadItemsAsync()
        {
            try
            {
                await _itemCatalogStore.LoadAsync();
            }
            catch (HttpRequestException)
            {
                _dialogService.ShowError("Die Artikel konnten nicht geladen werden, weil der Server nicht erreichbar ist.");
            }
            catch (JsonException)
            {
                _dialogService.ShowError("Die Artikel konnten nicht geladen werden, weil die Antwort des Servers ungültig war.");
            }
        }

        public void Clear()
        {
            NewItemName = string.Empty;
            NewItemDescription = string.Empty;
            ClearErrors(nameof(NewItemName));
            ClearErrors(nameof(NewItemDescription));
            _itemCatalogStore.Clear();
        }
    }
}