using SmartUniversity.Mobile.Modules.Schedule.ViewModels;

namespace SmartUniversity.Mobile.Modules.Schedule.Views;

[QueryProperty(nameof(DateText), "date")]
public partial class LessonCreatePage : ContentPage
{
    private readonly LessonFormViewModel _viewModel;

    public LessonCreatePage()
    {
        InitializeComponent();
        _viewModel = SchedulePages.Resolve<LessonFormViewModel>();
        BindingContext = _viewModel;
    }

    public string DateText
    {
        set => _viewModel.DateText = Uri.UnescapeDataString(value);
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
