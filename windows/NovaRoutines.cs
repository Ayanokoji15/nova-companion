using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Globalization;
namespace NovaCompanion;
public partial class MainWindow {
    private sealed record NovaReminder(Guid Id,string Title,DateTimeOffset Due,bool Daily){
        public string Label=>Due.ToLocalTime().ToString("dd/MM/yyyy HH:mm")+" • "+Title+(Daily?" • diário":"");
    }
    private readonly List<NovaReminder> novaReminders=new();
    private readonly DispatcherTimer routineTimer=new(){Interval=TimeSpan.FromSeconds(30)};
    private const string RoutineFile="nova-routines.dpapi";
    private bool routinesReady;
    private void InitNovaRoutines(){
        try{novaReminders.AddRange((ReadAccount<List<NovaReminder>>(RoutineFile)??new()).Where(r=>r.Id!=Guid.Empty&&!string.IsNullOrWhiteSpace(r.Title)&&r.Title.Length<=160).Take(30));routinesReady=true;}catch{routinesReady=false;}
        routineTimer.Tick+=(_,_)=>CheckNovaRoutines();routineTimer.Start();
    }
    private void CloseNovaRoutines()=>routineTimer.Stop();
    private bool SaveRoutines(List<NovaReminder> next){
        if(!routinesReady)return false;
        try{WriteAccount(RoutineFile,next);novaReminders.Clear();novaReminders.AddRange(next);return true;}catch{return false;}
    }
    private void CheckNovaRoutines(){
        if(closed||!routinesReady||busy||listening||conversation||localFreeTalk||!IsActive)return;
        var now=DateTimeOffset.Now;var due=novaReminders.Where(r=>r.Due<=now).OrderBy(r=>r.Due).Take(5).ToArray();if(due.Length==0)return;
        var ids=due.Select(r=>r.Id).ToHashSet();var next=novaReminders.Where(r=>!ids.Contains(r.Id)).Concat(due.Where(r=>r.Daily).Select(r=>r with{Due=NovaModuleRules.NextDaily(r.Due,now)})).ToList();
        if(!SaveRoutines(next)){routineTimer.Stop();Status.Text="Lembretes pausados: falha ao salvar.";return;}
        Status.Text="Lembrete: "+due[0].Title;
        MessageBox.Show(this,string.Join("\n",due.Select(r=>"• "+r.Title)),"Nova • lembretes",MessageBoxButton.OK,MessageBoxImage.Information);
    }
    private void OpenRoutineCenter(){
        var w=ModuleWindow("Nova Rotinas",680,590);var p=ModulePanel(w,"Meus lembretes","Lembretes locais protegidos no Windows. A Nova precisa estar aberta; lembretes vencidos aparecem ao reabrir quando não houver atividade de voz ou IA. Não executam ações automaticamente.");
        var list=new ListBox{DisplayMemberPath="Label",Height=160};p.Children.Add(list);
        p.Children.Add(ModuleNote("Lembrete"));var title=new TextBox{MaxLength=160};p.Children.Add(title);
        p.Children.Add(ModuleNote("Data e hora locais (dd/MM/yyyy HH:mm)"));var date=new TextBox{Text=DateTime.Now.AddMinutes(10).ToString("dd/MM/yyyy HH:mm")};p.Children.Add(date);
        var daily=new CheckBox{Content="Repetir diariamente"};p.Children.Add(daily);
        var status=ModuleNote("");p.Children.Add(status);
        void Refresh(){list.ItemsSource=novaReminders.OrderBy(r=>r.Due).ToArray();status.Text=routinesReady?novaReminders.Count+" / 30 lembretes":"Não foi possível ler o arquivo protegido. Nenhuma sobrescrita realizada.";}
        var controls=new WrapPanel();p.Children.Add(controls);
        ModuleButton(controls,"Adicionar",()=>{
            if(!routinesReady||novaReminders.Count>=30){status.Text="Limite ou armazenamento indisponível.";return;}
            if(!DateTime.TryParseExact(date.Text.Trim(),"dd/MM/yyyy HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out var local)||TimeZoneInfo.Local.IsInvalidTime(local)){status.Text="Informe data e horário válidos.";return;}
            var due=new DateTimeOffset(local,TimeZoneInfo.Local.GetUtcOffset(local));if(!NovaModuleRules.ValidReminder(title.Text.Trim(),due,DateTimeOffset.Now)){status.Text="Informe um lembrete e data futura de até um ano.";return;}
            if(SaveRoutines(novaReminders.Append(new NovaReminder(Guid.NewGuid(),title.Text.Trim(),due,daily.IsChecked==true)).ToList())){title.Clear();Refresh();}else status.Text="Não foi possível salvar.";
        });
        ModuleButton(controls,"Excluir selecionado",()=>{if(list.SelectedItem is NovaReminder r&&MessageBox.Show(w,"Excluir este lembrete?","Nova",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes){if(SaveRoutines(novaReminders.Where(v=>v.Id!=r.Id).ToList()))Refresh();else status.Text="Falha ao salvar.";}});Refresh();
        routineTimer.Stop();try{w.ShowDialog();}finally{if(!closed)routineTimer.Start();}
    }
}
