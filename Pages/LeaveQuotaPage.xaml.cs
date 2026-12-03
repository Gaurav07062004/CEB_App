using MyEmploylog.Services;

namespace MyEmploylog.Pages;

public partial class LeaveQuotaPage : ContentPage
{
    const string EmployeeIdKey = "EmployeeId";   // remembered on the device

    readonly AuthService _auth;
    readonly LeaveQuotaService _leaves;
    bool _loading;

    public LeaveQuotaPage(AuthService auth, LeaveQuotaService leaves)
    {
        InitializeComponent();
        _auth = auth;
        _leaves = leaves;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        NameLabel.Text = _auth.CurrentUser?.Name;
        EmailLabel.Text = _auth.CurrentUser?.Email;

        // Use the employee number saved last time, if any
        EmployeeIdEntry.Text = Preferences.Get(EmployeeIdKey, "");
        if (!string.IsNullOrWhiteSpace(EmployeeIdEntry.Text))
            await LoadAsync();
    }

    async void OnLoadClicked(object? sender, EventArgs e) => await LoadAsync();

    async Task LoadAsync()
    {
        var employeeId = EmployeeIdEntry.Text?.Trim() ?? "";
        if (_loading) return;
        if (employeeId.Length == 0)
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
            var records = await _leaves.GetLeaveQuotaAsync(employeeId);
            Preferences.Set(EmployeeIdKey, employeeId);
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
        BindableLayout.SetItemsSource(RecordsList, null);
        await Shell.Current.GoToAsync("//welcome");
    }

    void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
