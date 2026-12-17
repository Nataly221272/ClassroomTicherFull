using SmartUniversity.Mobile.Modules.Schedule.ViewModels;

namespace SmartUniversity.Mobile.Modules.Schedule.Views;

public partial class ImportHistoryPage : ContentPage
{
    private readonly ImportHistoryViewModel _viewModel;

    public ImportHistoryPage()
    {
        InitializeComponent();
        _viewModel = SchedulePages.Resolve<ImportHistoryViewModel>();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.AppearingCommand.CanExecute(null))
        {
            await _viewModel.AppearingCommand.ExecuteAsync(null);
        }
    }
}
