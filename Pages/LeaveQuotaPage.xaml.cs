using MyEmploylog.Services;

namespace MyEmploylog.Pages;

public partial class LeaveQuotaPage : ContentPage
{
    const string EmployeeIdKey = "EmployeeId";   // typed-in number, remembered on the device

    readonly AuthService _auth;
    readonly LeaveQuotaService _leaves;
    readonly EmployeeIdService _employeeIds;

    string? _accountEmployeeId;                  // read from the Microsoft account, if any
    bool _lookedUp;
    bool _loading;

    public LeaveQuotaPage(AuthService auth, LeaveQuotaService leaves, EmployeeIdService employeeIds)
    {
        InitializeComponent();
        _auth = auth;
        _leaves = leaves;
        _employeeIds = employeeIds;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        NameLabel.Text = _auth.CurrentUser?.Name;
        EmailLabel.Text = _auth.CurrentUser?.Email;

        // 1. Server identifies the user itself (AppConfig.LeaveServiceScope set)
        if (LeaveQuotaService.UsesSignedInUser)
        {
            ShowNumberBox(false);
            await LoadAsync();
            return;
        }

        // 2. Employee number from the user's Microsoft account (AppConfig.EmployeeIdField)
        if (!_lookedUp)
        {
            ShowNumberBox(false);
            Busy.IsVisible = Busy.IsRunning = true;
            _accountEmployeeId = await _employeeIds.GetEmployeeIdAsync();
            Busy.IsVisible = Busy.IsRunning = false;
            _lookedUp = true;
        }

        if (_accountEmployeeId is not null)
        {
            ShowNumberBox(false);
            await LoadAsync();
            return;
        }

        // 3. Fallback: the user types it (remembered from last time)
        ShowNumberBox(true);
        EmployeeIdEntry.Text = Preferences.Get(EmployeeIdKey, "");
        if (!string.IsNullOrWhiteSpace(EmployeeIdEntry.Text))
            await LoadAsync();
    }

    async void OnLoadClicked(object? sender, EventArgs e) => await LoadAsync();

    async Task LoadAsync()
    {
        if (_loading) return;

        var automatic = LeaveQuotaService.UsesSignedInUser;
        var typed = EmployeeIdEntry.Text?.Trim() ?? "";
        var employeeId = _accountEmployeeId ?? typed;

        if (!automatic && employeeId.Length == 0)
        {
            ShowError("Please enter your employee number.");
            return;
        }

        _loading = true;
        Busy.IsVisible = Busy.IsRunning = true;
        ErrorLabel.IsVisible = false;
        EmptyLabel.IsVisible = false;
        BindableLayout.SetItemsSource(RecordsList, null);

        try
        {
            IReadOnlyList<LeaveRecord> records;
            if (automatic)
            {
                records = await _leaves.GetMyLeaveQuotaAsync();
            }
            else
            {
                records = await _leaves.GetLeaveQuotaAsync(employeeId);
                if (_accountEmployeeId is null)
                    Preferences.Set(EmployeeIdKey, employeeId);
            }
            BindableLayout.SetItemsSource(RecordsList, records);
            EmptyLabel.IsVisible = records.Count == 0;
        }
        catch (LeaveServiceException ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            Busy.IsVisible = Busy.IsRunning = false;
            _loading = false;
        }
    }

    async void OnSignOutClicked(object? sender, EventArgs e)
    {
        await _auth.SignOutAsync();
        _accountEmployeeId = null;               // next user may be someone else
        _lookedUp = false;
        BindableLayout.SetItemsSource(RecordsList, null);
        await Shell.Current.GoToAsync("//welcome");
    }

    // Number box (typed-in) vs Refresh button (number known automatically)
    void ShowNumberBox(bool show)
    {
        EmployeeSection.IsVisible = show;
        RefreshButton.IsVisible = !show;
    }

    void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
