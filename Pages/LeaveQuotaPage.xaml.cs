using MyEmploylog.Services;

namespace MyEmploylog.Pages;

public partial class LeaveQuotaPage : ContentPage
{
    readonly AuthService _auth;
    readonly LeaveQuotaService _leaves;
    readonly EmployeeIdService _employeeIds;

    string? _employeeId;                         // read from the Microsoft account
    bool _loading;

    public LeaveQuotaPage(AuthService auth, LeaveQuotaService leaves, EmployeeIdService employeeIds)
    {
        InitializeComponent();
        _auth = auth;
        _leaves = leaves;
        _employeeIds = employeeIds;
        Summary.CategorySelected += OnCategorySelected;
    }

    // Tap on a leave card: show the dates taken for that quota
    async void OnCategorySelected(object? sender, LeaveCategory category)
    {
        var employeeId = Summary.Current?.EmployeeId ?? _employeeId ?? "";
        await Shell.Current.GoToAsync(LeaveDetailsPage.Route, new Dictionary<string, object>
        {
            ["category"] = category,
            ["employeeId"] = employeeId,
        });
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    async void OnLoadClicked(object? sender, EventArgs e) => await LoadAsync();

    async Task LoadAsync()
    {
        if (_loading) return;
        _loading = true;
        Busy.IsVisible = Busy.IsRunning = true;
        ErrorLabel.IsVisible = false;
        EmptyLabel.IsVisible = false;
        Summary.Clear();

        try
        {
            IReadOnlyList<LeaveRecord> records;

            if (LeaveQuotaService.UsesSignedInUser)
            {
                // Server works out who the user is (AppConfig.LeaveServiceScope)
                records = await _leaves.GetMyLeaveQuotaAsync();
            }
            else
            {
                // Employee number from the user's Microsoft account (AppConfig.EmployeeIdField)
                _employeeId ??= await _employeeIds.GetEmployeeIdAsync();
                if (_employeeId is null)
                {
                    ShowError("Your employee number could not be found in your Microsoft account. " +
                              "Check AppConfig.EmployeeIdField, or contact IT.");
                    return;
                }
                records = await _leaves.GetLeaveQuotaAsync(_employeeId);
            }

            if (records.Count == 0)
                EmptyLabel.IsVisible = true;
            else
                Summary.Show(LeaveSummary.Build(records, _auth.CurrentUser, _employeeId));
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
        _employeeId = null;                      // next user may be someone else
        Summary.Clear();
        await Shell.Current.GoToAsync("//welcome");
    }
  
    async void OnSigninLazerFicheClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new LazerFichePage("https://ceblfweb.ceb.mu/forms"));
    }

    void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
