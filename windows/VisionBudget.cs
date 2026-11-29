using System.Windows;
namespace NovaCompanion;
public partial class MainWindow {
    private int visualRequests;
    private const int VisualSessionLimit=30;
    private DateTimeOffset lastVisualRequest=DateTimeOffset.MinValue;
    private bool visualRateBlocked;
    private string? VisionBudgetError(){
        if(visualRateBlocked)return "Cota visual atingida. Reinicie a Nova somente quando a cota gratuita estiver disponível.";
        if(visualRequests>=VisualSessionLimit)return "Limite local de 30 análises atingido nesta execução.";
        if(DateTimeOffset.UtcNow-lastVisualRequest<TimeSpan.FromSeconds(15))return "Aguarde 15 segundos entre análises visuais.";
        if(proactiveCancel!=null)return "Uma análise automática está em andamento.";
        return null;
    }
    private void CountVisionRequest(){visualRequests++;lastVisualRequest=DateTimeOffset.UtcNow;UpdateVisionBudget();}
    private void BlockVisionRate(){visualRateBlocked=true;StopProactive();UpdateVisionBudget();}
    private void UpdateVisionBudget(){if(VisionBudgetLabel!=null)VisionBudgetLabel.Text=visualRequests+"/"+VisualSessionLimit+" análises nesta execução"+(visualRateBlocked?" • cota bloqueada":"");}
    private void VisionPermissionsChanged(object sender,RoutedEventArgs e){
        if(VisionFree==null||Online==null||VisionChatPermission==null)return;
        if(Online.IsChecked!=true||VisionFree.IsChecked!=true){
            visionCancel?.Cancel();StopProactive();VisionChatPermission.IsChecked=false;
        }
    }
}