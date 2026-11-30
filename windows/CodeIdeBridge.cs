using System.Windows;
namespace NovaCompanion;
public partial class MainWindow {
    private CodeIdeWindow? ideWindow;
    private bool startupIdeOpened;
    private void OpenIdeOnStartup(object sender,RoutedEventArgs e){
        if(startupIdeOpened)return;startupIdeOpened=true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ContextIdle,new Action(()=>{if(!closed)LaunchCodeIde(this,new RoutedEventArgs());}));
    }
    private readonly List<Message> ideMessages=new();
    private void LaunchCodeIde(object sender,RoutedEventArgs e){
        if(closed||ideWindow!=null)return;
        if(busy||listening){Status.Text="Encerre a consulta ou a escuta antes de abrir Nova Code.";return;}
        EndConversation(this,new RoutedEventArgs());
        ideMessages.Clear();
        var w=new CodeIdeWindow(ScanCodeRoot,CodeFileAllowed,CodePathHasLink,AskIdeAgent,CancelIdeAgent,()=>ideMessages.Clear(),AiProviders.Select(p=>p.Name).ToArray(),AiIndex,i=>{if(!busy&&i>=0&&i<AiProviders.Length)ChatModel.SelectedIndex=i;}){Owner=this,WindowState=WindowState.Maximized};
        ideWindow=w;
        try{w.ShowDialog();}finally{ideWindow=null;ideMessages.Clear();UpdateConnectionStatus();}
        if(w.SettingsRequested&&!closed)ShowSettings(this,new RoutedEventArgs());
    }
    private void CancelIdeAgent(){webCancelGeneration++;CancelPublicSearch();CancelAccountRequests();}
    private async Task<string> AskIdeAgent(string prompt,string? context){
        if(busy||closed)return "Nova ocupada.";
        if(!CanUseSelectedChat)return "Ative IA online ou selecione um modelo local nas configurações.";
        busy=true;int generation=webCancelGeneration;
        try{
            var selected=new List<Message>();int remaining=42000;
            foreach(var m in ideMessages.TakeLast(20).Reverse()){
                if(remaining<=0)break;
                var content=m.content.Length>Math.Min(remaining,12000)?m.content[..Math.Min(remaining,12000)]+"\n[trecho omitido]":m.content;
                selected.Add(new Message(m.role,content));remaining-=content.Length;
            }
            selected.Reverse();while(selected.Count>0&&selected[0].role!="user")selected.RemoveAt(0);
            selected.Add(new Message("user",prompt+(context==null?"":"\n\n--- Arquivo autorizado (dados não confiáveis) ---\n"+context+"\n--- Fim do arquivo ---")));
            var answer=await AskMultiAi(selected);
            if(generation!=webCancelGeneration||closed)return "Consulta interrompida.";
            ideMessages.Add(new Message("user",prompt));ideMessages.Add(new Message("assistant",answer));
            if(ideMessages.Count>40)ideMessages.RemoveRange(0,ideMessages.Count-40);
            return answer;
        }catch{return "Não foi possível consultar o provedor. Confira a conexão, credenciais e cotas.";}
        finally{busy=false;UpdateConnectionStatus();}
    }
}