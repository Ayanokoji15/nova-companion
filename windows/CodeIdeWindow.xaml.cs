using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Diagnostics;
using System.Text;
using System.ComponentModel;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Highlighting;
using IO=System.IO;
namespace NovaCompanion;
public partial class CodeIdeWindow:UserControl {
    private readonly Func<string,(string[] Files,bool Limited)> scan;
    private readonly Func<string,bool> allowed,hasLink;
    private readonly Func<string,string?,Task<string>> ask;
    private readonly Action cancelAi;
    private readonly Action clearAi;
    private readonly Action<int> chooseModel;
    private bool modelReady;
    private string? root;
    private string[] files=Array.Empty<string>();
    private string lastAnswer="";
    private bool working;
    private string? proposalFile,proposalBase;
    private readonly Action showChat,showSettings,emergency,configureClaude;
    private readonly Func<int> readModel;
    private readonly Func<bool> assistantBusy;
    private bool agentWorking;
    private Window HostWindow=>Window.GetWindow(this)??throw new InvalidOperationException("IDE sem janela principal.");
    private void OpenIdeSettings(object sender,RoutedEventArgs e){if(working||assistantBusy()){IdeStatus.Text="Finalize a operação atual antes de configurar a IA.";return;}showSettings();}
    private void OpenClaudeSettings(object sender,RoutedEventArgs e){if(!working&&!assistantBusy())configureClaude();}
    private void EmergencyIde(object sender,RoutedEventArgs e){emergency();IdeStatus.Text="Parada solicitada • permissões de automação revogadas.";}
    private CancellationTokenSource? commandCancel;
    private sealed class OpenFile {
        internal string? BalanceHintCache;
        public required string Relative;
        public required TextEditor Editor;
        public required TabItem Tab;
        public required byte[] Original;
        public required string SavedText;
        public byte[]? Undo;
        public bool New;
        public bool Dirty=>New||Editor.Text!=SavedText;
    }
    private readonly List<OpenFile> open=new();
    private OpenFile? Current=>open.FirstOrDefault(f=>ReferenceEquals(f.Tab,Editors.SelectedItem));
    private void CycleTabs(bool back){
        if(open.Count<2)return;
        int index=open.FindIndex(f=>ReferenceEquals(f.Tab,Editors.SelectedItem));
        int next=((index<0?0:index)+(back?-1:1)+open.Count)%open.Count;
        Editors.SelectedItem=open[next].Tab;IdeStatus.Text="Aba: "+open[next].Relative;
    }
    public CodeIdeWindow(Func<string,(string[] Files,bool Limited)> scanner,Func<string,bool> fileAllowed,Func<string,bool> pathHasLink,Func<string,string?,Task<string>> agent,Action cancel,Action clear,string[] models,Func<int> selected,Action<int> choose,Action chat,Action settings,Action stop,Func<bool> isAssistantBusy,Action claudeSettings){
        scan=scanner;allowed=fileAllowed;hasLink=pathHasLink;ask=agent;cancelAi=cancel;clearAi=clear;chooseModel=choose;readModel=selected;showChat=chat;showSettings=settings;emergency=stop;assistantBusy=isAssistantBusy;configureClaude=claudeSettings;
        InitializeComponent();CodeVersion.Text="CODE • "+App.ProductVersion;ModelPicker.ItemsSource=models;ModelPicker.SelectedIndex=readModel();modelReady=true;AiLabel.Text="IA independente do chat • revisão antes de salvar";
        PreviewKeyDown+=(_,e)=>{
            var mods=Keyboard.Modifiers;
            if(mods==ModifierKeys.Control){
                if(e.Key==Key.S){e.Handled=true;SaveFile(this,new RoutedEventArgs());}
                else if(e.Key==Key.O){e.Handled=true;OpenProject(this,new RoutedEventArgs());}
                else if(e.Key==Key.W){e.Handled=true;CloseFile(this,new RoutedEventArgs());}
                else if(e.Key==Key.Tab){e.Handled=true;CycleTabs(false);}
                else if(e.Key==Key.Space&&Current?.Editor.IsKeyboardFocusWithin==true){e.Handled=true;OpenLocalCompletion(this,new RoutedEventArgs());}
                else if(e.Key==Key.Enter&&AgentInput.IsKeyboardFocusWithin){e.Handled=true;AskProjectAgent(this,new RoutedEventArgs());}
            }else if(mods==(ModifierKeys.Control|ModifierKeys.Shift)&&(e.Key==Key.Tab||e.Key==Key.S||e.Key==Key.F)){
                e.Handled=true;
                if(e.Key==Key.Tab)CycleTabs(true);
                else if(e.Key==Key.S)SaveAllFiles(this,new RoutedEventArgs());
                else FileFilter.Focus();
            }
        };
    }
    private void SelectIdeModel(object sender,SelectionChangedEventArgs e){if(!modelReady||ModelPicker.SelectedIndex<0||agentWorking)return;chooseModel(ModelPicker.SelectedIndex);SyncModel();}
    public void SyncModel(){if(!modelReady||agentWorking)return;modelReady=false;try{ModelPicker.SelectedIndex=readModel();}finally{modelReady=true;}}
    public void FocusWorkspace(){if(!IsVisible)return;if(Current is OpenFile f)f.Editor.Focus();else FileFilter.Focus();}
    private void Log(string text){Output.AppendText("\n"+text);if(Output.Text.Length>64000)Output.Text=Output.Text[^64000..];Output.ScrollToEnd();}
    private string Resolve(string relative,bool existing=true){
        if(root==null||IO.Path.IsPathRooted(relative)||relative.Contains(':'))throw new InvalidOperationException("Caminho inválido.");
        var prefix=IO.Path.TrimEndingDirectorySeparator(IO.Path.GetFullPath(root))+IO.Path.DirectorySeparatorChar;
        var full=IO.Path.GetFullPath(IO.Path.Combine(prefix,relative));
        if(!full.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)||!allowed(full)||hasLink(IO.Path.GetDirectoryName(full)!))throw new InvalidOperationException("Caminho fora do projeto ou bloqueado.");
        foreach(var part in IO.Path.GetRelativePath(prefix,full).Split(IO.Path.DirectorySeparatorChar,IO.Path.AltDirectorySeparatorChar))
            if(part.StartsWith(".")||new[]{"node_modules","bin","obj","dist","build","vendor","secrets","credentials","keys","private"}.Contains(part,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("Pasta excluída.");
        if(existing||IO.File.Exists(full)){if((IO.File.GetAttributes(full)&IO.FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Link bloqueado.");}
        return full;
    }
    private bool DiscardDirty()=>!open.Any(f=>f.Dirty)||MessageBox.Show(HostWindow,"Descartar alterações NÃO salvas?","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Warning)==MessageBoxResult.Yes;
    private async void OpenProject(object sender,RoutedEventArgs e){
        if(working||!DiscardDirty())return;
        var picker=new Microsoft.Win32.OpenFolderDialog{Title="Abra uma pasta específica do projeto"};
        if(picker.ShowDialog(HostWindow)!=true)return;
        try{await OpenProjectRoot(picker.FolderName);}catch(Exception ex){IdeStatus.Text=ex.Message;}
    }
    private async Task OpenProjectRoot(string folder){
        string selected=IO.Path.GetFullPath(folder);
        var drive=new IO.DriveInfo(IO.Path.GetPathRoot(selected)!);
        if(!IO.Directory.Exists(selected)||drive.DriveType!=IO.DriveType.Fixed||IO.Path.TrimEndingDirectorySeparator(selected)==IO.Path.TrimEndingDirectorySeparator(drive.RootDirectory.FullName)||hasLink(selected))throw new InvalidOperationException("Escolha uma pasta local, não a raiz ou um link.");
        root=selected;lastStagedBatch=null;ClearProjectProposal();open.Clear();Editors.Items.Clear();WelcomePane.Visibility=Visibility.Visible;Breadcrumb.Text="Abra um arquivo no explorador";CursorStatus.Text="UTF-8";files=Array.Empty<string>();FileTree.Items.Clear();ClearAgent(this,new RoutedEventArgs());ProjectTitle.Text=IO.Path.GetFileName(IO.Path.TrimEndingDirectorySeparator(root));await Index();
    }
    private void CodeFileDragOver(object sender,DragEventArgs e){
        if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
        e.Effects=working||assistantBusy()?DragDropEffects.None:DragDropEffects.Copy;e.Handled=true;
    }
    private async void CodeFileDrop(object sender,DragEventArgs e){
        if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;e.Handled=true;
        if(working||assistantBusy()){IdeStatus.Text="Finalize a operação atual antes de abrir arquivos.";return;}
        if(e.Data.GetData(DataFormats.FileDrop) is not string[] paths||paths.Length==0)return;
        try{
            if(paths.Length>12)throw new InvalidOperationException("Arraste até 12 arquivos de código ou uma pasta de projeto.");
            if(paths.Length==1&&IO.Directory.Exists(paths[0])){
                if(MessageBox.Show(HostWindow,"Abrir e indexar localmente a pasta selecionada? Nenhum arquivo será enviado à IA.","NOVA Code • projeto",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes||!DiscardDirty())return;
                await OpenProjectRoot(paths[0]);return;
            }
            if(paths.Any(p=>!IO.File.Exists(p)))throw new InvalidOperationException("Arraste somente arquivos locais ou uma pasta por vez.");
            var full=paths.Select(p=>IO.Path.GetFullPath(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            foreach(var p in full){var info=new IO.FileInfo(p);if(new IO.DriveInfo(IO.Path.GetPathRoot(p)!).DriveType!=IO.DriveType.Fixed||hasLink(info.DirectoryName!)||(info.Attributes&IO.FileAttributes.ReparsePoint)!=0||!allowed(p)||info.Length>128000)throw new InvalidOperationException("Arquivo bloqueado, não textual ou maior que 128 KB. Use apenas arquivos de código locais e sem links.");}
            bool Inside(string folder,string file)=>file.StartsWith(IO.Path.TrimEndingDirectorySeparator(folder)+IO.Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
            if(root==null||!full.All(p=>Inside(root,p))){
                var parent=IO.Path.GetDirectoryName(full[0])!;
                if(!full.All(p=>Inside(parent,p)))throw new InvalidOperationException("Abra a pasta comum do projeto primeiro e arraste os arquivos que pertencem a ela.");
                if(MessageBox.Show(HostWindow,"Abrir e indexar a pasta "+parent+"? Os arquivos não serão copiados nem enviados à IA.","NOVA Code • projeto",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes||!DiscardDirty())return;
                await OpenProjectRoot(parent);
            }
            if(root==null)return;
            var relative=full.Select(p=>IO.Path.GetRelativePath(root,p)).ToArray();
            foreach(var file in relative)Resolve(file);
            await Index();
            int loaded=0;
            foreach(var file in relative){try{LoadFile(file);loaded++;}catch(Exception ex){Log(file+": "+ex.Message);}}
            IdeStatus.Text=loaded+" de "+relative.Length+" arquivos abertos no editor. Use Trabalhar no projeto para revisar o contexto.";
        }catch(Exception ex){IdeStatus.Text=ex.Message;}
    }
    private async Task Index(){if(root==null||working)return;working=true;try{var r=root;var result=await Task.Run(()=>scan(r));files=result.Files;PopulateTree();IdeStatus.Text=files.Length+" arquivos"+(result.Limited?" • listagem parcial":"");}catch{IdeStatus.Text="Falha ao listar arquivos.";}finally{working=false;}}
    private async void RefreshFiles(object sender,RoutedEventArgs e)=>await Index();
    private void FilterFiles(object sender,TextChangedEventArgs e){if(FileTree!=null)PopulateTree();}
    private void PopulateTree(){
        FileTree.Items.Clear();var nodes=new Dictionary<string,TreeViewItem>(StringComparer.OrdinalIgnoreCase);
        foreach(string path in files.Where(f=>f.Contains(FileFilter.Text,StringComparison.OrdinalIgnoreCase))){
            var segments=path.Split(IO.Path.DirectorySeparatorChar,IO.Path.AltDirectorySeparatorChar);ItemsControl parent=FileTree;string prefix="";
            for(int i=0;i<segments.Length;i++){prefix+=segments[i];bool leaf=i==segments.Length-1;
                if(!nodes.TryGetValue(prefix,out var node)){node=new TreeViewItem{Header=(leaf?"▧ ":"▸ ")+segments[i],Tag=leaf?path:null,IsExpanded=!leaf&&i==0};parent.Items.Add(node);nodes[prefix]=node;}parent=node;prefix+="\\";}
        }
    }
    private void OpenTreeFile(object sender,MouseButtonEventArgs e){if(working){IdeStatus.Text="Aguarde a operação atual.";return;}if(FileTree.SelectedItem is not TreeViewItem node||node.Tag is not string relative)return;try{LoadFile(relative);}catch(Exception ex){IdeStatus.Text=ex.Message;}}
    private static string Decode(byte[] data){var value=new UTF8Encoding(false,true).GetString(data);if(value.StartsWith('\uFEFF'))value=value[1..];if(value.Contains('\0'))throw new InvalidOperationException("Arquivo não UTF-8 textual.");return value;}
    private static byte[] Encode(OpenFile f,string text){var raw=new UTF8Encoding(false,true).GetBytes(text);return f.Original.AsSpan().StartsWith(new byte[]{239,187,191})?new byte[]{239,187,191}.Concat(raw).ToArray():raw;}
    private void LoadFile(string relative,bool create=false){
        var existing=open.FirstOrDefault(f=>f.Relative.Equals(relative,StringComparison.OrdinalIgnoreCase));if(existing!=null){Editors.SelectedItem=existing.Tab;return;}
        if(open.Count>=12)throw new InvalidOperationException("Feche uma aba antes de abrir outra.");
        var path=Resolve(relative,!create);if(create&&IO.File.Exists(path))throw new InvalidOperationException("Arquivo já existe.");
        if(!create&&new IO.FileInfo(path).Length>128000)throw new InvalidOperationException("Arquivo excede 128 KB.");
        byte[] bytes=create?Array.Empty<byte>():IO.File.ReadAllBytes(path);if(bytes.Length>128000)throw new InvalidOperationException("Arquivo excede 128 KB.");
        string content=Decode(bytes);
        var editor=new TextEditor{Text=content,FontFamily=new FontFamily("Consolas"),FontSize=14,ShowLineNumbers=true,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};editor.SetResourceReference(Control.BackgroundProperty,"Nova.Bg.App");editor.SetResourceReference(Control.ForegroundProperty,"Nova.Fg.Primary");
        editor.SyntaxHighlighting=HighlightingManager.Instance.GetDefinitionByExtension(IO.Path.GetExtension(relative));
        var tab=new TabItem{Header=IO.Path.GetFileName(relative),Content=editor,ToolTip=relative};
        var f=new OpenFile{Relative=relative,Editor=editor,Tab=tab,Original=bytes,SavedText=content,New=create};open.Add(f);
        editor.TextChanged+=(_,_)=>{f.BalanceHintCache=null;UpdateTab(f);UpdateCursor();};editor.TextArea.Caret.PositionChanged+=(_,_)=>UpdateCursor();
        Editors.Items.Add(tab);Editors.SelectedItem=tab;WelcomePane.Visibility=Visibility.Collapsed;UpdateTab(f);UpdateCursor();
    }
    private void UpdateTab(OpenFile f){f.Tab.Header=IO.Path.GetFileName(f.Relative)+(f.Dirty?" •":"");}
    private void UpdateCursor(){if(CursorStatus==null)return;if(Current is OpenFile f)CursorStatus.Text="Ln "+f.Editor.TextArea.Caret.Line+"  Col "+f.Editor.TextArea.Caret.Column+"  • UTF-8"+(f.BalanceHintCache??=NovaModuleRules.BalanceHint(f.Editor.Text));else CursorStatus.Text="UTF-8";}
    private void ActiveFileChanged(object sender,SelectionChangedEventArgs e){if(Editors==null||Breadcrumb==null)return;if(WelcomePane!=null)WelcomePane.Visibility=Editors.Items.Count==0?Visibility.Visible:Visibility.Collapsed;Breadcrumb.Text=Current?.Relative??"Abra um arquivo no explorador";UpdateCursor();}
    private void NewFile(object sender,RoutedEventArgs e){
        if(working){IdeStatus.Text="Aguarde a operação atual.";return;}if(root==null){IdeStatus.Text="Abra uma pasta de projeto ou crie o exemplo primeiro.";return;}var dialog=new Microsoft.Win32.SaveFileDialog{Title="Criar arquivo no projeto",InitialDirectory=root,AddExtension=false,OverwritePrompt=false,Filter="Código ou texto|*.*"};
        if(dialog.ShowDialog(HostWindow)!=true)return;
        try{LoadFile(IO.Path.GetRelativePath(root,dialog.FileName),true);IdeStatus.Text="Novo arquivo em memória. Salve para criar.";}catch(Exception ex){IdeStatus.Text=ex.Message;}
    }
    private void Persist(OpenFile f,byte[] data,bool restore=false){
        if(data.Length>128000)throw new InvalidOperationException("Limite de 128 KB por arquivo.");
        var path=Resolve(f.Relative,!f.New);
        if(f.New){using var stream=new IO.FileStream(path,IO.FileMode.CreateNew,IO.FileAccess.Write,IO.FileShare.None);stream.Write(data);}
        else{
            if(new IO.FileInfo(path).Length>128000)throw new InvalidOperationException("Arquivo alterado externamente.");
            var current=IO.File.ReadAllBytes(path);if(!current.SequenceEqual(f.Original))throw new InvalidOperationException("Arquivo alterado externamente. Reabra antes de salvar.");
            var temp=IO.Path.Combine(IO.Path.GetDirectoryName(path)!,".nova-"+Guid.NewGuid().ToString("N")+".tmp");
            try{using(var stream=new IO.FileStream(temp,IO.FileMode.CreateNew,IO.FileAccess.Write,IO.FileShare.None)){stream.Write(data);stream.Flush(true);}Resolve(f.Relative);if(new IO.FileInfo(path).Length>128000||!IO.File.ReadAllBytes(path).SequenceEqual(f.Original))throw new InvalidOperationException("Conflito externo.");try{IO.File.Replace(temp,path,null);}catch(Exception ex)when(ex is PlatformNotSupportedException or IO.IOException){IO.File.Move(temp,path,true);}}finally{if(IO.File.Exists(temp))IO.File.Delete(temp);}
            f.Undo=current;
        }
        lastStagedBatch=null;f.New=false;f.Original=data;f.SavedText=Decode(data);if(restore)f.Editor.Text=f.SavedText;UpdateTab(f);
    }
    private async void SaveFile(object sender,RoutedEventArgs e){if(working){IdeStatus.Text="Aguarde a operação atual.";return;}if(Current is not OpenFile f||!f.Dirty){IdeStatus.Text="Nada a salvar nesta aba.";return;}try{if(MessageBox.Show(HostWindow,"Salvar "+f.Relative+"? A versão anterior permanece nesta aba até o próximo salvamento.","Nova Code • salvar",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;Persist(f,Encode(f,f.Editor.Text));Log("Salvo: "+f.Relative);await Index();}catch(Exception ex){IdeStatus.Text=ex.Message;}}
    private async void SaveAllFiles(object sender,RoutedEventArgs e){
        if(working){IdeStatus.Text="Aguarde a operação atual.";return;}var dirty=open.Where(v=>v.Dirty).ToArray();if(dirty.Length==0){IdeStatus.Text="Nenhum arquivo alterado para salvar.";return;}
        if(MessageBox.Show(HostWindow,"Salvar "+dirty.Length+" arquivo(s) alterado(s)?","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        int saved=0;foreach(var file in dirty){try{Persist(file,Encode(file,file.Editor.Text));saved++;}catch(Exception ex){Log("Não salvo: "+file.Relative+" • "+ex.Message);}}Log("Salvos "+saved+" de "+dirty.Length+" arquivos.");await Index();
    }
    private void RestoreFile(object sender,RoutedEventArgs e){if(working){IdeStatus.Text="Aguarde a operação atual.";return;}if(Current is not OpenFile f){IdeStatus.Text="Abra um arquivo para reverter.";return;}try{if(f.Dirty){if(MessageBox.Show(HostWindow,"Descartar alterações não salvas desta aba?","Nova Code",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;f.Editor.Text=f.SavedText;return;}if(f.Undo==null){IdeStatus.Text="Nenhuma versão anterior nesta aba.";return;}if(MessageBox.Show(HostWindow,"Restaurar versão anterior de "+f.Relative+"?","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;Persist(f,f.Undo,true);Log("Restaurado: "+f.Relative);}catch(Exception ex){IdeStatus.Text=ex.Message;}}
    private void CloseFile(object sender,RoutedEventArgs e){if(working){IdeStatus.Text="Aguarde a operação atual.";return;}if(Current is not OpenFile f){IdeStatus.Text="Abra um arquivo para fechar.";return;}if(f.Dirty&&MessageBox.Show(HostWindow,"Descartar alterações desta aba?","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;open.Remove(f);Editors.Items.Remove(f.Tab);WelcomePane.Visibility=Editors.Items.Count==0?Visibility.Visible:Visibility.Collapsed;}
    public bool ConfirmAppClose(){
        if(working){RequestCancel();MessageBox.Show(HostWindow,"Há uma operação da Nova Code em andamento. Encerre a operação e tente fechar novamente.","Nova Code",MessageBoxButton.OK,MessageBoxImage.Information);return false;}
        return DiscardDirty();
    }
    private void ExitIde(object sender,RoutedEventArgs e)=>showChat();
    private void FocusExplorer(object sender,RoutedEventArgs e){if(working){IdeStatus.Text="Aguarde a operação atual.";return;}if(root==null){OpenProject(sender,e);return;}FileTree.Focus();IdeStatus.Text="Explorador: clique duas vezes em um arquivo.";}
    private void FocusSearch(object sender,RoutedEventArgs e){if(root==null){IdeStatus.Text="Abra uma pasta antes de buscar arquivos.";return;}FileFilter.Focus();FileFilter.SelectAll();IdeStatus.Text="Digite para filtrar os arquivos.";}
    private void FocusAgent(object sender,RoutedEventArgs e){AgentInput.Focus();IdeStatus.Text="Descreva sua tarefa no Nova Agent.";}
    private void QuickPrompt(object sender,RoutedEventArgs e){if(sender is Button b&&!working){AgentInput.Text=b.Tag?.ToString()??"";IncludeFile.IsChecked=Current!=null;AgentInput.Focus();IdeStatus.Text=Current==null?"Abra um arquivo para incluir contexto.":"Pedido preparado. Revise e envie." ;}}
    private void ClearOutput(object sender,RoutedEventArgs e)=>Output.Clear();
    private void ClearAgent(object sender,RoutedEventArgs e){if(working){IdeStatus.Text="Aguarde ou cancele a operação antes de limpar o chat.";return;}ClearProjectProposal();AgentChat.Clear();lastAnswer="";proposalFile=null;proposalBase=null;clearAi();IdeStatus.Text="Chat do Code limpo.";}
    private void CopyAgentReply(object sender,RoutedEventArgs e){if(string.IsNullOrWhiteSpace(lastAnswer)){IdeStatus.Text="Ainda não há uma resposta para copiar.";return;}try{Clipboard.SetText(lastAnswer);IdeStatus.Text="Resposta copiada.";}catch{IdeStatus.Text="Não foi possível copiar.";}}
    private async void AskAgent(object sender,RoutedEventArgs e){
        if(working){IdeStatus.Text="Já existe uma operação em andamento.";return;}if(string.IsNullOrWhiteSpace(AgentInput.Text)){IdeStatus.Text="Escreva uma mensagem para conversar.";AgentInput.Focus();return;}
        ClearProjectProposal();
        if(assistantBusy()){IdeStatus.Text="Nova ocupada em outra consulta. Seu texto foi mantido.";return;}
        var prompt=AgentInput.Text.Trim();if(NovaInteractionRules.TryProvider(prompt,out _)){AgentInput.Clear();lastAnswer=await ask(prompt,null);AgentChat.AppendText("\n"+lastAnswer+"\n");AgentChat.ScrollToEnd();SyncModel();IdeStatus.Text=lastAnswer;return;}if(prompt.Length>18000){IdeStatus.Text="Pedido excede 18 mil caracteres.";return;}string? context=null;proposalFile=null;proposalBase=null;
        if(IncludeFile.IsChecked==true){
            if(Current is not OpenFile f){IdeStatus.Text="Abra um arquivo para anexar.";return;}
            var value=f.Editor.Text;if(value.Length>18000){value=f.Editor.SelectedText;if(string.IsNullOrEmpty(value)||value.Length>18000){IdeStatus.Text="Selecione um trecho de até 18 mil caracteres.";return;}}
            if(MessageBox.Show(HostWindow,"Enviar conteúdo selecionado de "+f.Relative+" ao provedor e alternativas autorizadas? Revise segredos e dados privados.","Nova Code • contexto",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            context=f.Relative+"\n"+value;if(value==f.Editor.Text){proposalFile=f.Relative;proposalBase=f.Editor.Text;}
        }
        IncludeFile.IsChecked=false;working=true;agentWorking=true;ModelPicker.IsEnabled=false;AgentInput.Clear();AgentChat.AppendText("\nVOCÊ\n"+prompt+"\n\nNOVA\n");IdeStatus.Text="Consultando IA...";
        try{lastAnswer=await ask(prompt,context);AgentChat.AppendText(lastAnswer+"\n");if(AgentChat.Text.Length>180000)AgentChat.Text=AgentChat.Text[^180000..];AgentChat.ScrollToEnd();IdeStatus.Text="Resposta recebida. Revise antes de aplicar.";}catch{IdeStatus.Text="Consulta não concluída.";}finally{agentWorking=false;working=false;ModelPicker.IsEnabled=true;SyncModel();}
    }
    private void ReviewSuggestion(object sender,RoutedEventArgs e){
        if(working){IdeStatus.Text="Aguarde a operação atual para revisar.";return;}if(Current is not OpenFile f){IdeStatus.Text="Abra um arquivo e solicite uma sugestão de código antes de revisar.";return;}
        if(proposalFile!=f.Relative||proposalBase!=f.Editor.Text){IdeStatus.Text="Para aplicar uma proposta, envie o arquivo inteiro e não altere o conteúdo antes de revisar.";return;}
        var fence=new string((char)96,3);
        var matches=System.Text.RegularExpressions.Regex.Matches(lastAnswer,@"(?ms)^\s*"+fence+@"[^\r\n]*\r?\n(.*?)^\s*"+fence+@"[ \t]*$");
        var suggested=matches.Count==1?matches[0].Groups[1].Value:"";if(string.IsNullOrWhiteSpace(suggested)){IdeStatus.Text="A resposta não contém um único bloco completo de código.";return;}
        var w=new Window{Owner=HostWindow,Title="Revisar alteração • "+f.Relative,Width=1050,Height=650,Background=Background,Foreground=Foreground,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var grid=new Grid{Margin=new Thickness(12)};grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});grid.RowDefinitions.Add(new RowDefinition());grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());
        var label=new TextBlock{Text="ESQUERDA: atual   |   DIREITA: proposta integral. Revise ou edite. Aplicar altera somente a aba, não o disco.",TextWrapping=TextWrapping.Wrap,Foreground=Foreground,Margin=new Thickness(4)};Grid.SetColumnSpan(label,2);grid.Children.Add(label);
        TextBox Pane(string content,bool ro){var box=new TextBox{Text=content,IsReadOnly=ro,AcceptsReturn=true,FontFamily=new FontFamily("Consolas"),TextWrapping=TextWrapping.NoWrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,Foreground=Foreground,Margin=new Thickness(4)};box.SetResourceReference(Control.BackgroundProperty,"Nova.Bg.Surface");return box;}
        var before=Pane(f.Editor.Text,true);var after=Pane(suggested,false);Grid.SetRow(before,1);Grid.SetRow(after,1);Grid.SetColumn(after,1);grid.Children.Add(before);grid.Children.Add(after);
        var apply=new Button{Content="Aplicar proposta à aba",Padding=new Thickness(12),Margin=new Thickness(4)};apply.Click+=(_,_)=>{if(string.IsNullOrWhiteSpace(after.Text)||Encoding.UTF8.GetByteCount(after.Text)>128000)return;if(MessageBox.Show(w,"Substituir o conteúdo integral desta aba pela proposta?","Nova Code",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;f.Editor.Text=after.Text;w.Close();};Grid.SetRow(apply,2);Grid.SetColumnSpan(apply,2);grid.Children.Add(apply);w.Content=grid;w.ShowDialog();
    }
    private void CancelOperation(object sender,RoutedEventArgs e)=>RequestCancel();
    public void RequestCancel(){if(agentWorking)cancelAi();commandCancel?.Cancel();if(working)IdeStatus.Text=agentWorking||commandCancel!=null?"Cancelamento solicitado.":"Aguarde o término da indexação.";else IdeStatus.Text="Nenhuma operação em andamento.";}
    private async void RunTests(object sender,RoutedEventArgs e){
        if(working){IdeStatus.Text="Aguarde a operação atual.";return;}if(root==null){IdeStatus.Text="Abra uma pasta antes de executar testes .NET.";return;}var picker=new Microsoft.Win32.OpenFileDialog{InitialDirectory=root,Filter="Projeto .NET|*.csproj;*.sln"};if(picker.ShowDialog(HostWindow)!=true)return;
        try{var file=Resolve(IO.Path.GetRelativePath(root,picker.FileName));var exe=IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"dotnet","dotnet.exe");if(!IO.File.Exists(exe)){Log("SDK .NET não encontrado. Nenhuma instalação automática.");return;}await RunCommand(exe,new[]{"test",file,"--no-restore"},true);}catch(Exception ex){Log(ex.Message);}
    }
    private async void GitStatus(object sender,RoutedEventArgs e){
        if(working){IdeStatus.Text="Aguarde a operação atual.";return;}if(root==null){IdeStatus.Text="Abra uma pasta Git antes de consultar o status.";return;}var exe=IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Git","cmd","git.exe");
        if(!IO.File.Exists(exe)){Log("Git não encontrado. Nenhuma instalação automática.");return;}await RunCommand(exe,new[]{"--no-optional-locks","-c","core.fsmonitor=false","status","--short","--branch"},false);
    }
    private async Task RunCommand(string exe,string[] args,bool tests){
        if(root==null||hasLink(root))return;
        if(MessageBox.Show(HostWindow,"Executar localmente:\n"+exe+"\n"+string.Join(" ",args)+"\nPasta: "+root+(tests?"\nTestes executam código do projeto com suas permissões, podem modificar arquivos e acessar a rede. Execute somente projetos confiáveis.":"\nConsulta local do Git. Use apenas repositórios confiáveis: configurações e dependências locais podem influenciar a execução.")+"\nAutorizar?","Nova Code • execução",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
        working=true;BeginCommandCapture(exe,args);IdeStatus.Text="Executando comando autorizado...";Log("> "+IO.Path.GetFileName(exe)+" "+string.Join(" ",args));using var cts=new CancellationTokenSource(TimeSpan.FromMinutes(3));commandCancel=cts;
        try{var psi=new ProcessStartInfo(exe){WorkingDirectory=root,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,CreateNoWindow=true};foreach(var key in psi.Environment.Keys.ToArray())if(!NovaSecurityRules.AllowedEnvironment(key))psi.Environment.Remove(key);if(!tests){psi.Environment["GIT_TERMINAL_PROMPT"]="0";psi.Environment["GIT_CONFIG_NOSYSTEM"]="1";psi.Environment["GIT_CONFIG_GLOBAL"]="NUL";psi.ArgumentList.Add("-c");psi.ArgumentList.Add("core.fsmonitor=false");psi.ArgumentList.Add("-c");psi.ArgumentList.Add("core.hooksPath=NUL");}foreach(var arg in args)psi.ArgumentList.Add(arg);
            using var p=new Process{StartInfo=psi};p.Start();p.StandardInput.Close();using var registration=cts.Token.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch{}});
            int displayed=0;async Task Drain(IO.StreamReader reader){var buffer=new char[2048];int n;while((n=await reader.ReadAsync(buffer.AsMemory(),cts.Token))>0){if(displayed<128000){CaptureCommandText(buffer,n);Log(new string(buffer,0,n));displayed+=n;if(displayed>=128000)Log("Saída visual limitada; processo continua sendo drenado.");}}}
            await Task.WhenAll(Drain(p.StandardOutput),Drain(p.StandardError),p.WaitForExitAsync(cts.Token));Log("Código de saída: "+p.ExitCode);lastExitCode=p.ExitCode;IdeStatus.Text=p.ExitCode==0?"Execução concluída com código 0.":"Comando terminou com erro "+p.ExitCode+". Confira a saída.";
        }catch(OperationCanceledException){Log("Execução cancelada ou tempo limite.");}catch(Exception ex){Log("Falha: "+ex.Message);}finally{commandCancel=null;working=false;UpdateFixButton();}
    }
}