using System.Windows;
using System.Runtime.InteropServices;
using System.Diagnostics;
using Forms=System.Windows.Forms;
namespace NovaCompanion;
public partial class MainWindow {
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint processId);
    private sealed record AppInfo(string Name,string Category);
    private AppInfo? currentApp;
    private DateTimeOffset appSeen;
    private static readonly Dictionary<string,AppInfo> KnownApps=new(StringComparer.OrdinalIgnoreCase){
        ["aces"]=new("War Thunder","Jogo"),["aces64"]=new("War Thunder","Jogo"),
        ["RobloxPlayerBeta"]=new("Roblox","Jogo"),["RobloxStudioBeta"]=new("Roblox Studio","Desenvolvimento"),
        ["Minecraft.Windows"]=new("Minecraft","Jogo"),["cs2"]=new("Counter-Strike 2","Jogo"),
        ["FortniteClient-Win64-Shipping"]=new("Fortnite","Jogo"),["VALORANT-Win64-Shipping"]=new("Valorant","Jogo"),
        ["GTA5"]=new("GTA V","Jogo"),["GTA5_Enhanced"]=new("GTA V Enhanced","Jogo"),
        ["steam"]=new("Steam","Biblioteca de jogos"),["chrome"]=new("Google Chrome","Navegador"),
        ["msedge"]=new("Microsoft Edge","Navegador"),["firefox"]=new("Firefox","Navegador"),
        ["Code"]=new("Visual Studio Code","Desenvolvimento"),["devenv"]=new("Visual Studio","Desenvolvimento"),
        ["bds"]=new("Delphi / RAD Studio","Desenvolvimento"),["notepad"]=new("Bloco de notas","Editor"),
        ["explorer"]=new("Explorador de Arquivos","Windows"),["WINWORD"]=new("Word","Documentos"),
        ["EXCEL"]=new("Excel","Planilhas"),["POWERPNT"]=new("PowerPoint","Apresentações"),
        ["Discord"]=new("Discord","Comunicação"),["obs64"]=new("OBS Studio","Gravação e transmissão")
    };
    private void UpdateAppContext(){
        if(!liveVision||AppDetection.IsChecked!=true||liveDevice==null){ResetAppContext();return;}
        try{
            var hwnd=GetForegroundWindow();if(hwnd==IntPtr.Zero){ResetAppContext();return;}
            GetWindowThreadProcessId(hwnd,out uint pid);
            if(pid==Environment.ProcessId)return;
            if(!string.Equals(Forms.Screen.FromHandle(hwnd).DeviceName,liveDevice,StringComparison.OrdinalIgnoreCase)){ResetAppContext();return;}
            using var process=Process.GetProcessById((int)pid);
            var name=process.ProcessName;
            currentApp=KnownApps.TryGetValue(name,out var known)?known:new AppInfo(name,"Aplicativo não catalogado");
            appSeen=DateTimeOffset.UtcNow;AppContextLabel.Text=currentApp.Name+" • "+currentApp.Category;AppContextSide.Text=AppContextLabel.Text;
        }catch{ResetAppContext();}
    }
    private void ResetAppContext(){currentApp=null;AppContextLabel.Text="Nenhum aplicativo identificado.";AppContextSide.Text="";}
    private void AppDetectionChanged(object sender,RoutedEventArgs e){if(AppContextLabel==null||AppContextSide==null)return;UpdateAppContext();}
    private string GetAppContext(){
        if(!liveVision||AppDetection.IsChecked!=true||currentApp==null||DateTimeOffset.UtcNow-appSeen>TimeSpan.FromSeconds(15))return "";
        // Only the app label/category, never window titles, executable paths or other process data.
        return " Contexto local aproximado (pode ter mudado): "+currentApp.Name+"; categoria: "+currentApp.Category+". Confirme pela captura antes de afirmar.";
    }
    private static bool IsAppQuestion(string text)=>System.Text.RegularExpressions.Regex.IsMatch(text,@"^\s*(?:nova[, ]+)?(?:qual|que)\s+(?:jogo|aplicativo|programa)\s+(?:estou|eu estou|est[aá])\s+(?:usando|jogando|aberto|rodando)\s*[?.!]*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    private string AnswerAppQuestion(){
        UpdateAppContext();
        if(GetAppContext().Length==0)return "Não identifiquei um aplicativo no monitor compartilhado. Ative a identificação local em Nova Vision.";
        return "O último aplicativo identificado no monitor compartilhado foi "+currentApp!.Name+" ("+currentApp.Category+").";
    }
}