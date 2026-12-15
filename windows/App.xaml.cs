using System.Windows;
namespace NovaCompanion;
public partial class App : Application
{
    internal static readonly string ProductVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(Environment.ProcessPath!).ProductVersion?.Split('+')[0] ?? typeof(App).Assembly.GetName().Version?.ToString() ?? string.Empty;
    internal static readonly string ProductTitle = "NOVA Completo • " + ProductVersion;
    protected override void OnStartup(StartupEventArgs e)
    {
        UiTheme.ApplySaved();
        base.OnStartup(e);
    }
}
