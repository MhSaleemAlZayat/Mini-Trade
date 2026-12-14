using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using MiniTrade.App.Services;
using MiniTrade.Application.DTOs;
using MiniTrade.Application.Features.Contacts;
using MiniTrade.Domain.Common;

namespace MiniTrade.App.ViewModels;

public enum ContactKind
{
    Store = 0,
    Client = 1
}

public sealed partial class ContactDirectoryViewModel : ObservableObject
{
    private readonly ContactKind _kind;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILocalizationService _localization;
    private readonly IDialogService _dialogs;

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private bool _showDisabled = true;
    [ObservableProperty] private Guid? _editingId;
    [ObservableProperty] private string _nameInput = string.Empty;
    [ObservableProperty] private string _phoneInput = string.Empty;
    [ObservableProperty] private string _addressInput = string.Empty;
    [ObservableProperty] private string _notesInput = string.Empty;
    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private string? _selectedStatementHeader;

    public ContactDirectoryViewModel(
        ContactKind kind,
        IServiceScopeFactory scopeFactory,
        ILocalizationService localization,
        IDialogService dialogs)
    {
        _kind = kind;
        _scopeFactory = scopeFactory;
        _localization = localization;
        _dialogs = dialogs;
    }

    public bool IsCreatingNew => !EditingId.HasValue;
    public ObservableCollection<ContactSummaryDto> Contacts { get; } = [];
    public ObservableCollection<ContactStatementLineDto> StatementLines { get; } = [];

    partial void OnEditingIdChanged(Guid? value) => OnPropertyChanged(nameof(IsCreatingNew));

    [RelayCommand]
    public async Task RefreshAsync()
    {
        StatusMessage = null;
        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = _kind == ContactKind.Store
            ? await scope.ServiceProvider.GetRequiredService<ListStoresHandler>()
                .HandleAsync(new ListStoresQuery(SearchText, IncludeInactive: ShowDisabled), CancellationToken.None)
            : await scope.ServiceProvider.GetRequiredService<ListClientsHandler>()
                .HandleAsync(new ListClientsQuery(SearchText, IncludeInactive: ShowDisabled), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        Contacts.Clear();
        foreach (var contact in result.Value)
        {
            Contacts.Add(contact);
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        StatusMessage = null;
        await using var scope = _scopeFactory.CreateAsyncScope();

        Result<ContactSummaryDto> result;
        if (_kind == ContactKind.Store)
        {
            result = EditingId.HasValue
                ? await scope.ServiceProvider.GetRequiredService<UpdateStoreHandler>()
                    .HandleAsync(new UpdateStoreCommand(EditingId.Value, NameInput, PhoneInput, AddressInput, NotesInput), CancellationToken.None)
                : await scope.ServiceProvider.GetRequiredService<CreateStoreHandler>()
                    .HandleAsync(new CreateStoreCommand(NameInput, PhoneInput, AddressInput, NotesInput), CancellationToken.None);
        }
        else
        {
            result = EditingId.HasValue
                ? await scope.ServiceProvider.GetRequiredService<UpdateClientHandler>()
                    .HandleAsync(new UpdateClientCommand(EditingId.Value, NameInput, PhoneInput, AddressInput, NotesInput), CancellationToken.None)
                : await scope.ServiceProvider.GetRequiredService<CreateClientHandler>()
                    .HandleAsync(new CreateClientCommand(NameInput, PhoneInput, AddressInput, NotesInput), CancellationToken.None);
        }

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        ClearEditor();
        StatusMessage = _localization.GetString("Common.SavedSuccess", "Saved.");
        await RefreshAsync();
    }

    [RelayCommand]
    private void Edit(ContactSummaryDto? contact)
    {
        if (contact is null) return;
        EditingId = contact.Id;
        NameInput = contact.Name;
        PhoneInput = contact.Phone ?? string.Empty;
        AddressInput = contact.Address ?? string.Empty;
        NotesInput = contact.Notes ?? string.Empty;
        StatusMessage = null;
    }

    [RelayCommand]
    private void ClearEditor()
    {
        EditingId = null;
        NameInput = string.Empty;
        PhoneInput = string.Empty;
        AddressInput = string.Empty;
        NotesInput = string.Empty;
    }

    [RelayCommand]
    private async Task ToggleActiveAsync(ContactSummaryDto? contact)
    {
        if (contact is null) return;
        StatusMessage = null;
        await using var scope = _scopeFactory.CreateAsyncScope();

        var result = _kind == ContactKind.Store
            ? await scope.ServiceProvider.GetRequiredService<ArchiveStoreHandler>()
                .HandleAsync(new ArchiveStoreCommand(contact.Id, !contact.IsActive), CancellationToken.None)
            : await scope.ServiceProvider.GetRequiredService<ArchiveClientHandler>()
                .HandleAsync(new ArchiveClientCommand(contact.Id, !contact.IsActive), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        await RefreshAsync();
    }

    [RelayCommand]
    private async Task DeleteAsync(ContactSummaryDto? contact)
    {
        if (contact is null) return;

        var message = string.Format(
            _localization.GetString("Common.ConfirmDeleteMessage", "Are you sure you want to permanently delete '{0}'?"),
            contact.Name);
        var title = _localization.GetString("Common.ConfirmDeleteTitle", "Confirm Deletion");
        if (!_dialogs.Confirm(message, title))
        {
            return;
        }

        StatusMessage = null;
        await using var scope = _scopeFactory.CreateAsyncScope();

        var result = _kind == ContactKind.Store
            ? await scope.ServiceProvider.GetRequiredService<DeleteStoreHandler>()
                .HandleAsync(new DeleteStoreCommand(contact.Id), CancellationToken.None)
            : await scope.ServiceProvider.GetRequiredService<DeleteClientHandler>()
                .HandleAsync(new DeleteClientCommand(contact.Id), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        if (EditingId == contact.Id) ClearEditor();
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task LoadStatementAsync(ContactSummaryDto? contact)
    {
        if (contact is null) return;
        SelectedStatementHeader = $"{contact.Name} ({contact.OutstandingBalance:0.00})";

        await using var scope = _scopeFactory.CreateAsyncScope();
        var result = _kind == ContactKind.Store
            ? await scope.ServiceProvider.GetRequiredService<GetStoreStatementHandler>()
                .HandleAsync(new GetStoreStatementQuery(contact.Id), CancellationToken.None)
            : await scope.ServiceProvider.GetRequiredService<GetClientStatementHandler>()
                .HandleAsync(new GetClientStatementQuery(contact.Id), CancellationToken.None);

        if (result.IsFailure)
        {
            StatusMessage = _localization.TranslateError(result.Error);
            return;
        }

        StatementLines.Clear();
        foreach (var line in result.Value.Lines)
        {
            StatementLines.Add(line);
        }
    }
}

public sealed class ContactsViewModel(
    IServiceScopeFactory scopeFactory,
    ILocalizationService localization,
    IDialogService dialogs) : ObservableObject
{
    public ContactDirectoryViewModel Stores { get; } = new(ContactKind.Store, scopeFactory, localization, dialogs);
    public ContactDirectoryViewModel Clients { get; } = new(ContactKind.Client, scopeFactory, localization, dialogs);

    public async Task InitializeAsync()
    {
        await Stores.RefreshAsync();
        await Clients.RefreshAsync();
    }
}
