using SmartUniversity.Mobile.Modules.DocumentImport.ViewModels;

namespace SmartUniversity.Mobile.Modules.DocumentImport.Views;

public partial class ImportHistoryPage : ContentPage
{
    private readonly ImportHistoryViewModel _viewModel;

    public ImportHistoryPage()
    {
        InitializeComponent();
        _viewModel = DocumentImportPages.Resolve<ImportHistoryViewModel>();
        BindingContext = _viewModel;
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
