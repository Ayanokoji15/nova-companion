using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Text;
using Microsoft.Win32;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private bool jarvisStopped;
    private CancellationTokenSource? jarvisJob;
    private string? jarvisRoot;
    private HwndSource? jarvisSource;
    private const int StopHotkey=0x4E56;
    private const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName="NovaCompanion";
    private readonly Queue<string> jarvisLog=new();
    private sealed record JarvisWindow(IntPtr Handle,int Pid,string Label){public override string ToString()=>Label;}
    private sealed record JarvisStep(string Kind,string Arg,string Extra="");
    [DllImport("user32.dll")]private static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")]private static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    [DllImport("user32.dll")]private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")]private static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")]private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")]private static extern bool ShowWindowAsync(IntPtr hwnd,int cmd);
    [DllImport("user32.dll")]private static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll")]private static extern bool GetClientRect(IntPtr hwnd,out JRect rect);
    [DllImport("user32.dll")]private static extern bool ClientToScreen(IntPtr hwnd,ref JPoint pt);
    [DllImport("user32.dll")]private static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")]private static extern IntPtr WindowFromPoint(JPoint point);
    [DllImport("user32.dll")]private static extern IntPtr GetAncestor(IntPtr hwnd,uint flags);
    [DllImport("user32.dll")]private static extern uint SendInput(uint n,JInput[] inputs,int size);
    [DllImport("kernel32.dll")]private static extern bool GlobalMemoryStatusEx(ref JMemory m);
    [DllImport("kernel32.dll")]private static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    [StructLayout(LayoutKind.Sequential)]private struct JPoint{public int X,Y;}
    [StructLayout(LayoutKind.Sequential)]private struct JRect{public int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)]private struct JMemory{public uint Length,Load;public ulong Total,Available,TotalPage,AvailablePage,TotalVirtual,AvailableVirtual,AvailableExtended;}
    [StructLayout(LayoutKind.Sequential)]private struct JMouse{public int X,Y;public uint Data,Flags,Time;public UIntPtr Extra;}
    [StructLayout(LayoutKind.Sequential)]private struct JKey{public ushort Vk,Scan;public uint Flags,Time;public UIntPtr Extra;}
    [StructLayout(LayoutKind.Explicit)]private struct JUnion{[FieldOffset(0)]public JMouse Mouse;[FieldOffset(0)]public JKey Key;}
    [StructLayout(LayoutKind.Sequential)]private struct JInput{public uint Type;public JUnion Value;}
    private void InitJarvis(){
        SourceInitialized+=(_,_)=>{
            jarvisSource=PresentationSource.FromVisual(this) as HwndSource;
            if(jarvisSource==null)return;jarvisSource.AddHook(JarvisWindowProc);
            bool ok=RegisterHotKey(jarvisSource.Handle,StopHotkey,0x4003,0x7B);
            JarvisState.Text=(JarvisAllowed?"Automação pronta":"Desativado")+(ok?" • parada global Ctrl+Alt+F12":" • use o botão Parada de emergência");
        };
        RefreshJarvisWindows(this,new RoutedEventArgs());
        try{using var k=Registry.CurrentUser.OpenSubKey(RunKey);JarvisStartupStatus.Text=k?.GetValue(RunName)!=null?"Inicialização automática ativa":"Inicialização automática desativada";}catch{JarvisStartupStatus.Text="Não foi possível consultar inicialização";}
    }
    private IntPtr JarvisWindowProc(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){if(msg==0x0312&&w.ToInt32()==StopHotkey){handled=true;EmergencyStop(this,new RoutedEventArgs());}return IntPtr.Zero;}
    private void CloseJarvis(){jarvisJob?.Cancel();if(jarvisSource!=null){try{UnregisterHotKey(jarvisSource.Handle,StopHotkey);jarvisSource.RemoveHook(JarvisWindowProc);}catch{}jarvisSource=null;}}
    private void EmergencyStop(object sender,RoutedEventArgs e){
        ideWindow?.RequestCancel();offlineSetup?.Cancel();CancelAiTransport();
        jarvisStopped=true;jarvisJob?.Cancel();webCancelGeneration++;CancelPublicSearch();CancelAccountRequests();RevokeAutomation();SpontaneousEnabled.IsChecked=false;
        EndConversation(this,new RoutedEventArgs());StopLiveVisionCore();StopVoiceEngine();
        JarvisState.Text="PARADO • permissões revogadas";Status.Text="Parada de emergência";LogJarvis("Parada de emergência");
    }
    private void JarvisPermissionChanged(object sender,RoutedEventArgs e){
        if(JarvisState==null||JarvisPermission==null||applyingAutomation)return;
        if(automationReady){AutomationMaster.IsChecked=JarvisPermission.IsChecked==true;return;}
        if(JarvisPermission.IsChecked==true){
            if(MessageBox.Show("Autorizar ações locais supervisionadas nesta sessão? Cada ação ou plano será exibido e confirmado. Ctrl+Alt+F12 interrompe a automação. Não há execução de scripts nem ações ocultas.","Nova JARVIS",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){JarvisPermission.IsChecked=false;return;}
            jarvisStopped=false;JarvisState.Text="Autorizado nesta sessão • confirmação por ação";
        }else{jarvisJob?.Cancel();JarvisState.Text="Ações JARVIS desativadas";}
    }
    private bool JarvisAllowed=>!closed&&!jarvisStopped&&JarvisPermission.IsChecked==true;
    private void LogJarvis(string text){jarvisLog.Enqueue(DateTime.Now.ToString("HH:mm:ss")+" • "+text);while(jarvisLog.Count>20)jarvisLog.Dequeue();JarvisLog.Text=string.Join("\n",jarvisLog.Reverse());}
    private void RefreshJarvisWindows(object sender,RoutedEventArgs e){if(jarvisJob!=null)return;
        var previous=(JarvisTarget.SelectedItem as JarvisWindow)?.Handle;JarvisTarget.Items.Clear();
        foreach(var p in Process.GetProcesses()){using(p){try{
            if(p.Id==Environment.ProcessId||p.MainWindowHandle==IntPtr.Zero||!IsWindowVisible(p.MainWindowHandle))continue;
            // Restrict active input to Notepad. Focus/close can address other explicitly selected visible apps.
            JarvisTarget.Items.Add(new JarvisWindow(p.MainWindowHandle,p.Id,p.ProcessName+" ["+p.Id+"]"));
        }catch{}}}
        JarvisTarget.SelectedItem=JarvisTarget.Items.Cast<JarvisWindow>().FirstOrDefault(x=>x.Handle==previous);
    }
    private void ChooseJarvisFolder(object sender,RoutedEventArgs e){if(jarvisJob!=null)return;
        var dialog=new Microsoft.Win32.OpenFolderDialog{Title="Escolha uma pasta de trabalho da Nova"};
        if(dialog.ShowDialog(this)!=true)return;
        try{
            var root=IO.Path.GetFullPath(dialog.FolderName);
            if(root.TrimEnd(IO.Path.DirectorySeparatorChar)==IO.Path.GetPathRoot(root)!.TrimEnd(IO.Path.DirectorySeparatorChar)||HasReparseAncestor(root))throw new InvalidOperationException();
            var windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var program=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var program86=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if(new[]{windows,program,program86}.Any(x=>!string.IsNullOrEmpty(x)&&Within(root,x)))throw new InvalidOperationException();
            jarvisRoot=root;JarvisFolder.Text=root;LogJarvis("Pasta de trabalho autorizada");
        }catch{JarvisFolder.Text="Escolha uma pasta comum, sem links simbólicos, fora das pastas do sistema.";}
    }
    private static bool Within(string path,string root){var a=IO.Path.GetFullPath(path).TrimEnd('\\');var b=IO.Path.GetFullPath(root).TrimEnd('\\');return a.Equals(b,StringComparison.OrdinalIgnoreCase)||a.StartsWith(b+"\\",StringComparison.OrdinalIgnoreCase);}
    private static bool HasReparseAncestor(string path){
        for(var d=new IO.DirectoryInfo(path);d!=null;d=d.Parent){if(d.Exists&&(d.Attributes&IO.FileAttributes.ReparsePoint)!=0)return true;}return false;
    }
    private string SafeJarvisPath(string relative){
        if(jarvisRoot==null||!IO.Directory.Exists(jarvisRoot)||HasReparseAncestor(jarvisRoot))throw new InvalidOperationException("Escolha uma pasta de trabalho primeiro.");
        if(string.IsNullOrWhiteSpace(relative)||IO.Path.IsPathRooted(relative)||relative.Contains(':')||relative.Length>140||relative.Split('\\','/').Any(x=>x is "." or ".."||x.EndsWith('.')||x.EndsWith(' ')))throw new InvalidOperationException("Use um nome relativo seguro.");
        var full=IO.Path.GetFullPath(IO.Path.Combine(jarvisRoot,relative));
        if(!Within(full,jarvisRoot)||full.Equals(jarvisRoot,StringComparison.OrdinalIgnoreCase)||HasReparseAncestor(IO.Path.GetDirectoryName(full)!))throw new InvalidOperationException("Caminho fora da pasta autorizada.");
        if((IO.File.Exists(full)||IO.Directory.Exists(full))&&(IO.File.GetAttributes(full)&IO.FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Links não são permitidos.");
        return full;
    }
    private static readonly Dictionary<string,string> JarvisApps=new(StringComparer.OrdinalIgnoreCase){{"calculadora","calc.exe"},{"bloco de notas","notepad.exe"},{"explorador","explorer.exe"},{"configurações do windows","ms-settings:"},{"gerenciador de tarefas","taskmgr.exe"},{"paint","mspaint.exe"}};
    private JarvisStep? ParseJarvisStep(string raw){
        var t=raw.Trim();var low=NormalizeWake(t);var folder=ParseFolderCommand(t);if(folder!=null)return folder;
        var note=Regex.Match(t,@"^(?:(?:crie|criar|abra|abrir)\s+(?:um |o )?bloco de notas\s+(?:escrito|com (?:o )?texto|e escreva)|escreva no bloco de notas)\s*:?\s+(.+)$",RegexOptions.IgnoreCase|RegexOptions.Singleline);
        if(note.Success)return new("new_note",note.Groups[1].Value.Trim());
        if(low is "monitorar computador" or "desempenho do computador" or "status do computador")return new("monitor","");
        if(low=="listar arquivos")return new("list","");
        if(low is "alternar aplicativo" or "focar aplicativo")return new("focus","");
        if(low=="fechar aplicativo selecionado")return new("close","");
        var m=Regex.Match(t,@"^(?:abrir|abra)\s+(?:o |a )?(.+)$",RegexOptions.IgnoreCase);
        if(m.Success&&JarvisApps.ContainsKey(m.Groups[1].Value))return new("open",m.Groups[1].Value);
        m=Regex.Match(t,@"^(?:abrir site|navegar para)\s+(https://\S+)$",RegexOptions.IgnoreCase);if(m.Success)return new("web",m.Groups[1].Value);
        m=Regex.Match(t,@"^(?:criar|crie)\s+(?:uma )?pasta\s+(?:chamada |com nome )?(.+)$",RegexOptions.IgnoreCase);if(m.Success)return new("folder",m.Groups[1].Value);
        m=Regex.Match(t,@"^criar arquivo\s+([^:]+):\s*(.*)$",RegexOptions.IgnoreCase|RegexOptions.Singleline);if(m.Success)return new("file",m.Groups[1].Value.Trim(),m.Groups[2].Value);
        m=Regex.Match(t,@"^ler arquivo\s+(.+)$",RegexOptions.IgnoreCase);if(m.Success)return new("read",m.Groups[1].Value);
        m=Regex.Match(t,@"^mover arquivo\s+(.+?)\s+para\s+(.+)$",RegexOptions.IgnoreCase);if(m.Success)return new("move",m.Groups[1].Value,m.Groups[2].Value);
        m=Regex.Match(t,@"^(?:digitar texto|digite|escreva no bloco de notas):?\s+(.+)$",RegexOptions.IgnoreCase|RegexOptions.Singleline);if(m.Success)return new("type",m.Groups[1].Value);
        m=Regex.Match(t,@"^(clicar|mover mouse)\s+(\d{1,5})[ ,]+(\d{1,5})$",RegexOptions.IgnoreCase);if(m.Success)return new(m.Groups[1].Value.Equals("clicar",StringComparison.OrdinalIgnoreCase)?"click":"cursor",m.Groups[2].Value,m.Groups[3].Value);
        m=Regex.Match(t,@"^(?:fechar|feche)\s+(?:o |a )?([\p{L}\p{N} ._-]{1,60})$",RegexOptions.IgnoreCase);if(m.Success)return new("close_named",m.Groups[1].Value.Trim());
        m=Regex.Match(t,@"^(?:abrir|abra)\s+(?:o |a )?([\p{L}\p{N} ._-]{1,60})$",RegexOptions.IgnoreCase);if(m.Success&&AppLabel(m.Groups[1].Value) is not ("documentos" or "downloads" or "configuracoes" or "nova vision" or "nova jarvis" or "chat" or "conversas" or "acoes rapidas"))return new("open_installed",m.Groups[1].Value.Trim());
        return null;
    }
    private bool IsJarvisRequest(string text){
        var t=CleanCommand(text);
        if(NormalizeWake(t).StartsWith("executar tarefa:"))return true;
        // Existing four local actions retain the old permission path.
        var step=ParseJarvisStep(t);return step!=null&&!(step.Kind=="open"&&(step.Arg.Equals("calculadora",StringComparison.OrdinalIgnoreCase)||step.Arg.Equals("bloco de notas",StringComparison.OrdinalIgnoreCase)));
    }
    private async Task<string> RunJarvisCommand(string text){
        if(!JarvisAllowed)return "Ative Manter todas as automações locais habilitadas uma vez no painel Nova JARVIS. Depois poderá usar comandos diretamente no chat ou pela voz. Nenhuma ação executada.";
        if(jarvisJob!=null)return "Já existe uma tarefa em andamento.";
        var t=CleanCommand(text);var multi=NormalizeWake(t).StartsWith("executar tarefa:");
        var parts=multi?t[(t.IndexOf(':')+1)..].Split(';',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries):new[]{t};
        if(parts.Length==0||parts.Length>6)return "Use de uma a seis etapas separadas por ponto e vírgula.";
        var plan=parts.Select(ParseJarvisStep).ToArray();if(plan.Any(x=>x==null))return "O plano contém ação não reconhecida. Nenhuma etapa executada.";
        var target=JarvisTarget.SelectedItem as JarvisWindow;
        if(plan.Any(x=>x!.Kind is "click" or "cursor" or "focus" or "close")&&target==null)return "Selecione a janela alvo em Ações rápidas > Nova JARVIS.";
        if(plan.Any(x=>(x!.Kind is "folder" or "file" or "read" or "move" or "list")||(x.Kind=="open_folder"&&!IsRecentCreatedFolder(x.Arg)))&&!EnsureWorkspace())return "Seleção de pasta cancelada. Nenhuma ação executada.";
        var confirmation=string.Join("\n",parts.Select((x,i)=>(i+1)+". "+x));
        if(MessageBox.Show("Executar as etapas abaixo?\n"+confirmation+(target==null?"":"\nJanela selecionada: "+target.Label)+(jarvisRoot==null?"":"\nPasta: "+jarvisRoot)+"\n\nNão haverá execução de scripts. Ctrl+Alt+F12 para parar.","Nova JARVIS • revisar ações",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return "Tarefa cancelada.";
        using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(60));jarvisJob=cts;var result=new List<string>();
        try{for(int i=0;i<plan.Length;i++){
            if(!JarvisAllowed||cts.IsCancellationRequested)throw new OperationCanceledException();
            var step=plan[i]!;JarvisState.Text="Executando etapa "+(i+1)+"/"+plan.Length;
            try{var answer=await ExecuteJarvisStep(step,target,cts.Token);result.Add((i+1)+". "+answer);LogJarvis("Etapa "+(i+1)+" • "+step.Kind+" concluída");}
            catch(OperationCanceledException){throw;}
            catch(Exception ex){result.Add((i+1)+". Falhou: "+(ex is InvalidOperationException?ex.Message:ex is UnauthorizedAccessException?"Acesso negado à pasta ou janela.":ex is IO.IOException?"Erro de arquivo ou pasta (0x"+ex.HResult.ToString("X8")+").":ex is System.ComponentModel.Win32Exception?"Windows recusou a ação (código "+((System.ComponentModel.Win32Exception)ex).NativeErrorCode+").":"não foi possível completar a ação."));LogJarvis("Etapa "+(i+1)+" falhou");break;}
        }}catch(OperationCanceledException){result.Add("Tarefa interrompida.");}
        finally{jarvisJob=null;if(JarvisAllowed)JarvisState.Text="Autorizado nesta sessão";}
        return result.Count==0?"Nenhuma etapa executada.":string.Join("\n",result);
    }
    private bool ValidateTarget(JarvisWindow target,bool input){
        if(!IsWindow(target.Handle)||!IsWindowVisible(target.Handle))return false;
        GetWindowThreadProcessId(target.Handle,out uint pid);if(pid!=target.Pid)return false;
        if(!input)return true;
        try{using var p=Process.GetProcessById(target.Pid);return p.ProcessName.Equals("notepad",StringComparison.OrdinalIgnoreCase);}catch{return false;}
    }
    private async Task ActivateTarget(JarvisWindow target,bool input,CancellationToken token){
        if(!ValidateTarget(target,input))throw new InvalidOperationException(input?"Entrada de mouse e texto limitada ao Bloco de notas nesta versão.":"A janela selecionada não está mais disponível.");
        ShowWindowAsync(target.Handle,9);SetForegroundWindow(target.Handle);await Task.Delay(350,token);
        if(GetForegroundWindow()!=target.Handle){Status.Text="Clique na janela autorizada para continuar (até 10 s).";for(int i=0;i<40&&GetForegroundWindow()!=target.Handle;i++){token.ThrowIfCancellationRequested();if(!JarvisAllowed)throw new OperationCanceledException();await Task.Delay(250,token);}}
        if(!JarvisAllowed||!ValidateTarget(target,input)||GetForegroundWindow()!=target.Handle)throw new InvalidOperationException("Não consegui confirmar o foco da janela. Nenhuma entrada enviada.");
    }
    private async Task<string> ExecuteJarvisStep(JarvisStep s,JarvisWindow? target,CancellationToken token){
        token.ThrowIfCancellationRequested();if(!JarvisAllowed)throw new OperationCanceledException();
        switch(s.Kind){
            case "open_installed":return LaunchInstalledApp(s.Arg);
            case "close_named":return CloseNamedApp(s.Arg);
            case "monitor":return await ReadJarvisSystem(token);
            case "open":
                var app=JarvisApps[s.Arg];if(app=="ms-settings:")Process.Start(new ProcessStartInfo(app){UseShellExecute=true});
                else Process.Start(new ProcessStartInfo(IO.Path.Combine(Environment.SystemDirectory,app)){UseShellExecute=true});
                return "Abertura solicitada: "+s.Arg+".";
            case "web":
                if(WebSearch.IsChecked!=true)throw new InvalidOperationException("Ative pesquisa pública para abrir sites.");
                var address=WebIntentRules.Resolve(s.Arg);if(address==null)throw new InvalidOperationException("Use um endereço HTTPS público.");
                Process.Start(new ProcessStartInfo(address){UseShellExecute=true});return "Endereço enviado ao navegador.";
            case "list":
                if(jarvisRoot==null||!IO.Directory.Exists(jarvisRoot)||HasReparseAncestor(jarvisRoot))throw new InvalidOperationException("Selecione uma pasta de trabalho.");
                var entries=IO.Directory.EnumerateFileSystemEntries(jarvisRoot).Take(31).Select(x=>IO.Path.GetFileName(x)).ToArray();return entries.Length==0?"Pasta vazia.":"Arquivos e pastas:\n"+string.Join("\n",entries.Take(30))+(entries.Length>30?"\n(mais itens omitidos)":"");
            case "folder":return CreateConfirmedFolder(jarvisRoot!,s.Arg);
            case "folder_at":return CreateConfirmedFolder(s.Extra,s.Arg);
            case "open_folder":return OpenConfirmedFolder(s.Arg);
            case "file":{
                var path=SafeJarvisPath(s.Arg);if(!new[]{".txt",".md",".cs",".py",".js",".html",".css",".json",".sql",".kt",".java"}.Contains(IO.Path.GetExtension(path).ToLowerInvariant()))throw new InvalidOperationException("Somente arquivos de texto e código-fonte permitidos.");
                if(s.Extra.Length>16000)throw new InvalidOperationException("Texto excede 16 mil caracteres.");
                using(var f=new IO.FileStream(path,IO.FileMode.CreateNew,IO.FileAccess.Write,IO.FileShare.None)){var bytes=Encoding.UTF8.GetBytes(s.Extra);f.Write(bytes);}
                return "Arquivo criado sem sobrescrever: "+s.Arg;
            }
            case "read":{
                var path=SafeJarvisPath(s.Arg);var info=new IO.FileInfo(path);if(!info.Exists||info.Length>32000||!new[]{".txt",".md",".cs",".py",".js",".html",".css",".json",".sql",".kt",".java"}.Contains(info.Extension.ToLowerInvariant()))throw new InvalidOperationException("A leitura local exige arquivo de texto ou código de até 32 KB.");
                var contents=await IO.File.ReadAllTextAsync(path,token);return "Conteúdo local de "+s.Arg+":\n"+contents;
            }
            case "move":{var from=SafeJarvisPath(s.Arg);var to=SafeJarvisPath(s.Extra);IO.File.Move(from,to,false);return "Arquivo movido sem sobrescrever.";}
            case "focus":await ActivateTarget(target!,false,token);return "Janela selecionada em primeiro plano.";
            case "close":
                if(!ValidateTarget(target!,false))throw new InvalidOperationException("Janela indisponível.");
                if(!PostMessage(target!.Handle,0x0010,IntPtr.Zero,IntPtr.Zero))throw new InvalidOperationException("Não foi possível solicitar fechamento.");
                return "Fechamento normal solicitado. O aplicativo pode pedir para salvar.";
            case "new_note":
            case "type":
                if(s.Arg.Length>500||s.Arg.Any(char.IsControl))throw new InvalidOperationException("Digite até 500 caracteres sem atalhos ou quebras de linha.");
                target=s.Kind=="new_note"?await OpenNewNotepad(token):target!=null&&ValidateTarget(target,true)?target:await ResolveNotepad(token);
                await ActivateTarget(target,true,token);
                foreach(char c in s.Arg){token.ThrowIfCancellationRequested();if(!JarvisAllowed||GetForegroundWindow()!=target!.Handle)throw new InvalidOperationException("Foco mudou; digitação interrompida.");var input=new[]{new JInput{Type=1,Value=new JUnion{Key=new JKey{Scan=c,Flags=4}}},new JInput{Type=1,Value=new JUnion{Key=new JKey{Scan=c,Flags=6}}}};if(SendInput(2,input,Marshal.SizeOf<JInput>())!=2)throw new InvalidOperationException("Windows bloqueou a entrada.");await Task.Delay(12,token);}
                return "Texto enviado ao Bloco de notas.";
            case "cursor":case "click":
                await ActivateTarget(target!,true,token);
                var point=new JPoint{X=int.Parse(s.Arg),Y=int.Parse(s.Extra)};
                if(!GetClientRect(target!.Handle,out var rect)||point.X>=rect.Right||point.Y>=rect.Bottom||!ClientToScreen(target.Handle,ref point)||GetAncestor(WindowFromPoint(point),2)!=target.Handle)throw new InvalidOperationException("Coordenadas fora da janela visível.");
                if(!SetCursorPos(point.X,point.Y))throw new InvalidOperationException("Não foi possível mover o cursor.");
                if(s.Kind=="click"){
                    token.ThrowIfCancellationRequested();if(!JarvisAllowed||GetForegroundWindow()!=target.Handle||GetAncestor(WindowFromPoint(point),2)!=target.Handle)throw new InvalidOperationException("Janela mudou; clique cancelado.");
                    var input=new[]{new JInput{Type=0,Value=new JUnion{Mouse=new JMouse{Flags=2}}},new JInput{Type=0,Value=new JUnion{Mouse=new JMouse{Flags=4}}}};
                    if(SendInput(2,input,Marshal.SizeOf<JInput>())!=2)throw new InvalidOperationException("Windows bloqueou o clique.");
                }return s.Kind=="click"?"Clique enviado à janela do Bloco de notas.":"Cursor movido na janela do Bloco de notas.";
            default:throw new InvalidOperationException("Ação não permitida.");
        }
    }
    private async Task<string> ReadJarvisSystem(CancellationToken token){
        var mem=new JMemory{Length=(uint)Marshal.SizeOf<JMemory>()};var memory=GlobalMemoryStatusEx(ref mem)?$"RAM: {(mem.Total-mem.Available)/1073741824d:F1}/{mem.Total/1073741824d:F1} GB ({mem.Load}%)":"RAM indisponível";
        var cpu="CPU indisponível";
        if(GetSystemTimes(out long i1,out long k1,out long u1)){await Task.Delay(500,token);if(GetSystemTimes(out long i2,out long k2,out long u2)){var total=k2-k1+u2-u1;if(total>0)cpu=$"CPU: {Math.Clamp(100d*(1-(i2-i1)/(double)total),0,100):F1}%";}}
        var drives=new List<string>();foreach(var d in IO.DriveInfo.GetDrives()){try{if(d.IsReady&&d.DriveType==IO.DriveType.Fixed)drives.Add(d.Name+$" livre: {d.AvailableFreeSpace/1073741824d:F1} GB");}catch{}}
        using var p=Process.GetCurrentProcess();return cpu+"\n"+memory+"\nNova RAM: "+(p.WorkingSet64/1048576)+" MB\n"+string.Join("\n",drives)+"\nGPU: não medida nesta versão.";
    }
    private void JarvisExample(object sender,RoutedEventArgs e){
        if(jarvisJob!=null){JarvisResult.Text="Já existe uma tarefa em andamento.";return;}
        if(sender is Button b&&b.Tag is string command){JarvisCommand.Text=command;JarvisCommand.BringIntoView();JarvisCommand.Focus();JarvisResult.Text="Exemplo preparado. Revise e clique em Revisar e executar.";JarvisResult.BringIntoView();}
    }
    private void OpenJarvisWebsiteDialog(object sender,RoutedEventArgs e){
        if(busy||listening||jarvisJob!=null){JarvisResult.Text="Finalize a operação atual.";return;}
        var w=new Window{Owner=this,Title="NOVA • abrir site",Width=520,Height=240,MinHeight=220,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground};
        var p=new StackPanel{Margin=new Thickness(16)};
        p.Children.Add(new TextBlock{Text="Nome ou endereço HTTPS do site",TextWrapping=TextWrapping.Wrap});
        var input=new TextBox{MaxLength=1500,Margin=new Thickness(0,8,0,8)};p.Children.Add(input);
        var open=new Button{Content="Revisar abertura",IsDefault=true};p.Children.Add(open);open.Click+=(_,_)=>w.DialogResult=true;
        var cancel=new Button{Content="Cancelar",IsCancel=true,Margin=new Thickness(0,6,0,0)};p.Children.Add(cancel);
        w.Content=p;w.Loaded+=(_,_)=>input.Focus();
        if(w.ShowDialog()==true){
            var url=WebIntentRules.Resolve(input.Text);
            JarvisResult.Text=url==null?"Informe um nome conhecido ou um endereço HTTPS válido.":OpenWebsiteConfirmed(url);
            JarvisResult.BringIntoView();
        }
    }
    private async void RunJarvisPanel(object sender,RoutedEventArgs e){
        if(busy||listening||jarvisJob!=null){JarvisResult.Text="Finalize a operação atual.";return;}var command=JarvisCommand.Text.Trim();if(command.Length==0){JarvisResult.Text="Digite um comando ou selecione Exemplo de tarefa.";JarvisCommand.Focus();return;}
        busy=true;try{JarvisResult.Text=await RunJarvisCommand(command);}finally{busy=false;if(conversation&&!awaitingSpeech)resumeTimer.Start();}
    }
    private void ToggleJarvisStartup(object sender,RoutedEventArgs e){
        if(jarvisJob!=null)return;
        if(!JarvisAllowed){JarvisStartupStatus.Text="Autorize JARVIS antes de alterar.";return;}
        try{
            using var k=Registry.CurrentUser.CreateSubKey(RunKey);var enabled=k.GetValue(RunName)!=null;
            if(MessageBox.Show(enabled?"Remover a Nova da inicialização do Windows?":"Iniciar a Nova junto com o Windows? Apenas a janela será aberta, sem escuta ou captura automática.","Nova JARVIS",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            if(enabled)k.DeleteValue(RunName,false);else{var exe=Environment.ProcessPath??throw new InvalidOperationException();k.SetValue(RunName,"\""+exe+"\"");}
            JarvisStartupStatus.Text=enabled?"Inicialização automática desativada":"Inicialização automática ativa";LogJarvis("Inicialização alterada");
        }catch{JarvisStartupStatus.Text="Falha ao alterar a inicialização.";}
    }
}