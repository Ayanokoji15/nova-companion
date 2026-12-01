using System.Windows;
using System.Windows.Controls;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace NovaCompanion;
public partial class MainWindow{
    private string? SelectProviderByRequest(int id,bool code){
        if(id<0||id>=AiProviders.Length)return null;
        if(busy||listening)return "Aguarde a operação atual.";
        if(id!=2&&!AiConfigured(id))return AiProviders[id].Name+" ainda não está configurado. "+(code?"Abra Configurar IA no Nova Code.":"Abra Configurar IA no chat.")+" A IA atual não mudou.";
        if(code){ideProvider=id;SaveIdeProvider();ideWindow?.SyncModel();}
        else{if(id!=2)SmartFallbackEnabled.IsChecked=false;ChatModel.SelectedIndex=id;SaveConnectionPreferences();RefreshAiPanel();}
        return "IA selecionada: "+AiProviders[id].Name+(AiProviders[id].Paid?". Pode gerar cobrança; cada chamada precisa de autorização.":". Nenhuma consulta foi enviada. A disponibilidade será verificada na próxima mensagem."+(id!=2?" Sem troca automática para outro provedor.":""));
    }
    private void OpenIdeModelSettings(){
        if(busy||listening||closed)return;
        var w=ModuleWindow("Nova Code • configurar IA",730,620);var p=ModulePanel(w,"IA do Nova Code","Escolha o modelo de programação sem sair do editor. A seleção é independente do chat. Credenciais salvas são compartilhadas entre os dois ambientes.");
        var model=new ComboBox{ItemsSource=AiProviders.Select(v=>v.Name).ToArray(),SelectedIndex=ideProvider};p.Children.Add(model);
        var status=ModuleNote("");p.Children.Add(status);
        p.Children.Add(ModuleNote("ID do modelo (quando configurável)"));var idBox=new TextBox{MaxLength=160};p.Children.Add(idBox);
        p.Children.Add(ModuleNote("Chave pessoal do provedor"));var keyBox=new PasswordBox{MaxLength=4096};p.Children.Add(keyBox);
        bool Editable(int id)=>id==0||id==1||id==12||CanEditProvider(id);
        void Refresh(){
            var id=model.SelectedIndex;if(id<0)return;var cfg=ReadAiConfig(id);var provider=AiProviders[id];
            idBox.Text=cfg.Model;idBox.IsEnabled=Editable(id)&&(provider.Local||provider.Paid||id==17);
            keyBox.Password=id is 0 or 1 or 12?ApiKey.Password:cfg.Key;keyBox.IsEnabled=Editable(id)&&!provider.Local;
            status.Text=id==2?"Rota automática gratuita.":AiConfigured(id)?"Configuração disponível (não significa conexão verificada).":"Ainda não configurado.";
        }
        model.SelectionChanged+=(_,_)=>Refresh();Refresh();
        ModuleButton(p,"Salvar credencial e usar no Code",()=>{
            int id=model.SelectedIndex;if(id<0||!Editable(id))return;var provider=AiProviders[id];var key=keyBox.Password.Trim();var name=provider.Local||provider.Paid||id==17?idBox.Text.Trim():provider.DefaultModel;
            if(!ValidProviderModel(name)||(!provider.Local&&(key.Length==0||key.Any(char.IsWhiteSpace)))||provider.Local&&IsCloudModel(name)||id==17&&!AiRoutingPolicy.FreeRouterModel(name)){status.Text="Informe modelo e chave válidos.";return;}
            if(!provider.Paid&&!provider.Local&&MessageBox.Show(w,"Confirme que a conta não possui cobrança habilitada. A Nova não consegue verificar isso pela chave.","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            try{
                if(id is 0 or 1 or 12){ApiKey.Password=key;StoreKey(this,new RoutedEventArgs());}
                else{var cfg=new AiConfig(name,provider.Local?"":key);var path=ProviderPath(id);System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);System.IO.File.WriteAllBytes(path+".tmp",ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(cfg),null,DataProtectionScope.CurrentUser));System.IO.File.Move(path+".tmp",path,true);providerConfigs[id]=cfg;approvedFreeProviders.Remove(id);providerCooldown.Remove(id);if(id==4){routerVerified=false;routerStateMessage="Chave atualizada. Verifique a conexão.";}}
                status.Text=SelectProviderByRequest(id,true)??"Não selecionado.";RefreshAiPanel();w.DialogResult=true;
            }catch{status.Text="Não foi possível salvar.";}
        });
        ModuleButton(p,"Usar configuração existente",()=>{int id=model.SelectedIndex;if(id<0)return;status.Text=SelectProviderByRequest(id,true)??"Não selecionado.";if(id==ideProvider&&(id==2||AiConfigured(id)))w.DialogResult=true;});
        ModuleButton(p,"Configurar Claude (catálogo oficial)",()=>{w.Close();ConfigureClaude(this,new RoutedEventArgs());});
        ModuleButton(p,"Configurar API universal",()=>{w.Close();OpenUniversalApi(this,new RoutedEventArgs());});
        ModuleButton(p,"Fechar e voltar ao editor",()=>w.Close());w.ShowDialog();ideWindow?.SyncModel();
    }
}
