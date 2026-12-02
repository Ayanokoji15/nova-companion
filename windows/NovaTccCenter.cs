using System.Windows;
using System.Windows.Controls;
namespace NovaCompanion;
public partial class MainWindow{
    private void OpenTccCenter(){
        if(busy||listening||conversation||localFreeTalk)return;
        var w=ModuleWindow("Nova • preparação para apresentação",800,720);
        var p=ModulePanel(w,"Preparar demonstração","Confira a instalação antes da apresentação. Estes indicadores verificam configurações e arquivos locais, não garantem que serviços externos estejam funcionando.");
        var version=typeof(MainWindow).Assembly.GetName().Version?.ToString(3)??"desconhecida";
        var report=ModuleNote("");p.Children.Add(report);
        void Refresh(){
            string Check(bool ready,string label)=> (ready?"✓ Detectado: ":"○ Verificar: ")+label;
            var providers=AiProviders.Select((v,i)=>(v,i)).Where(z=>z.i!=2&&z.i!=5&&AiConfigured(z.i)).Select(z=>z.v.Name).Take(12);
            var neural=System.IO.File.Exists(System.IO.Path.Combine(VoicePack,"piper","piper.exe"))&&System.IO.File.Exists(System.IO.Path.Combine(VoicePack,"pt_BR-faber-medium.onnx"))&&System.IO.File.Exists(System.IO.Path.Combine(VoicePack,"pt_BR-faber-medium.onnx.json"));
            report.Text="Nova Companion "+version+" • versão de demonstração\n"+Check(AiConfigured(AiIndex)||AiIndex==2&&AiRoutingPolicy.Chain(2).Any(id=>id!=5&&AiConfigured(id)),"configuração de IA (não é teste de conexão)")+"\nProvedores configurados: "+string.Join(", ",providers)+"\n"+Check(Memory.IsChecked==true,"salvamento local de histórico")+"\n"+Check(HasLocalRecognition&&HasVoskNativeLibrary(),"pacote Vosk em português (modelo e biblioteca nativa)")+"\n"+Check(neural,"arquivos Piper em português")+"\n"+Check(localVerified,"modelo Ollama detectado nesta sessão")+"\n"+Check(WebSearch.IsChecked==true,"pesquisa pública habilitada")+"\nVisão: solicite captura explicitamente durante a demonstração.";
        }
        Refresh();ModuleButton(p,"Atualizar diagnóstico local",Refresh);
        ModuleButton(p,"Testar voz nas configurações",()=>{w.Close();ShowSettings(this,new RoutedEventArgs());});
        ModuleButton(p,"Abrir Nova Code e criar exemplo",()=>{w.Close();LaunchCodeIde(this,new RoutedEventArgs());ideWindow?.CreateDemoProject(this,new RoutedEventArgs());});
        ModuleButton(p,"Abrir chat",()=>{w.Close();ShowChat(this,new RoutedEventArgs());});
        ModuleButton(p,"Ver privacidade e permissões",()=>{w.Close();OpenGuardian();});
        p.Children.Add(ModuleNote("Roteiro sugerido: 1. Mostre o chat e a troca de IA. 2. Demonstre a voz. 3. Abra o projeto exemplo, prévia HTML, checkpoint e uma alteração revisada. 4. Mostre memória, visão e segurança. Não apresente a IA como conectada se o teste real falhar."));
        w.ShowDialog();
    }
}
