using SmartUniversity.Mobile.Modules.DocumentImport.ViewModels;

namespace SmartUniversity.Mobile.Modules.DocumentImport.Views;

[QueryProperty(nameof(JobIdText), "jobId")]
public partial class ImportConfirmPage : ContentPage
{
    private readonly ImportConfirmViewModel _viewModel;

    public ImportConfirmPage()
    {
        InitializeComponent();
        _viewModel = DocumentImportPages.Resolve<ImportConfirmViewModel>();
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
