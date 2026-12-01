using System.Windows;
using System.Windows.Controls;
namespace NovaCompanion;
public partial class MainWindow {
    private void OpenResearchCenter(){
        if(busy||closed)return;
        var w=ModuleWindow("Nova Deep Research",850,680);var p=ModulePanel(w,"Pesquisa aprofundada","Digite até três perguntas ou termos, um por linha. A Nova reúne referências públicas de cada consulta, não lê automaticamente as páginas completas. Confira as fontes no navegador.");
        var input=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=100,MaxLength=760};p.Children.Add(input);
        var status=ModuleNote("Pronto");p.Children.Add(status);var actions=new WrapPanel();p.Children.Add(actions);
        var output=new TextBox{Height=300,IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};p.Children.Add(output);
        bool running=false,stopped=false;int generation=0;
        var run=new Button{Content="Pesquisar fontes",Margin=new Thickness(0,4,8,4)};actions.Children.Add(run);
        var cancel=ModuleButton(actions,"Cancelar",()=>{stopped=true;CancelPublicSearch();});cancel.IsEnabled=false;
        ModuleButton(actions,"Copiar referências",()=>{if(output.Text.Length>0)try{Clipboard.SetText(output.Text);}catch{}});
        run.Click+=async (_,_)=>{
            if(running||busy||closed)return;var queries=NovaModuleRules.Queries(input.Text);if(queries.Length==0)return;
            if(WebSearch.IsChecked!=true){status.Text="Ative pesquisa externa nas configurações.";return;}
            if(MessageBox.Show(w,"Enviar estes termos a mecanismos de busca e fontes públicas?\n"+string.Join("\n",queries),"Nova Research",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            running=true;busy=true;stopped=false;generation=webCancelGeneration;run.IsEnabled=false;cancel.IsEnabled=true;output.Clear();
            try{for(int i=0;i<queries.Length;i++){if(stopped||closed||generation!=webCancelGeneration||WebSearch.IsChecked!=true)break;status.Text=$"Pesquisa {i+1}/{queries.Length}";var answer=await SearchPublic(queries[i]);if(stopped||closed||generation!=webCancelGeneration)break;output.AppendText("CONSULTA: "+queries[i]+"\n"+answer+"\n\n");}status.Text=stopped||generation!=webCancelGeneration?"Cancelado.":"Consulta concluída. Confira fontes e datas.";}
            catch{status.Text="Falha ao pesquisar; resultados anteriores preservados.";}
            finally{running=false;busy=false;run.IsEnabled=true;cancel.IsEnabled=false;UpdateConnectionStatus();}
        };
        w.Closing+=(_,e)=>{if(running){e.Cancel=true;stopped=true;CancelPublicSearch();}};w.ShowDialog();
    }
}
