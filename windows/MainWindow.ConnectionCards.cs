using System.Windows;
using System.Windows.Controls;
using System.Net.Http;
namespace NovaCompanion;
public partial class MainWindow{
    private int accountLoginKind;
    private bool planVerified,routerVerified,localVerified;
    private string routerStateMessage="";
    private void SetAccountProgress(int kind){accountLoginKind=kind;RefreshConnectionCards();}
    private void RefreshConnectionCards(){
        if(!providerReady||EasyPlanState==null||RouterConnectionState==null||closed)return;
        bool plan=PlanAllowed(planProfile),router=AiConfigured(4);
        void State(TextBlock label,string text,bool ok){label.Text=text;label.SetResourceReference(TextBlock.ForegroundProperty,ok?"Nova.Fg.Success":"Nova.Fg.Secondary");}
        State(EasyPlanState,accountLoginKind==13?"◌ Conectando… conclua no navegador":planVerified&&plan?"● Conectado • modelos verificados":plan?"◉ Conta autorizada • verificar conexão\n"+(ChatGptAccountStatus?.Text??""):ChatGptAccountStatus?.Text??"Não conectado",planVerified&&plan&&accountLoginKind==0);
        State(RouterConnectionState,accountLoginKind==4?"◌ Conectando… conclua no navegador":(routerVerified&&router?"● Conectado • chave autorizada":router?"◉ Chave salva • verificar conexão":"○ Não conectado")+(string.IsNullOrWhiteSpace(routerStateMessage)?"":"\n"+routerStateMessage),routerVerified&&router&&accountLoginKind==0);
        EasyPlanButton.Content=accountLoginKind==13?"Conectando…":plan?"✓ Usar ChatGPT":"Entrar com ChatGPT";EasyPlanButton.IsEnabled=accountLoginKind==0;
        AdvancedPlanConnect.Content=plan?"Reconectar ChatGPT":"Conectar ChatGPT";AdvancedPlanConnect.IsEnabled=accountLoginKind==0;
        EasyRouterButton.Content=accountLoginKind==4?"Conectando…":router?"Reconectar OpenRouter":"Conectar OpenRouter";EasyRouterButton.IsEnabled=accountLoginKind==0;
        AdvancedRouterConnect.Content=router?"Reconectar OpenRouter":"Conectar OpenRouter";AdvancedRouterConnect.IsEnabled=accountLoginKind==0;
        EasyPlanTest.IsEnabled=plan&&accountLoginKind==0;EasyPlanDisconnect.IsEnabled=planProfile!=null&&accountLoginKind==0;
        EasyRouterTest.IsEnabled=router&&accountLoginKind==0;EasyRouterDisconnect.IsEnabled=router&&accountLoginKind==0;
        ChatConnectionSummary.Text=AiIndex==5?"Local • "+(localVerified?"modelo detectado":"verifique o modelo"):Online.IsChecked!=true?"Modo offline":AiIndex==13?"ChatGPT • "+(planVerified&&plan?"conectado":plan?"autorizado, não verificado":"não conectado"):AiIndex==2?"Automático • rotas gratuitas":AiProviders[AiIndex].Name+" • "+(AiConfigured(AiIndex)?"configurado":"não configurado");
    }
    private async void TestRouterConnection(object sender,RoutedEventArgs e){
        if(busy||closed||!AiConfigured(4))return;
        busy=true;using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(20));accountOperation=cts;SetAccountProgress(4);
        try{using var req=new HttpRequestMessage(HttpMethod.Get,"https://openrouter.ai/api/v1/key");req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",ReadAiConfig(4).Key);using var result=await AccountJson(req,cts.Token);routerVerified=result.RootElement.TryGetProperty("data",out _);routerStateMessage=routerVerified?"Chave aceita. A disponibilidade dos modelos depende da cota.":"Resposta inesperada do provedor.";}
        catch{routerVerified=false;routerStateMessage="Não foi possível verificar a chave. Confira a internet e reconecte.";}
        finally{accountOperation=null;accountLoginKind=0;busy=false;RefreshConnectionCards();}
    }
    private void DisconnectRouter(object sender,RoutedEventArgs e){
        if(busy||closed||MessageBox.Show(this,"Remover a chave OpenRouter salva neste computador? Revogue a chave no portal OpenRouter para invalidá-la também no serviço.","Nova",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        try{System.IO.File.Delete(ProviderPath(4));providerConfigs.Remove(4);approvedFreeProviders.Remove(4);providerCooldown.Remove(4);routerVerified=false;routerStateMessage="Chave local removida.";if(AiIndex==4)ChatModel.SelectedIndex=2;RefreshAiPanel();RefreshConnectionCards();}catch{routerStateMessage="Não foi possível remover a chave.";RefreshConnectionCards();}
    }
}
