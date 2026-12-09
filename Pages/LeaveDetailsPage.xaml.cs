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
            var leaves = LeaveDetails.Build(rows);

            if (leaves.Count == 0)
            {
                ShowMessage(EmptyLabel, "No leave taken for this quota yet.");
                return;
            }

            var days = LeaveDetails.TotalDays(leaves);
            CountLabel.Text = leaves.Count == 1 ? "1 leave" : $"{leaves.Count} leaves";
            if (days > 0) CountLabel.Text += $" · {days} {LeaveFields.Unit} in total";
            CountLabel.IsVisible = true;

            BindableLayout.SetItemsSource(LeaveList, leaves);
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

    static void ShowMessage(Label label, string text)
    {
        label.Text = text;
        label.IsVisible = true;
    }

    async void OnBackClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");
}
