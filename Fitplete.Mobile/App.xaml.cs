namespace Fitplete.Mobile;

public partial class App : Application
{
    private readonly Services.AppActivityService _activity;

    public App(Services.AppActivityService activity)
    {
        _activity = activity;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new MainPage()) { Title = "Fitplete.Mobile" };
        window.Activated += (_, _) => _activity.SetForeground(true);
        window.Resumed += (_, _) => _activity.SetForeground(true);
        window.Stopped += (_, _) => _activity.SetForeground(false);
        window.Destroying += (_, _) => _activity.SetForeground(false);
        return window;
    }
}
