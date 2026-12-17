using System.Collections.ObjectModel;
using System.Windows.Input;

namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public sealed class WeekDaySection
{
    public string Title { get; init; } = string.Empty;
    public string DateKey { get; init; } = string.Empty;
    public bool IsEmpty { get; init; }
    public ICommand? OpenDayCommand { get; init; }
    public ObservableCollection<LessonCardItem> Lessons { get; init; } = [];
}
