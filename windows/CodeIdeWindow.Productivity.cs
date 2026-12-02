using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Text.RegularExpressions;
namespace NovaCompanion;
public partial class CodeIdeWindow {
    private sealed record StagedChange(OpenFile File,string Before,string After,bool Created);
    private List<StagedChange>? lastStagedBatch;
    private void UndoStagedBatch(object sender,RoutedEventArgs e){
        if(working||lastStagedBatch is not {Count:>0} batch){IdeStatus.Text="Nenhum lote não salvo disponível. Para arquivos salvos, use Reverter arquivo.";return;}
        if(batch.Any(v=>!open.Contains(v.File)||v.File.Editor.Text!=v.After||v.Created&&!v.File.New)){IdeStatus.Text="O lote foi modificado ou uma aba foi fechada. Desfaça manualmente para não perder trabalho.";return;}
        if(MessageBox.Show(HostWindow,"Desfazer as alterações do último lote da IA nas abas? Nenhum arquivo será gravado ou excluído do disco.","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        foreach(var entry in batch){
            if(entry.Created){open.Remove(entry.File);Editors.Items.Remove(entry.File.Tab);}
            else entry.File.Editor.Text=entry.Before;
        }
        lastStagedBatch=null;WelcomePane.Visibility=Editors.Items.Count==0?Visibility.Visible:Visibility.Collapsed;IdeStatus.Text="Lote revertido nas abas. Disco não alterado.";UpdateSteps();
    }
    private async void OpenGitReadTools(object sender,RoutedEventArgs e){
        if(working||root==null){IdeStatus.Text="Abra uma pasta de projeto.";return;}
        var w=new Window{Owner=HostWindow,Title="Git • consultar projeto",Width=480,Height=360,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var p=new StackPanel{Margin=new Thickness(18)};w.Content=p;
        p.Children.Add(new TextBlock{Text="Consultas locais do Git. Não enviam alterações, não fazem commit e não acessam o GitHub.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)});
        string[]? args=null;
        void Choice(string name,string[] command){var button=new Button{Content=name};button.Click+=(_,_)=>{args=command;w.DialogResult=true;};p.Children.Add(button);}
        Choice("Diferenças não preparadas",new[]{"--no-optional-locks","-c","core.fsmonitor=false","-c","core.hooksPath=NUL","diff","--no-ext-diff","--no-textconv","--stat","--"});
        Choice("Diferenças preparadas",new[]{"--no-optional-locks","-c","core.fsmonitor=false","diff","--cached","--no-ext-diff","--no-textconv","--stat","--"});
        Choice("Últimos 15 commits",new[]{"--no-optional-locks","log","-15","--oneline","--no-decorate","--no-show-signature","--"});
        Choice("Branches locais",new[]{"--no-optional-locks","branch","--list","--no-color"});
        if(w.ShowDialog()!=true||args==null)return;
        var exe=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Git","cmd","git.exe");
        if(!System.IO.File.Exists(exe)){Log("Git não encontrado. Instale Git for Windows pelo site oficial.");return;}
        await RunCommand(exe,args,false);
    }
    private void OpenLocalCompletion(object sender,RoutedEventArgs e){
        if(working){IdeStatus.Text="Aguarde a operação atual.";return;}
        if(Current is not OpenFile file){IdeStatus.Text="Abra um arquivo para sugestões locais.";return;}
        var editor=file.Editor;int caret=editor.CaretOffset;
        var text=editor.Text;int start=caret;while(start>0&&(char.IsLetterOrDigit(text[start-1])||text[start-1]=='_')&&caret-start<100)start--;
        var prefix=text[start..caret];var candidates=NovaModuleRules.Completions(prefix,text);
        if(candidates.Length==0){IdeStatus.Text="Nenhuma sugestão local. Digite parte de um identificador.";return;}
        var menu=new ContextMenu{PlacementTarget=editor,Placement=PlacementMode.MousePoint};
        foreach(var candidate in candidates){
            var item=new MenuItem{Header=candidate};menu.Items.Add(item);
            item.Click+=(_,_)=>{if(Current!=file||editor.CaretOffset!=caret||editor.Text!=text)return;editor.Document.Replace(start,caret-start,candidate);editor.CaretOffset=start+candidate.Length;editor.Focus();};
        }
        menu.IsOpen=true;IdeStatus.Text="Sugestões locais • nenhuma chamada à IA.";
    }
    private async void PlanCodeTask(object sender,RoutedEventArgs e){
        if(working||assistantBusy()){IdeStatus.Text="Finalize a operação atual antes de planejar.";return;}
        if(string.IsNullOrWhiteSpace(AgentInput.Text)){IdeStatus.Text="Descreva a tarefa para gerar um plano.";AgentInput.Focus();return;}
        var task=AgentInput.Text.Trim();if(task.Length>6000){IdeStatus.Text="Descreva a tarefa em até 6 mil caracteres.";return;}
        if(MessageBox.Show(HostWindow,"Enviar somente o objetivo ao modelo selecionado para criar um plano? Não serão enviados arquivos nem executados comandos nesta etapa.","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        working=true;agentWorking=true;ModelPicker.IsEnabled=false;IdeStatus.Text="Planejando...";
        try{var answer=await ask("NOVA_IDE_ISOLATED Crie um plano de implementação para a tarefa. Separe etapas, arquivos que precisam ser examinados, testes e riscos. Não alegue ter lido o projeto nem executar ações. Objetivo: "+task,null);AgentChat.AppendText("\nPLANO • revise antes de trabalhar no projeto\n"+answer+"\n");lastAnswer=answer;AgentChat.ScrollToEnd();IdeStatus.Text="Plano pronto. Ajuste o objetivo e use Trabalhar no projeto.";}
        catch{IdeStatus.Text="Não foi possível planejar.";}
        finally{working=false;agentWorking=false;ModelPicker.IsEnabled=true;SyncModel();}
    }
    private async void SuggestCodeFragment(object sender,RoutedEventArgs e){
        if(working||assistantBusy()){IdeStatus.Text="Finalize a operação atual antes de sugerir código.";return;}
        if(Current is not OpenFile file){IdeStatus.Text="Abra um arquivo para sugerir código.";return;}
        var editor=file.Editor;int caret=editor.CaretOffset;string original=editor.Text;
        string context=editor.SelectedText;
        if(string.IsNullOrWhiteSpace(context)){int from=Math.Max(0,caret-3500),to=Math.Min(original.Length,caret+1500);context=original[from..caret]+"\n[CURSOR]\n"+original[caret..to];}
        if(context.Length>6000||LooksSensitive(context)){IdeStatus.Text="Seleção grande ou credencial aparente. Selecione um trecho menor sem segredos.";return;}
        if(MessageBox.Show(HostWindow,"Enviar trecho autorizado do editor ao modelo selecionado para sugerir código? A Nova não salvará nem executará a sugestão.","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        working=true;agentWorking=true;ModelPicker.IsEnabled=false;IdeStatus.Text="Gerando sugestão...";
        try{
            var answer=await ask("NOVA_IDE_ISOLATED Sugira um trecho curto de código adequado ao contexto. Retorne somente o código, sem cercas Markdown ou explicações. Não execute nada.",context);
            if(Current!=file||editor.Text!=original||editor.CaretOffset!=caret){IdeStatus.Text="Editor mudou; sugestão não aplicada.";AgentChat.AppendText("\nSUGESTÃO\n"+answer+"\n");return;}
            var w=new Window{Owner=HostWindow,Title="Revisar sugestão de código",Width=760,Height=520,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var p=new DockPanel{Margin=new Thickness(14)};var note=new TextBlock{Text="Revise ou edite a sugestão. Inserir modifica somente a aba na posição original do cursor. Não substitui a seleção nem salva o arquivo.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};DockPanel.SetDock(note,Dock.Top);p.Children.Add(note);
            var insert=new Button{Content="Inserir na aba",IsDefault=true};DockPanel.SetDock(insert,Dock.Bottom);p.Children.Add(insert);
            var preview=new TextBox{Text=answer,AcceptsReturn=true,TextWrapping=TextWrapping.NoWrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new System.Windows.Media.FontFamily("Consolas")};p.Children.Add(preview);w.Content=p;
            insert.Click+=(_,_)=>{if(preview.Text.Length>0&&preview.Text.Length<=12000&&!LooksSensitive(preview.Text)&&!preview.Text.Contains('\0'))w.DialogResult=true;};
            if(w.ShowDialog()==true&&Current==file&&editor.Text==original){editor.Document.Insert(caret,preview.Text);editor.CaretOffset=caret+preview.Text.Length;IdeStatus.Text="Trecho inserido. Revise antes de salvar.";}
        }catch{IdeStatus.Text="Não foi possível gerar a sugestão.";}
        finally{working=false;agentWorking=false;ModelPicker.IsEnabled=true;SyncModel();}
    }
}
