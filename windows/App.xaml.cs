using System.Windows;
namespace NovaCompanion;
public partial class App : Application
{
    internal static readonly string ProductTitle = "NOVA Completo • " + System.Diagnostics.FileVersionInfo.GetVersionInfo(Environment.ProcessPath!).ProductVersion?.Split('+')[0];
    protected override void OnStartup(StartupEventArgs e)
    {
        UiTheme.ApplySaved();
        base.OnStartup(e);
    }
}
