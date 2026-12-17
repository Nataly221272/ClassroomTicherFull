using SmartUniversity.Mobile.Modules.DocumentImport.ViewModels;

namespace SmartUniversity.Mobile.Modules.DocumentImport.Views;

[QueryProperty(nameof(JobIdText), "jobId")]
[QueryProperty(nameof(LessonIdText), "lessonId")]
public partial class ImportEditPage : ContentPage
{
    private readonly ImportEditViewModel _viewModel;

    public ImportEditPage()
    {
        InitializeComponent();
        _viewModel = DocumentImportPages.Resolve<ImportEditViewModel>();
        BindingContext = _viewModel;
    }

    public string JobIdText
    {
        set => _viewModel.JobIdText = Uri.UnescapeDataString(value);
    }

    public string LessonIdText
    {
        set => _viewModel.LessonIdText = Uri.UnescapeDataString(value);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.LoadCommand.CanExecute(null))
        {
            await _viewModel.LoadCommand.ExecuteAsync(null);
        }
    }
}
