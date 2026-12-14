using MyEmploylog.Services;

namespace MyEmploylog.Pages;

/// <summary>Dates taken for one leave type. Receives "category" and "employeeId" when opened.</summary>
public partial class LeaveDetailsPage : ContentPage, IQueryAttributable
{
    public const string Route = "leavedetails";

    readonly LeaveQuotaService _leaves;
    LeaveCategory? _category;
    string _employeeId = "";
    bool _loaded;
    IReadOnlyList<LeaveTaken> _allLeaves = [];
    List<int> _years = [];
    int _selectedYear;

    public LeaveDetailsPage(LeaveQuotaService leaves)
    {
        InitializeComponent();
        _leaves = leaves;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _category = query.TryGetValue("category", out var c) ? c as LeaveCategory : null;
        _employeeId = query.TryGetValue("employeeId", out var e) ? e as string ?? "" : "";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_category is null || _loaded) return;
        _loaded = true;

        ShowHeader(_category);
        await LoadAsync(_category);
    }

    void ShowHeader(LeaveCategory category)
    {
        Header.Background = new SolidColorBrush(category.Accent);
        TypeLabel.Text = category.Type;
        CodeLabel.Text = category.HasDetails ? category.Subty : "";
        CodeLabel.IsVisible = category.HasDetails;
        AvailableValue.Text = category.BalanceText;
        UsedValue.Text = LeaveSummary.Format(category.Used);
        EntitledValue.Text = LeaveSummary.Format(category.Entitled);
    }

    async Task LoadAsync(LeaveCategory category)
    {
        if (!category.HasDetails)
        {
            ShowMessage(EmptyLabel, "Leave dates aren't available for this quota yet " +
                                    "(no SUBTY linked in Services/LeaveFields.cs).");
            return;
        }
        if (_employeeId.Length == 0)
        {
            ShowMessage(ErrorLabel, "Your employee number is not known, so the dates can't be loaded.");
            return;
        }

        Busy.IsVisible = Busy.IsRunning = true;
        try
        {
            var rows = await _leaves.GetLeavesBySubtyAsync(_employeeId, category.Subty!);
            _allLeaves = LeaveDetails.Build(rows);
            FillYears(_allLeaves);
        }
        catch (LeaveServiceException ex)
        {
            ShowMessage(ErrorLabel, ex.Message);
        }
        finally
        {
            Busy.IsVisible = Busy.IsRunning = false;
        }
    }

    // ---------- Year calendar ----------

    // Years from the first year with leave up to this year (or later if leave is planned),
    // so a new year appears by itself on 1 January. Starts on the current year.
    void FillYears(IReadOnlyList<LeaveTaken> leaves)
    {
        var thisYear = DateTime.Today.Year;
        var leaveYears = leaves.Where(l => l.Start is not null).Select(l => l.Start!.Value.Year).ToList();

        var first = Math.Min(thisYear, leaveYears.DefaultIfEmpty(thisYear).Min());
        var last = Math.Max(thisYear, leaveYears.DefaultIfEmpty(thisYear).Max());
        _years = Enumerable.Range(first, last - first + 1).ToList();

        YearFilter.IsVisible = true;
        SelectYear(thisYear);
    }

    void SelectYear(int year)
    {
        _selectedYear = year;
        YearTitle.Text = year.ToString();
        PrevYearButton.IsEnabled = year > _years.First();
        NextYearButton.IsEnabled = year < _years.Last();
        BuildYearGrid();

        // Only the leaves that start in the selected year
        ShowLeaves(_allLeaves.Where(l => l.Start?.Year == year).ToList());
    }

    void OnPrevYear(object? sender, EventArgs e) => SelectYear(_selectedYear - 1);
    void OnNextYear(object? sender, EventArgs e) => SelectYear(_selectedYear + 1);

    // One tile per year, newest first; selected year highlighted (styles in AppTheme.xaml)
    void BuildYearGrid()
    {
        YearGrid.Children.Clear();
        foreach (var year in Enumerable.Reverse(_years))
        {
            var selected = year == _selectedYear;
            var count = _allLeaves.Count(l => l.Start?.Year == year);

            var tile = new Border { Style = Res<Style>(selected ? "YearChipSelected" : "YearChip") };
            tile.Content = new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    new Label { Text = year.ToString(), Style = Res<Style>(selected ? "YearChipTextSelected" : "YearChipText") },
                    new Label
                    {
                        Text = count == 0 ? "–" : count == 1 ? "1 leave" : $"{count} leaves",
                        Style = Res<Style>(selected ? "YearChipCountSelected" : "YearChipCount"),
                    },
                },
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => SelectYear(year);
            tile.GestureRecognizers.Add(tap);
            YearGrid.Children.Add(tile);
        }
    }

    static T? Res<T>(string key) where T : class =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true ? v as T : null;

    void ShowLeaves(IReadOnlyList<LeaveTaken> leaves)
    {
        var days = LeaveDetails.TotalDays(leaves);
        CountLabel.Text = leaves.Count == 1 ? "1 leave" : $"{leaves.Count} leaves";
        if (days > 0) CountLabel.Text += $" · {days} {LeaveFields.Unit} in total";
        CountLabel.IsVisible = true;

        CountLabel.IsVisible = leaves.Count > 0;

        EmptyLabel.IsVisible = leaves.Count == 0;
        EmptyLabel.Text = $"No leave taken in {_selectedYear}.";
        BindableLayout.SetItemsSource(LeaveList, leaves);
    }

    static void ShowMessage(Label label, string text)
    {
        label.Text = text;
        label.IsVisible = true;
    }

    async void OnBackClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");
}
