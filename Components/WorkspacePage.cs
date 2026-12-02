using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PromptForge.Services;

namespace PromptForge.Components;

/// <summary>Base for pages that load data for the active workspace and reload when it changes.</summary>
public abstract class WorkspacePage : ComponentBase, IDisposable
{
    [Inject] protected WorkspaceState State { get; set; } = default!;
    [Inject] protected ToastService Toast { get; set; } = default!;
    [Inject] protected IJSRuntime JS { get; set; } = default!;

    private Guid _loadedFor;
    protected Guid WsId => State.Active!.Id;

    protected abstract Task LoadAsync();

    protected override async Task OnInitializedAsync()
    {
        State.OnChange += OnStateChanged;
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        if (State.Active is null) return;
        _loadedFor = State.Active.Id;
        await LoadAsync();
    }

    private void OnStateChanged()
    {
        if (State.Active is null || State.Active.Id == _loadedFor) return;
        _ = InvokeAsync(async () => { await ReloadAsync(); StateHasChanged(); });
    }

    protected async Task CopyAsync(string text, string message)
    {
        await JS.InvokeVoidAsync("pf.copy", text);
        Toast.Show(message);
    }

    protected Task<bool> ConfirmAsync(string message) => JS.InvokeAsync<bool>("confirm", message).AsTask();

    public void Dispose() => State.OnChange -= OnStateChanged;
}
