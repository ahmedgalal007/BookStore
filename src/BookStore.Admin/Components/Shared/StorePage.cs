using BookStore.Admin.Api;
using BookStore.Admin.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace BookStore.Admin.Components.Shared;

/// <summary>What the store's pages share: the API, texts, dialogs, and one way to report failures.</summary>
public abstract class StorePage : ComponentBase
{
  [Inject] protected StoreApi Api { get; set; } = null!;
  [Inject] protected IStringLocalizer<SharedResource> L { get; set; } = null!;
  [Inject] protected ISnackbar Snackbar { get; set; } = null!;
  [Inject] protected IDialogService Dialogs { get; set; } = null!;
  [Inject] protected NavigationManager Navigation { get; set; } = null!;
  [CascadingParameter] private Task<AuthenticationState> Authentication { get; set; } = null!;
  [Inject] private IAuthorizationService Authorization { get; set; } = null!;
  [Inject] private ILoggerFactory LoggerFactory { get; set; } = null!;

  /// <summary>True while an action runs. Buttons are disabled then, so nothing is sent twice.</summary>
  protected bool Busy { get; private set; }

  protected async Task<bool> CanAsync(string permission) =>
    (await Authorization.AuthorizeAsync((await Authentication).User, permission)).Succeeded;

  /// <summary>Runs an action that changes something, and tells the user how it went.</summary>
  protected async Task<bool> RunAsync(Func<Task> action, string successText)
  {
    if (Busy) return false;

    Busy = true;
    try
    {
      await action();
      Snackbar.Add(L[successText], Severity.Success);
      return true;
    }
    catch (ApiException ex)
    {
      ShowError(ex);
      return false;
    }
    finally
    {
      Busy = false;
    }
  }

  /// <summary>Loads data, or tells the user that it failed and returns null.</summary>
  protected async Task<T?> LoadAsync<T>(Func<Task<T>> load) where T : class
  {
    try
    {
      return await load();
    }
    catch (ApiException ex)
    {
      ShowError(ex);
      return null;
    }
  }

  protected async Task<TableData<T>> LoadTableAsync<T>(TableState state, Func<int, int, Task<PagedList<T>>> load)
  {
    var page = await LoadAsync(() => load(state.Page + 1, state.PageSize));
    return new TableData<T> { Items = page?.Items ?? [], TotalItems = page?.TotalCount ?? 0 };
  }

  protected async Task<bool> ConfirmAsync(string questionText, string actionText) =>
    await Dialogs.ShowMessageBoxAsync(L["PleaseConfirm"], L[questionText], yesText: L[actionText],
      cancelText: L["Back"]) == true;

  /// <summary>Opens a dialog and returns its result, or the default value when it was closed.</summary>
  protected async Task<TResult?> AskAsync<TDialog, TResult>(string title, DialogParameters<TDialog>? parameters = null,
    DialogOptions? options = null)
    where TDialog : IComponent
  {
    var dialog = await Dialogs.ShowAsync<TDialog>(title, parameters ?? [], options);
    var result = await dialog.Result;
    return result is { Canceled: false, Data: TResult data } ? data : default;
  }

  private void ShowError(ApiException ex)
  {
    LoggerFactory.CreateLogger(GetType()).LogWarning(ex, "An API call failed with {Code}", ex.Code);
    if (ex.Code == ApiException.SignedOut)
    {
      var page = Uri.EscapeDataString("/" + Navigation.ToBaseRelativePath(Navigation.Uri));
      Navigation.NavigateTo($"{StaffSignIn.SignInPath}?returnUrl={page}", forceLoad: true);
      return;
    }

    var text = L[$"Error_{ex.Code}"];
    Snackbar.Add(text.ResourceNotFound ? L[$"Error_{ApiException.InvalidInput}"] : text, Severity.Error);
  }
}
