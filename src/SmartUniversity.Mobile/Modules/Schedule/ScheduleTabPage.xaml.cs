using SmartUniversity.Mobile.Modules.Schedule.ViewModels;

namespace SmartUniversity.Mobile.Modules.Schedule;

public partial class ScheduleTabPage : ContentPage
{
    private readonly ScheduleHomeViewModel _viewModel;

    public ScheduleTabPage()
    {
        InitializeComponent();
        _viewModel = SchedulePages.Resolve<ScheduleHomeViewModel>();
        BindingContext = _viewModel;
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
