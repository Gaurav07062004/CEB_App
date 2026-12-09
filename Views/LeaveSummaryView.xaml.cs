using MyEmploylog.Services;

namespace MyEmploylog.Views;

/// <summary>Displays a LeaveSummary. Layout: LeaveSummaryView.xaml. Look: AppTheme.xaml.</summary>
public partial class LeaveSummaryView : ContentView
{
    // Card colours, taken in turn from AppTheme.xaml
    static readonly string[] AccentKeys =
        ["LeaveAccent1", "LeaveAccent2", "LeaveAccent3", "LeaveAccent4", "LeaveAccent5", "LeaveAccent6"];

    /// <summary>Raised when the user taps a leave type card.</summary>
    public event EventHandler<LeaveCategory>? CategorySelected;

    /// <summary>The summary currently shown, if any.</summary>
    public LeaveSummary? Current => BindingContext as LeaveSummary;

    void OnCategoryTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is LeaveCategory category)
            CategorySelected?.Invoke(this, category);
    }

    public LeaveSummaryView()
    {
        InitializeComponent();
        IsVisible = false;
    }

    public void Show(LeaveSummary summary)
    {
        var palette = AccentKeys
            .Select(k => Application.Current?.Resources.TryGetValue(k, out var v) == true && v is Color c ? c : null)
            .OfType<Color>()
            .DefaultIfEmpty(Colors.SteelBlue)
            .ToList();

        for (var i = 0; i < summary.Categories.Count; i++)
            summary.Categories[i].Accent = palette[i % palette.Count];

        BindingContext = summary;
        IsVisible = true;
    }

    public void Clear()
    {
        BindingContext = null;
        IsVisible = false;
    }
}
