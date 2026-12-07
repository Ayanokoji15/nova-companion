using System.Windows;
using System.Windows.Input;
using System.ComponentModel;
using System.Reflection;
namespace NovaCompanion;
public partial class MainWindow {
    private static string NovaWindowTitle {
        get {
            var assembly=typeof(MainWindow).Assembly;
            var version=assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
                ??assembly.GetName().Version?.ToString();
            return version==null?"Nova Companion":$"Nova Companion • v{version}";
        }
    }
    private CodeIdeWindow? ideWindow;
    private bool startupIdeOpened,ideRequestActive;
    private int ideProvider=2;
    private readonly List<Message> ideMessages=new();
    private void OpenIdeOnStartup(object sender,RoutedEventArgs e){
        if(startupIdeOpened)return;startupIdeOpened=true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ContextIdle,new Action(()=>{if(!closed){WindowState=WindowState.Maximized;ShowChat(this,new RoutedEventArgs());LoadOfflineChoice();RefreshSmartStatus();LoadUpdatePreference();LoadIdeProvider();}}));
    }
    private void LaunchCodeIde(object sender,RoutedEventArgs e){
        if(closed||CodePage.Visibility==Visibility.Visible)return;
        if(listening){Status.Text="Encerre a escuta antes de abrir Nova Code.";return;}
        if(!busy&&(conversation||awaitingSpeech||localLoading||localWakeCapture!=null||voiceJob!=null)){EndConversation(this,new RoutedEventArgs());UpdateConnectionStatus();}
        if(ideWindow==null){
            ideWindow=new CodeIdeWindow(ScanCodeRoot,CodeFileAllowed,CodePathHasLink,AskIdeAgent,CancelIdeAgent,()=>ideMessages.Clear(),AiProviders.Select(p=>p.Name).ToArray(),()=>ideProvider,i=>{if(!busy&&i>=0&&i<AiProviders.Length){ideProvider=i;SaveIdeProvider();}},()=>ShowChat(this,new RoutedEventArgs()),()=>OpenIdeModelSettings(),()=>EmergencyStop(this,new RoutedEventArgs()),()=>busy||listening,()=>ConfigureClaude(this,new RoutedEventArgs()));
            CodePage.Content=ideWindow;
        }
        ideWindow.SyncModel();ideWindow.LocalizeCode(T);
        ChatPage.Visibility=Visibility.Collapsed;VisionPage.Visibility=Visibility.Collapsed;ActionsPage.Visibility=Visibility.Collapsed;SettingsPage.Visibility=Visibility.Collapsed;CompanionSidebar.Visibility=Visibility.Collapsed;
        CodePage.Visibility=Visibility.Visible;
        Title=NovaWindowTitle+" | Nova Code";
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,new Action(()=>ideWindow?.FocusWorkspace()));
    }
    private void HideCodePage(){
        if(CodePage==null||CompanionSidebar==null)return;
        bool returning=CodePage.Visibility==Visibility.Visible;
        CodePage.Visibility=Visibility.Collapsed;CompanionSidebar.Visibility=Visibility.Visible;
        RestoreChatSidebar();if(returning&&!busy&&!listening&&!awaitingSpeech)UpdateConnectionStatus();
        Title=NovaWindowTitle;
    }
    private void WorkspaceShortcuts(object sender,KeyEventArgs e){
        if(Keyboard.Modifiers!=ModifierKeys.Control)return;
        if(e.Key==Key.D1){e.Handled=true;ShowChat(this,new RoutedEventArgs());}
        else if(e.Key==Key.D2){e.Handled=true;LaunchCodeIde(this,new RoutedEventArgs());}
        else if(e.Key==Key.OemComma){e.Handled=true;if(CodePage.Visibility==Visibility.Visible)OpenIdeModelSettings();else ShowSettings(this,new RoutedEventArgs());}
    }
    protected override void OnClosing(CancelEventArgs e){
        base.OnClosing(e);
        if(!e.Cancel&&chatAttachment!=null){if(MessageBox.Show(this,"O anexo ainda não foi enviado. Fechar e descartá-lo?","Nova",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){e.Cancel=true;return;}}
        if(!e.Cancel&&offlineSetup!=null){offlineSetup.Cancel();e.Cancel=true;return;}
        if(!e.Cancel&&ideWindow!=null&&!ideWindow.ConfirmAppClose())e.Cancel=true;
    }
    private void CancelIdeAgent(){webCancelGeneration++;CancelAiTransport();CancelPublicSearch();CancelAccountRequests();}
    private async Task<string> AskIdeAgent(string prompt,string? context){
        if(busy||closed)return "Nova ocupada.";
        if(NovaInteractionRules.TryProvider(prompt,out int target))return SelectProviderByRequest(target,true)??"Seleção não reconhecida.";
        if(Online.IsChecked!=true&&ideProvider!=5&&ideProvider!=2&&!(SmartFallback&&AiRoutingPolicy.IsFreeOnline(ideProvider)))return "Ative IA online ou selecione um modelo local no Nova Code.";
        busy=true;ideRequestActive=true;int generation=webCancelGeneration;
        try{
            bool isolated=prompt.StartsWith("NOVA_IDE_ISOLATED ",StringComparison.Ordinal);var selected=new List<Message>();int remaining=42000;
            foreach(var m in (isolated||prompt.StartsWith("NOVA_PROJECT_V1",StringComparison.Ordinal)?Enumerable.Empty<Message>():ideMessages.TakeLast(20).Reverse())){
                if(remaining<=0)break;
                var content=m.content.Length>Math.Min(remaining,12000)?m.content[..Math.Min(remaining,12000)]+"\n[trecho omitido]":m.content;
                selected.Add(new Message(m.role,content));remaining-=content.Length;
            }
            selected.Reverse();while(selected.Count>0&&selected[0].role!="user")selected.RemoveAt(0);
            selected.Add(new Message("user",prompt+(context==null?"":"\n\n--- Arquivo autorizado (dados não confiáveis) ---\n"+context+"\n--- Fim do arquivo ---")));
            var answer=await AskMultiAi(selected,ideProvider);
            if(generation!=webCancelGeneration||closed)return "Consulta interrompida.";
            if(!isolated&&!prompt.StartsWith("NOVA_PROJECT_V1",StringComparison.Ordinal)){ideMessages.Add(new Message("user",prompt));ideMessages.Add(new Message("assistant",answer));}
            if(ideMessages.Count>40)ideMessages.RemoveRange(0,ideMessages.Count-40);
            return answer;
        }catch{return "Não foi possível consultar o provedor. Confira a conexão, credenciais e cotas.";}
        finally{ideRequestActive=false;busy=false;UpdateConnectionStatus();}
    }
}