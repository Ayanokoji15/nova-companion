using System.Windows;
using System.Windows.Controls;
namespace NovaCompanion;
public partial class MainWindow{
    private sealed record MemoryRow(int Index,string Text);
    private void OpenMemoryCenter(){
        if(!companionReady||busy)return;
        var w=ModuleWindow("Nova Memory",720,660);var p=ModulePanel(w,"Minhas lembranças","Estas lembranças são protegidas pelo Windows. Você escolhe o que guardar; quando a memória está ativa, as lembranças relevantes podem acompanhar mensagens ao provedor escolhido. Use prefixos como Projeto TCC: para organizar.");
        var enabled=new CheckBox{Content="Usar lembranças nas respostas",IsChecked=CompanionMemoryEnabled.IsChecked};p.Children.Add(enabled);
        enabled.Checked+=(_,_)=>{CompanionMemoryEnabled.IsChecked=true;SaveCompanion();};enabled.Unchecked+=(_,_)=>{CompanionMemoryEnabled.IsChecked=false;SaveCompanion();};
        p.Children.Add(ModuleNote("Pesquisar lembrança"));var search=new TextBox{MaxLength=250};p.Children.Add(search);
        var list=new ListBox{DisplayMemberPath="Text",Height=210};p.Children.Add(list);
        p.Children.Add(ModuleNote("Nova lembrança ou editar selecionada (até 250 caracteres)"));
        var value=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=70,MaxLength=250};p.Children.Add(value);
        var status=ModuleNote("");p.Children.Add(status);
        void Refresh(){list.ItemsSource=companionFacts.Select((text,index)=>new MemoryRow(index,text)).Where(v=>string.IsNullOrWhiteSpace(search.Text)||v.Text.Contains(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)).ToArray();status.Text=companionFacts.Count+" / 50 lembranças.";}
        search.TextChanged+=(_,_)=>Refresh();list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is MemoryRow row)value.Text=row.Text;};
        var actions=new WrapPanel();p.Children.Add(actions);
        void Save(bool replace){
            var text=value.Text.Trim();if(text.Length==0)return;
            var selected=list.SelectedItem as MemoryRow;if(replace&&(selected==null||selected.Index>=companionFacts.Count))return;
            if(!replace&&companionFacts.Count>=50){status.Text="Limite de 50 lembranças.";return;}
            if(companionFacts.Where((_,i)=>!replace||i!=selected!.Index).Contains(text,StringComparer.OrdinalIgnoreCase)){status.Text="Lembrança duplicada.";return;}
            if(System.Text.RegularExpressions.Regex.IsMatch(text,@"(?i)(api[_ -]?key|senha|password|private key|access[_ -]?token)\s*[:=]")){status.Text="Não armazene credenciais como lembranças.";return;}
            if(replace)companionFacts[selected!.Index]=text;else companionFacts.Add(text);
            SaveCompanion();RefreshCompanionFacts();value.Clear();Refresh();
        }
        ModuleButton(actions,"Adicionar",()=>Save(false));ModuleButton(actions,"Salvar edição",()=>Save(true));
        ModuleButton(actions,"Remover selecionada",()=>{if(list.SelectedItem is not MemoryRow row)return;if(MessageBox.Show(w,"Remover esta lembrança?","Nova Memory",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;companionFacts.RemoveAt(row.Index);SaveCompanion();RefreshCompanionFacts();value.Clear();Refresh();});
        Refresh();w.ShowDialog();
    }
}
