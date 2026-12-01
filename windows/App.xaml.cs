using System.Windows;
namespace NovaCompanion;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        UiTheme.ApplySaved();
        base.OnStartup(e);
    }
}
