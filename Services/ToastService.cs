namespace PromptForge.Services;

public record ToastMessage(int Id, string Text, string Tone);

public sealed class ToastService
{
    private int _next;
    public ToastMessage? Current { get; private set; }
    public event Action? OnChange;

    public void Show(string text, string tone = "emerald")
    {
        var msg = new ToastMessage(++_next, text, tone);
        Current = msg;
        OnChange?.Invoke();
        _ = HideLater(msg.Id);
    }

    private async Task HideLater(int id)
    {
        await Task.Delay(2600);
        if (Current?.Id == id) { Current = null; OnChange?.Invoke(); }
    }
}
