using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
namespace NovaCompanion;
public partial class CodeIdeWindow {
    private FrameworkElement BuildChangePreview(string before,string after,bool create){
        var diff=CodeDiffRules.Compare(create?"":before,after);
        var panel=new DockPanel();
        var title=new TextBlock{Text=(create?"Novo arquivo • ":"")+$"+{diff.Added} linhas  −{diff.Removed} linhas"+(diff.Simplified?" • comparação simplificada de bloco grande":""),Margin=new Thickness(8),FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap};
        title.SetResourceReference(TextBlock.ForegroundProperty,"Nova.Fg.Primary");DockPanel.SetDock(title,Dock.Top);panel.Children.Add(title);
        var tab=new TabControl();panel.Children.Add(tab);
        var text=new RichTextBox{IsReadOnly=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new FontFamily("Consolas"),FontSize=12};
        text.SetResourceReference(Control.BackgroundProperty,"Nova.Bg.App");text.SetResourceReference(Control.ForegroundProperty,"Nova.Fg.Primary");
        text.Document.PageWidth=2000;var paragraph=new Paragraph{Margin=new Thickness(4),LineHeight=18};
        var relevant=new HashSet<int>();
        for(int i=0;i<diff.Lines.Count;i++)if(diff.Lines[i].Kind!=' ')for(int j=Math.Max(0,i-3);j<=Math.Min(diff.Lines.Count-1,i+3);j++)relevant.Add(j);
        int skipped=0,shown=0;
        void Gap(){if(skipped==0)return;paragraph.Inlines.Add(new Run($"… {skipped} linhas inalteradas …"));paragraph.Inlines.Add(new LineBreak());skipped=0;}
        for(int i=0;i<diff.Lines.Count;i++){
            if(!relevant.Contains(i)){skipped++;continue;}
            if(shown++>=3000){Gap();paragraph.Inlines.Add(new Run("Visualização limitada a 3000 linhas. Consulte os arquivos integrais nas outras abas."));break;}
            Gap();var line=diff.Lines[i];var run=new Run($"{(line.OldNumber==0?"":line.OldNumber.ToString()),5} {(line.NewNumber==0?"":line.NewNumber.ToString()),5} {line.Kind} {line.Text}");
            if(line.Kind!=' '){run.SetResourceReference(TextElement.BackgroundProperty,line.Kind=='+'?"Nova.Bg.Success":"Nova.Bg.Danger");run.SetResourceReference(TextElement.ForegroundProperty,"Nova.Fg.Primary");}
            paragraph.Inlines.Add(run);paragraph.Inlines.Add(new LineBreak());
        }
        Gap();text.Document.Blocks.Add(paragraph);tab.Items.Add(new TabItem{Header="Alterações",Content=text});
        TextBox Full(string value){var box=new TextBox{Text=value,IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.NoWrap,FontFamily=new FontFamily("Consolas"),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};box.SetResourceReference(Control.BackgroundProperty,"Nova.Bg.App");box.SetResourceReference(Control.ForegroundProperty,"Nova.Fg.Primary");return box;}
        tab.Items.Add(new TabItem{Header="Antes",Content=Full(create?"(arquivo novo)":before)});
        tab.Items.Add(new TabItem{Header="Proposta integral",Content=Full(after)});
        return panel;
    }
    private void RejectProjectProposal(object sender,RoutedEventArgs e){
        if(working||projectProposal==null)return;
        if(MessageBox.Show(HostWindow,"Descartar a proposta pendente? Nenhum arquivo será alterado.","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        ClearProjectProposal();IdeStatus.Text="Proposta descartada. Nenhum arquivo alterado.";UpdateSteps();
    }
}
