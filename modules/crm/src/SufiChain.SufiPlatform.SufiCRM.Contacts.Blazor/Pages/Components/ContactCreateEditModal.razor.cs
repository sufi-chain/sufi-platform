using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Maps;
using SufiChain.SufiPlatform.SufiCRM.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Components;

public partial class ContactCreateEditModal : ContactsComponentBase
{
    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    private Guid? _editingId;
    private CreateUpdateContactDto _model = new();
    private readonly ContactEditCloseGuard _close = new();
    private bool _saved;
    private string? _displayNameError;
    private string? _emailError;
    private string? _phoneError;
    private bool _locationPickerOpen;
    private SbGeoPosition? _locationDraft;

    protected bool HasLocation => _model.Latitude.HasValue && _model.Longitude.HasValue;

    protected static class LoadingKeys
    {
        public const string Save = "save";
    }

    /// <summary>
    /// Prepares the modal for creating a new contact.
    /// </summary>
    public virtual void ShowForCreate()
    {
        _editingId = null;
        _model = new CreateUpdateContactDto();
        _displayNameError = null;
        _emailError = null;
        _locationDraft = null;
        _locationPickerOpen = false;
        _saved = false;
        _close.Capture(ContactEditCloseGuard.Snapshot(_model));
    }

    /// <summary>
    /// Prepares the modal for editing an existing contact.
    /// </summary>
    public virtual void ShowForEdit(ContactDto contact)
    {
        _displayNameError = null;
        _emailError = null;
        _editingId = contact.Id;
        _model = new CreateUpdateContactDto
        {
            DisplayName = contact.DisplayName,
            FirstName = contact.FirstName,
            Surname = contact.Surname,
            Email = contact.Email,
            PhoneNumber = contact.PhoneNumber,
            Latitude = contact.Latitude,
            Longitude = contact.Longitude,
            LocationLabel = contact.LocationLabel
        };
        _locationDraft = HasLocation
            ? new SbGeoPosition
            {
                Latitude = contact.Latitude!.Value,
                Longitude = contact.Longitude!.Value,
                Label = contact.LocationLabel
            }
            : null;
        _locationPickerOpen = false;
        _saved = false;
        _close.Capture(ContactEditCloseGuard.Snapshot(_model));
    }

    protected virtual Task OpenLocationPickerAsync()
    {
        if (HasLocation)
        {
            _locationDraft = new SbGeoPosition
            {
                Latitude = _model.Latitude!.Value,
                Longitude = _model.Longitude!.Value,
                Label = _model.LocationLabel
            };
        }
        else
        {
            _locationDraft = null;
        }

        _locationPickerOpen = true;
        return Task.CompletedTask;
    }

    protected virtual Task OnLocationDraftChangedAsync(SbGeoPosition? position)
    {
        _locationDraft = position;
        return Task.CompletedTask;
    }

    protected virtual Task HandleLocationConfirmedAsync(SbGeoPosition position)
    {
        ApplyPosition(position);
        _locationPickerOpen = false;
        return Task.CompletedTask;
    }

    protected virtual Task HandleGeolocatedAsync(SbGeoPosition position)
    {
        if (string.IsNullOrWhiteSpace(position.Label))
        {
            position.Label = L["CurrentLocation"];
        }

        ApplyPosition(position);
        return Task.CompletedTask;
    }

    protected virtual Task HandleGeolocateErrorAsync(SbGeolocationError error)
    {
        return Message.ErrorAsync(string.IsNullOrWhiteSpace(error.Message)
            ? L["GeolocationFailed"]
            : error.Message);
    }

    protected virtual Task ClearLocationAsync()
    {
        _model.Latitude = null;
        _model.Longitude = null;
        _model.LocationLabel = null;
        _locationDraft = null;
        return Task.CompletedTask;
    }

    protected virtual async Task SaveAsync()
    {
        _displayNameError = null;
        _emailError = null;
        _phoneError = null;
        if (!ContactInput.TryNormalize(_model))
        {
            _displayNameError = L["DisplayNameRequired"];
            return;
        }

        if (!ContactInput.IsEmail(_model.Email))
        {
            _emailError = L["InvalidEmail"];
            return;
        }

        if (!ContactInput.IsPhone(_model.PhoneNumber))
        {
            _phoneError = L["InvalidPhone"];
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            try
            {
                if (_editingId.HasValue)
                {
                    await ContactAppService.UpdateAsync(_editingId.Value, _model);
                }
                else
                {
                    await ContactAppService.CreateAsync(_model);
                }
            }
            catch (AbpValidationException ex) when (IsDisplayNameError(ex))
            {
                _displayNameError = ex.ValidationErrors
                    .First(error => error.MemberNames.Contains(nameof(CreateUpdateContactDto.DisplayName)))
                    .ErrorMessage;
                return;
            }

            _saved = true;
            _close.Capture(ContactEditCloseGuard.Snapshot(_model));
            await CloseAsync();
            await Message.SuccessAsync(L["ContactSaved"]);
        }, LoadingKeys.Save);
    }

    private static bool IsDisplayNameError(AbpValidationException exception) =>
        exception.ValidationErrors.Any(error =>
            error.MemberNames.Contains(nameof(CreateUpdateContactDto.DisplayName)));

    protected virtual async Task OnOpenChangedAsync(bool value)
    {
        if (value)
        {
            Open = true;
            await OpenChanged.InvokeAsync(true);
            return;
        }

        if (!await _close.TryCloseAsync(
                ContactEditCloseGuard.Snapshot(_model),
                () => Message.ConfirmAsync(L["DiscardUnsavedChanges"]),
                _saved))
        {
            Open = true;
            await OpenChanged.InvokeAsync(true);
            return;
        }

        await CloseAsync();
    }

    protected virtual async Task CloseAsync()
    {
        if (!await _close.TryCloseAsync(
                ContactEditCloseGuard.Snapshot(_model),
                () => Message.ConfirmAsync(L["DiscardUnsavedChanges"]),
                _saved))
        {
            return;
        }

        Open = false;
        _locationPickerOpen = false;
        _editingId = null;
        _saved = false;
        await OpenChanged.InvokeAsync(Open);
    }

    private void ApplyPosition(SbGeoPosition position)
    {
        _model.Latitude = position.Latitude;
        _model.Longitude = position.Longitude;
        _model.LocationLabel = ContactLocationLabel.FromPick(position.Label, position.Latitude, position.Longitude);
        position.Label = _model.LocationLabel;
        _locationDraft = position;
    }
}
