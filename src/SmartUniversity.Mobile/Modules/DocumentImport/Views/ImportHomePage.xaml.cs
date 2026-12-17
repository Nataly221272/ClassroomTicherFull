using SmartUniversity.Mobile.Modules.DocumentImport.ViewModels;

namespace SmartUniversity.Mobile.Modules.DocumentImport.Views;

public partial class ImportHomePage : ContentPage
{
    public ImportHomePage()
    {
        InitializeComponent();
        var viewModel = DocumentImportPages.Resolve<ImportHomeViewModel>();
        viewModel.SelectedTemplate = viewModel.Templates[0];
        BindingContext = viewModel;
    }
}
