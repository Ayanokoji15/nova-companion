using System.Windows;
using System.Windows.Controls;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private sealed record McpProfile(Guid Id,string Name,string Executable,string Arguments);
    private const string McpRegistryFile="mcp-hub.dpapi";
    private bool hubOpen;
    private void OpenMcpHubCore(){
        if(busy||listening||conversation||localFreeTalk||localLoading||closed||hubOpen)return;
        hubOpen=true;
        try{ShowMcpHubDialog();}finally{hubOpen=false;}
    }
    private void ShowMcpHubDialog(){
        List<McpProfile> profiles;
        try{profiles=ReadAccount<List<McpProfile>>(McpRegistryFile)??new();}catch{profiles=new();}
        var w=new Window{Owner=this,Title="Nova MCP Hub",Width=1020,Height=800,MinWidth=640,MinHeight=520,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground};
        var dock=new DockPanel{Margin=new Thickness(16)};var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);dock.Children.Add(header);
        TextBlock Note(string text)=>new(){Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,5)};
        Button Btn(Panel p,string title,Action action){var b=new Button{Content=title,Padding=new Thickness(9,5,9,5),Margin=new Thickness(0,3,5,3)};b.Click+=(_,_)=>action();p.Children.Add(b);return b;}
        header.Children.Add(new TextBlock{Text="Integrações avançadas • MCP",FontSize=28,FontWeight=FontWeights.SemiBold});
        header.Children.Add(Note("Conecte servidores MCP locais instalados e confiáveis. Nenhum servidor inicia sozinho. Cada chamada de ferramenta exige sua autorização. Servidores de terceiros têm as permissões da sua conta; não são isolados."));
        ReaMcpClient? client=null;CancellationTokenSource? operation=null;bool explaining=false,refresh=false;Guid editing=Guid.Empty;string result="";
        var quick=new WrapPanel();header.Children.Add(quick);Btn(quick,"Nova Analyze • REA",()=>{if(client==null&&operation==null)OpenReaAnalyze(this,new RoutedEventArgs());});
        var setup=new Expander{Header="Servidores locais • configurar",IsExpanded=true};header.Children.Add(setup);var fields=new StackPanel();setup.Content=fields;
        var list=new ComboBox{DisplayMemberPath="Name",Margin=new Thickness(0,4,0,4)};fields.Children.Add(list);
        var name=new TextBox{MaxLength=60};fields.Children.Add(Note("Nome"));fields.Children.Add(name);
        var exe=new TextBox{IsReadOnly=true};fields.Children.Add(Note("Executável local (.exe) — Node.js, Python ou servidor instalado"));fields.Children.Add(exe);
        var configButtons=new WrapPanel();fields.Children.Add(configButtons);
        var args=new TextBox{Text="[]",MaxLength=12000,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=48,MaxHeight=80};fields.Children.Add(Note("Argumentos JSON (lista de textos, sem shell). Não coloque chaves de API aqui."));fields.Children.Add(args);
        var status=Note("Selecione ou cadastre um servidor.");header.Children.Add(status);
        var controls=new WrapPanel();header.Children.Add(controls);
        var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(250)});grid.ColumnDefinitions.Add(new ColumnDefinition());dock.Children.Add(grid);
        var tools=new ListBox{DisplayMemberPath="Name",Margin=new Thickness(0,5,8,0)};grid.Children.Add(tools);
        var right=new Grid();right.RowDefinitions.Add(new RowDefinition{Height=new GridLength(150)});right.RowDefinitions.Add(new RowDefinition{Height=new GridLength(100)});right.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});Grid.SetColumn(right,1);grid.Children.Add(right);
        var schema=new TextBox{IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};right.Children.Add(schema);
        var argInput=new TextBox{Text="{}",AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxLength=32000,Margin=new Thickness(0,4,0,4)};Grid.SetRow(argInput,1);right.Children.Add(argInput);
        var output=new TextBox{IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Grid.SetRow(output,2);right.Children.Add(output);
        // Every subprocess is started only after explicit approval.
        bool ValidExe(string path){try{return IO.Path.IsPathFullyQualified(path)&&!path.StartsWith(@"\\")&&IO.Path.GetExtension(path).Equals(".exe",StringComparison.OrdinalIgnoreCase)&&IO.File.Exists(path)&&!CodePathHasLink(IO.Path.GetDirectoryName(path)!)&&(IO.File.GetAttributes(path)&IO.FileAttributes.ReparsePoint)==0&&new IO.DriveInfo(IO.Path.GetPathRoot(path)!).DriveType==IO.DriveType.Fixed;}catch{return false;}}
        void Load(McpProfile? p){editing=p?.Id??Guid.Empty;name.Text=p?.Name??"";exe.Text=p?.Executable??"";args.Text=p?.Arguments??"[]";}
        void Refresh(Guid id){refresh=true;try{list.ItemsSource=profiles.ToArray();list.SelectedItem=profiles.FirstOrDefault(p=>p.Id==id);Load(list.SelectedItem as McpProfile);}finally{refresh=false;}}
        list.SelectionChanged+=(_,_)=>{if(!refresh)Load(list.SelectedItem as McpProfile);};
        Btn(configButtons,"Escolher executável",()=>{var picker=new Microsoft.Win32.OpenFileDialog{Filter="Executável instalado|*.exe",CheckFileExists=true};if(picker.ShowDialog(w)==true&&ValidExe(picker.FileName))exe.Text=picker.FileName;});
        Btn(configButtons,"Novo",()=>{list.SelectedIndex=-1;Load(null);});
        Btn(configButtons,"Salvar",()=>{
            if(!ValidExe(exe.Text)||!McpHubRules.ParseArgs(args.Text,out _)||string.IsNullOrWhiteSpace(name.Text)){status.Text="Informe nome, executável local e argumentos JSON válidos.";return;}
            if(editing==Guid.Empty&&profiles.Count>=20){status.Text="Limite de 20 servidores.";return;}
            var profile=new McpProfile(editing==Guid.Empty?Guid.NewGuid():editing,name.Text.Trim(),exe.Text,args.Text);
            var next=profiles.Where(p=>p.Id!=profile.Id).Append(profile).ToList();
            try{WriteAccount(McpRegistryFile,next);profiles=next;Refresh(profile.Id);status.Text="Servidor salvo. Ainda desconectado.";}catch{status.Text="Não foi possível salvar.";}
        });
        Btn(configButtons,"Excluir",()=>{if(editing==Guid.Empty)return;if(MessageBox.Show(w,"Remover esta configuração local?","MCP Hub",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;try{var next=profiles.Where(p=>p.Id!=editing).ToList();WriteAccount(McpRegistryFile,next);profiles=next;Refresh(Guid.Empty);status.Text="Servidor removido.";}catch{status.Text="Não foi possível remover.";}});
        Refresh(profiles.FirstOrDefault()?.Id??Guid.Empty);
        var connect=new Button{Content="Conectar e descobrir ferramentas",Padding=new Thickness(10,6,10,6),Margin=new Thickness(0,3,5,3)};controls.Children.Add(connect);
        var disconnect=Btn(controls,"Desconectar / cancelar",()=>{if(operation!=null){operation.Cancel();return;}if(explaining){webCancelGeneration++;CancelAiTransport();CancelAccountRequests();return;}client?.Dispose();client=null;tools.ItemsSource=null;schema.Clear();setup.IsEnabled=true;connect.IsEnabled=true;quick.IsEnabled=true;status.Text="Desconectado.";});
        var invoke=new Button{Content="Executar ferramenta",Margin=new Thickness(0,3,5,3),IsEnabled=false};controls.Children.Add(invoke);
        var explain=new Button{Content="Explicar resultado com IA",Margin=new Thickness(0,3,5,3),IsEnabled=false};controls.Children.Add(explain);
        Btn(controls,"Copiar resultado",()=>{if(result.Length>0)try{Clipboard.SetText(result);}catch{status.Text="Falha ao copiar.";}});
        void Sync(){bool pending=operation!=null||explaining;connect.IsEnabled=!pending&&client==null;setup.IsEnabled=!pending&&client==null;quick.IsEnabled=!pending&&client==null;tools.IsEnabled=!pending;invoke.IsEnabled=!pending&&client!=null&&tools.SelectedItem is McpToolInfo;explain.IsEnabled=!pending&&result.Length>0;}
        tools.SelectionChanged+=(_,_)=>{if(tools.SelectedItem is McpToolInfo tool)schema.Text=tool.Name+"\n"+tool.Description+"\n\nParâmetros (JSON Schema):\n"+tool.Schema;else schema.Clear();argInput.Text="{}";Sync();};
        connect.Click+=async (_,_)=>{
            if(operation!=null||client!=null||!ValidExe(exe.Text)||!McpHubRules.ParseArgs(args.Text,out var launchArgs)){status.Text="Configuração inválida.";return;}
            if(MessageBox.Show(w,"Executar este servidor MCP com as permissões da sua conta?\n"+exe.Text+"\n"+args.Text+"\nNão há sandbox. Autorize somente executáveis e argumentos confiáveis.","MCP • autorização",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(60));operation=cts;Sync();status.Text="Iniciando e descobrindo ferramentas...";
            try{client=new ReaMcpClient(exe.Text,launchArgs,IO.Path.GetDirectoryName(exe.Text)!);await client.Initialize(cts.Token);var found=await client.Discover(cts.Token);tools.ItemsSource=found;status.Text=found.Count+" ferramentas encontradas. Revise o esquema e informe os parâmetros.";}
            catch{client?.Dispose();client=null;status.Text=cts.IsCancellationRequested?"Conexão cancelada ou tempo limite.":"Falha ao iniciar ou negociar MCP stdio. Confira a instalação.";}
            finally{operation=null;Sync();}
        };
        invoke.Click+=async (_,_)=>{
            if(operation!=null||client==null||tools.SelectedItem is not McpToolInfo tool||!McpHubRules.ParseObject(argInput.Text,out var input)){status.Text="Selecione uma ferramenta e forneça um objeto JSON válido.";return;}
            if(MessageBox.Show(w,"Executar "+tool.Name+" com estes parâmetros?\n"+input.GetRawText()+"\nO servidor pode acessar dados, modificar arquivos ou realizar ações externas. Confirme apenas se entender os efeitos.","MCP • executar",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(2));operation=cts;result="";output.Clear();Sync();status.Text="Executando ferramenta autorizada...";
            try{result=await client.Invoke(tool.Name,input,cts.Token);output.Text=result;status.Text="Resposta recebida. Revise o resultado e eventuais erros.";}
            catch{client?.Dispose();client=null;tools.ItemsSource=null;status.Text=cts.IsCancellationRequested?"Chamada cancelada; servidor desconectado.":"Falha na chamada; servidor desconectado. Efeitos externos já realizados podem permanecer.";}
            finally{operation=null;Sync();}
        };
        explain.Click+=async (_,_)=>{
            if(operation!=null||explaining||result.Length==0)return;
            var preview=result.Length>16000?result[..16000]+"\n[trecho limitado]":result;
            var review=new Window{Owner=w,Title="Revisar dados antes do envio",Width=700,Height=540,Background=Background,Foreground=Foreground,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var panel=new DockPanel{Margin=new Thickness(12)};var note=Note("Somente este trecho será enviado à IA de programação e alternativas autorizadas. Dados do servidor são não confiáveis. Revise informações privadas.");
            DockPanel.SetDock(note,Dock.Top);panel.Children.Add(note);var ok=new Button{Content="Autorizar envio"};ok.Click+=(_,_)=>review.DialogResult=true;DockPanel.SetDock(ok,Dock.Bottom);panel.Children.Add(ok);panel.Children.Add(new TextBox{Text=preview,IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});review.Content=panel;
            if(review.ShowDialog()!=true)return;
            explaining=true;Sync();status.Text="Consultando IA...";
            try{output.Text=await AskMultiAiForRea(preview)+"\n\n--- Resultado MCP ---\n"+result;status.Text="Explicação recebida.";}
            catch{status.Text="Falha na explicação.";}finally{explaining=false;Sync();}
        };
        w.Closing+=(_,e)=>{if(operation!=null||explaining){e.Cancel=true;operation?.Cancel();if(explaining){webCancelGeneration++;CancelAiTransport();CancelAccountRequests();}status.Text="Cancelando operação; feche novamente após terminar.";}else client?.Dispose();};
        w.Content=dock;w.ShowDialog();
    }
}
