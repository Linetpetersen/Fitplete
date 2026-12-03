namespace Fitplete.Mobile.Services;

public sealed class AppActivityService
{
    public bool IsForeground { get; private set; }
    public event Action? ReturnedToForeground;

    public void SetForeground(bool foreground)
    {
        bool returned = foreground && !IsForeground;
        IsForeground = foreground;
        if (returned) ReturnedToForeground?.Invoke();
    }
}
