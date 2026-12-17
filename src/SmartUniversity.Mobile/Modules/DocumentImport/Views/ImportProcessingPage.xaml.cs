using SmartUniversity.Mobile.Modules.DocumentImport.ViewModels;

namespace SmartUniversity.Mobile.Modules.DocumentImport.Views;

[QueryProperty(nameof(JobIdText), "jobId")]
public partial class ImportProcessingPage : ContentPage
{
    private readonly ImportProcessingViewModel _viewModel;

    public ImportProcessingPage()
    {
        InitializeComponent();
        _viewModel = DocumentImportPages.Resolve<ImportProcessingViewModel>();
        BindingContext = _viewModel;
    }

    public string JobIdText
    {
        set => _viewModel.JobIdText = Uri.UnescapeDataString(value);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.StartAsync();
    }

    protected override void OnDisappearing()
    {
        _viewModel.Stop();
        base.OnDisappearing();
    }
}
