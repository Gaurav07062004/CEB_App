namespace MyEmploylog;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Pages opened on top of the leave page
        Routing.RegisterRoute(Pages.LeaveDetailsPage.Route, typeof(Pages.LeaveDetailsPage));
    }
}
