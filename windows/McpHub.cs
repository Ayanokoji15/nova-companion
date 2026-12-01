using System.Windows;
using System.Windows.Controls;
namespace NovaCompanion;
public partial class CodeIdeWindow {
    private void OpenMcpFromIde(object sender,RoutedEventArgs e){if(!working&&!assistantBusy()&&HostWindow is MainWindow main)main.OpenMcpHub(sender,e);}
}
public partial class MainWindow {
    internal void OpenMcpHub(object sender,RoutedEventArgs e){OpenMcpHubCore();}
}
