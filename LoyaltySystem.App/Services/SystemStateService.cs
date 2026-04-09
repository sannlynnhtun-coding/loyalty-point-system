namespace LoyaltySystem.App.Services;

public class SystemStateService
{
    public string? SelectedSystemId { get; private set; }

    public event Action? OnChange;
    public event Action? OnSystemsChanged;

    public void SetSystemId(string? systemId)
    {
        if (SelectedSystemId != systemId)
        {
            SelectedSystemId = systemId;
            NotifyStateChanged();
        }
    }

    private void NotifyStateChanged() => OnChange?.Invoke();

    public void NotifySystemsChanged() => OnSystemsChanged?.Invoke();
}
