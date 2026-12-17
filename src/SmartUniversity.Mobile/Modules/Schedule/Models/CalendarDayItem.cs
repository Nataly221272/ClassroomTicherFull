using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using SmartUniversity.Mobile.Modules.Schedule;

namespace SmartUniversity.Mobile.Modules.Schedule.Models;

public partial class CalendarDayItem : ObservableObject
{
    public DateOnly Date { get; init; }
    public string Weekday { get; init; } = string.Empty;
    public string Number { get; init; } = string.Empty;
    public string DateKey { get; init; } = string.Empty;
    public bool IsToday { get; init; }
    public ICommand? SelectCommand { get; init; }

    [ObservableProperty] private bool isSelected;
    [ObservableProperty] private Color chipBackground = Colors.White;
    [ObservableProperty] private Color chipText = Colors.Black;

    partial void OnIsSelectedChanged(bool value) => ApplyColors();

    public void ApplyColors()
    {
        ChipBackground = IsSelected
            ? ScheduleText.ColorOf("BrandPrimary", Color.FromArgb("#0B3D5C"))
            : ScheduleText.ThemeColor("CardBackground", "CardBackgroundDark", Colors.White);
        ChipText = IsSelected
            ? ScheduleText.ColorOf("White", Colors.White)
            : IsToday
                ? ScheduleText.ColorOf("BrandAccent", Color.FromArgb("#1F7A8C"))
                : ScheduleText.ThemeColor("TextPrimary", "TextPrimaryDark", Colors.Black);
    }
}
