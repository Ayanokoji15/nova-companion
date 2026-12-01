using System.Windows;
using System.Windows.Controls;
namespace NovaCompanion;
// Seletor de tema nas Configurações (arquivo novo, sem tocar na lógica compartilhada do MainWindow).
public partial class MainWindow
{
    private bool themeSyncing;
    private void ThemeModeLoaded(object sender,RoutedEventArgs e)
    {
        if(sender is not ComboBox box)return;
        themeSyncing=true;
        try{foreach(ComboBoxItem item in box.Items)if((string?)item.Tag==UiTheme.Mode){box.SelectedItem=item;break;}}
        finally{themeSyncing=false;}
    }
    private void ThemeModeChanged(object sender,SelectionChangedEventArgs e)
    {
        if(themeSyncing||sender is not ComboBox{SelectedItem:ComboBoxItem item})return;
        UiTheme.Apply((string?)item.Tag);
    }
}
