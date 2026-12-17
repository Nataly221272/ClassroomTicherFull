using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Modules.Schedule.ViewModels;

public partial class ImportHistoryViewModel : ObservableObject
{
    private readonly ScheduleApiService _api;

    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool showEmpty;

    public ObservableCollection<ImportHistoryItem> Items { get; } = [];

    public ImportHistoryViewModel(ScheduleApiService api) => _api = api;

    [RelayCommand]
    private async Task AppearingAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            ShowEmpty = false;
            var batches = await _api.GetImportHistoryAsync();
            Items.Clear();
            foreach (var batch in batches)
            {
                Items.Add(ImportHistoryItem.From(batch));
            }
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
            Items.Clear();
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось загрузить историю импорта.";
            Items.Clear();
        }
        finally
        {
            IsBusy = false;
            ShowEmpty = ErrorMessage is null && Items.Count == 0;
        }
    }
}
