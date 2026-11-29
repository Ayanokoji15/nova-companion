using System.Windows;
namespace NovaCompanion;
public partial class MainWindow {
    private int visualRequests;
    private const int VisualSessionLimit=30;
    private DateTimeOffset lastVisualRequest=DateTimeOffset.MinValue;
    private DateTimeOffset visualBlockedUntil=DateTimeOffset.MinValue;
    private string? VisionBudgetError(){
        if(visualBlockedUntil>DateTimeOffset.UtcNow)return "Cota visual atingida. Nova tentativa manual após "+visualBlockedUntil.ToLocalTime().ToString("HH:mm:ss")+".";
        if(visualRequests>=VisualSessionLimit)return "Limite local de 30 análises atingido nesta execução.";
        if(DateTimeOffset.UtcNow-lastVisualRequest<TimeSpan.FromSeconds(15))return "Aguarde 15 segundos entre análises visuais.";
        if(proactiveCancel!=null)return "Uma análise automática está em andamento.";
        return null;
    }
    private void CountVisionRequest(){visualRequests++;lastVisualRequest=DateTimeOffset.UtcNow;UpdateVisionBudget();}
    private void BlockVisionRate(System.Net.Http.HttpResponseMessage res){var delay=res.Headers.RetryAfter?.Delta??(res.Headers.RetryAfter?.Date is DateTimeOffset dt?dt-DateTimeOffset.UtcNow:TimeSpan.FromMinutes(5));visualBlockedUntil=DateTimeOffset.UtcNow+(delay>TimeSpan.Zero?delay:TimeSpan.FromSeconds(60));StopProactive();UpdateVisionBudget();}
    private void UpdateVisionBudget(){if(VisionBudgetLabel!=null)VisionBudgetLabel.Text=visualRequests+"/"+VisualSessionLimit+" análises nesta execução"+(visualBlockedUntil>DateTimeOffset.UtcNow?" • pausa até "+visualBlockedUntil.ToLocalTime().ToString("HH:mm:ss"):"");}
    private void VisionPermissionsChanged(object sender,RoutedEventArgs e){
        if(VisionFree==null||Online==null||VisionChatPermission==null)return;
        if(Online.IsChecked!=true||VisionFree.IsChecked!=true){
            visionCancel?.Cancel();StopProactive();VisionChatPermission.IsChecked=false;
        }
    }
}