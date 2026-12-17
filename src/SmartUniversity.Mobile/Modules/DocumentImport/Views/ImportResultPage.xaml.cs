using SmartUniversity.Mobile.Modules.DocumentImport.ViewModels;

namespace SmartUniversity.Mobile.Modules.DocumentImport.Views;

[QueryProperty(nameof(JobIdText), "jobId")]
public partial class ImportResultPage : ContentPage
{
    private readonly ImportResultViewModel _viewModel;

    public ImportResultPage()
    {
        InitializeComponent();
        _viewModel = DocumentImportPages.Resolve<ImportResultViewModel>();
        BindingContext = _viewModel;
    }

    public string JobIdText
    {
        set => _viewModel.JobIdText = Uri.UnescapeDataString(value);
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
