using System.Windows;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private bool automationReady,applyingAutomation;
    private static string AutomationPath=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"automation-v0811.json");
    private void LoadAutomationPreferences(){
        bool enabled=false;
        try{if(IO.File.Exists(AutomationPath))enabled=JsonSerializer.Deserialize<bool>(IO.File.ReadAllText(AutomationPath));}catch{}
        automationReady=true;
        applyingAutomation=true;
        try{AutomationMaster.IsChecked=enabled;JarvisPermission.IsChecked=enabled;AllowActions.IsChecked=enabled;jarvisStopped=false;}
        finally{applyingAutomation=false;}
        JarvisState.Text=enabled?"Automação pronta • confirmação por ação":"Automação desativada";
    }
    private void SaveAutomationPreferences(){
        if(!automationReady)return;
        try{IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(AutomationPath)!);NovaPreferenceFile.WriteAllText(AutomationPath,JsonSerializer.Serialize(AutomationMaster.IsChecked==true));}
        catch{Status.Text="Não foi possível salvar automação.";}
    }
    private void AutomationMasterChanged(object sender,RoutedEventArgs e){
        if(!automationReady||applyingAutomation)return;
        applyingAutomation=true;
        try{
            bool enabled=AutomationMaster.IsChecked==true;
            if(enabled&&MessageBox.Show("Manter ações locais supervisionadas habilitadas nas próximas sessões? Ações sobre arquivos, janelas, mouse e teclado continuam exigindo confirmação. Microfone, captura de tela e envio automático de imagens não são iniciados por esta opção.","Nova • automação",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){AutomationMaster.IsChecked=false;enabled=false;}
            if(enabled)jarvisStopped=false;
            JarvisPermission.IsChecked=enabled;AllowActions.IsChecked=enabled;
            if(!enabled)jarvisJob?.Cancel();
            JarvisState.Text=enabled?"Automação pronta • confirmação por ação":"Automação desativada";
            SaveAutomationPreferences();
        }finally{applyingAutomation=false;}
    }
    private void RevokeAutomation(){
        applyingAutomation=true;
        try{AutomationMaster.IsChecked=false;JarvisPermission.IsChecked=false;AllowActions.IsChecked=false;SaveAutomationPreferences();}
        finally{applyingAutomation=false;}
    }
}