using SmartUniversity.Mobile.Modules.Identity.Services;

namespace SmartUniversity.Mobile;

public partial class App : Application
{
    private readonly IdentityApiService _identityApi;

    public App(IdentityApiService identityApi)
    {
        InitializeComponent();
        _identityApi = identityApi;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell(_identityApi));
    }
}
