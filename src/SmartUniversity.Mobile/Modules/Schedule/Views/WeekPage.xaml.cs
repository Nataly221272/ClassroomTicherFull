using SmartUniversity.Mobile.Modules.Schedule.ViewModels;

namespace SmartUniversity.Mobile.Modules.Schedule.Views;

[QueryProperty(nameof(DateText), "date")]
public partial class WeekPage : ContentPage
{
    private readonly WeekViewModel _viewModel;

    public WeekPage()
    {
        InitializeComponent();
        _viewModel = SchedulePages.Resolve<WeekViewModel>();
        BindingContext = _viewModel;
    }

    public string DateText
    {
        set => _viewModel.DateText = Uri.UnescapeDataString(value);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.AttachConnection();
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }

    protected override void OnDisappearing()
    {
        _viewModel.DetachConnection();
        base.OnDisappearing();
    }
}
