using SmartUniversity.Mobile.Modules.Identity.Services;

namespace SmartUniversity.Mobile;

public partial class AppShell : Shell
{
    private readonly IdentityApiService _identityApi;

    public AppShell(IdentityApiService identityApi)
    {
        InitializeComponent();
        _identityApi = identityApi;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object? sender, EventArgs e)
    {
        Loaded -= OnLoaded;
        var restored = await _identityApi.TryRestoreSessionAsync();
        await GoToAsync(restored ? "//main/home" : "//welcome");
    }
}
