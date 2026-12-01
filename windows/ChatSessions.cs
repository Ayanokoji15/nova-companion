using System.Windows;
using System.Windows.Controls;
using System.Security.Cryptography;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private sealed record ChatSession(Guid Id,string Title,DateTimeOffset Updated,List<Message> Messages){public string LocalUpdated=>Updated.ToLocalTime().ToString("dd/MM • HH:mm");}
    private sealed record ChatArchive(Guid Active,List<ChatSession> Sessions);
    private readonly List<ChatSession> chatSessions=new();
    private Guid activeChatId;
    private bool chatHistoryReady,refreshingChatList,restoringChat,archiveProtected;
    private string HistoryPreferencePath=>IO.Path.Combine(IO.Path.GetDirectoryName(HistoryPath)!,"history-choice.txt");
    private string HistoryChoice(){try{return IO.File.Exists(HistoryPreferencePath)?IO.File.ReadAllText(HistoryPreferencePath).Trim():"";}catch{return "";}}
    private void SaveHistoryChoice(bool enabled){try{IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(HistoryPreferencePath)!);IO.File.WriteAllText(HistoryPreferencePath,enabled?"on":"off");}catch{}}
    private string ChatArchivePath=>IO.Path.Combine(IO.Path.GetDirectoryName(HistoryPath)!,"conversations-v1.dpapi");
    private void InitChatSessions(){
        restoringChat=true;
        try{
            var choice=HistoryChoice();archiveProtected=IO.File.Exists(ChatArchivePath);
            if(archiveProtected&&(choice=="on"||choice!="off"&&MessageBox.Show(this,"Restaurar suas conversas criptografadas neste computador e continuar salvando?","Nova",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)){
                if(new IO.FileInfo(ChatArchivePath).Length>32_000_000)throw new InvalidOperationException();
                var archive=JsonSerializer.Deserialize<ChatArchive>(ProtectedData.Unprotect(IO.File.ReadAllBytes(ChatArchivePath),null,DataProtectionScope.CurrentUser));
                if(archive?.Sessions!=null){foreach(var item in archive.Sessions.Where(v=>v!=null&&v.Id!=Guid.Empty&&v.Messages!=null).OrderByDescending(v=>v.Updated).DistinctBy(v=>v.Id).Take(30))chatSessions.Add(item with{Title=ChatSessionRules.Title(item.Title),Messages=CleanChatMessages(item.Messages)});activeChatId=archive.Active;archiveProtected=false;Memory.IsChecked=true;SaveHistoryChoice(true);}
            }else if(!IO.File.Exists(ChatArchivePath)&&IO.File.Exists(HistoryPath)&&MessageBox.Show(this,"Importar histórico antigo e protegê-lo com criptografia do Windows?","Nova",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes){
                if(new IO.FileInfo(HistoryPath).Length>8_000_000)throw new InvalidOperationException();
                var old=JsonSerializer.Deserialize<List<Message>>(IO.File.ReadAllText(HistoryPath))??new();
                var item=new ChatSession(Guid.NewGuid(),"Conversa anterior",DateTimeOffset.UtcNow,CleanChatMessages(old));chatSessions.Add(item);activeChatId=item.Id;Memory.IsChecked=true;
                if(PersistChatArchive()){IO.File.Delete(HistoryPath);SaveHistoryChoice(true);}
            }
        }catch{Status.Text="Não foi possível restaurar todo o histórico. A cópia existente foi preservada.";}
        finally{restoringChat=false;chatHistoryReady=true;}
        if(!IO.File.Exists(ChatArchivePath)&&!IO.File.Exists(HistoryPath)){if(HistoryChoice()=="on"){restoringChat=true;Memory.IsChecked=true;restoringChat=false;}else if(HistoryChoice()==""){bool yes=MessageBox.Show(this,"Deseja salvar suas conversas da Nova neste PC, protegidas pela conta do Windows? Você pode mudar isso em Privacidade.","Nova • histórico",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;restoringChat=true;Memory.IsChecked=yes;restoringChat=false;SaveHistoryChoice(yes);}}else if(HistoryChoice()==""&&Memory.IsChecked!=true)SaveHistoryChoice(false);
        var chosen=chatSessions.FirstOrDefault(v=>v.Id==activeChatId)??chatSessions.FirstOrDefault();if(chosen==null){chosen=MakeSession();chatSessions.Add(chosen);}ActivateSession(chosen);
    }
    private static List<Message> CleanChatMessages(IEnumerable<Message> items)=>items.Where(m=>m!=null&&(m.role is "user" or "assistant")&&m.content!=null).TakeLast(100).Select(m=>new Message(m.role,m.content.Length>20000?m.content[..20000]:m.content)).ToList();
    private static ChatSession MakeSession()=>new(Guid.NewGuid(),"Nova conversa",DateTimeOffset.UtcNow,new());
    private bool PersistChatArchive(){
        if(Memory.IsChecked!=true||archiveProtected)return false;
        try{var bytes=JsonSerializer.SerializeToUtf8Bytes(new ChatArchive(activeChatId,chatSessions.OrderByDescending(v=>v.Updated).Take(30).ToList()));if(bytes.Length>30_000_000)throw new InvalidOperationException();IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(ChatArchivePath)!);IO.File.WriteAllBytes(ChatArchivePath+".tmp",ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));IO.File.Move(ChatArchivePath+".tmp",ChatArchivePath,true);return true;}
        catch{if(!closed)Status.Text="Não foi possível salvar as conversas.";return false;}
    }
    private void SnapshotChatSession(){
        if(!chatHistoryReady||restoringChat)return;
        var index=chatSessions.FindIndex(v=>v.Id==activeChatId);if(index<0)return;var prev=chatSessions[index];var current=CleanChatMessages(messages);
        string title=prev.Title=="Nova conversa"&&current.FirstOrDefault(m=>m.role=="user") is Message first?ChatSessionRules.Title(first.content):prev.Title;
        if(!prev.Messages.SequenceEqual(current)||title!=prev.Title)chatSessions[index]=prev with{Title=title,Messages=current,Updated=DateTimeOffset.UtcNow};
        RefreshChatList();PersistChatArchive();
    }
    private void ActivateSession(ChatSession item){
        restoringChat=true;try{activeChatId=item.Id;messages.Clear();messages.AddRange(CleanChatMessages(item.Messages));Chat.Document.Blocks.Clear();ResetChatWelcome();ResetVisualMemory();codeAttachment=null;RemoveAttachmentCore();Input.Clear();foreach(var m in messages)Add(m.role=="user"?"Você":AssistantName,m.content);}finally{restoringChat=false;}
        RefreshChatList();ShowChat(this,new RoutedEventArgs());Input.Focus();
    }
    private void RefreshChatList(){if(ChatSessionList==null||ChatSearch==null)return;refreshingChatList=true;try{ChatSessionList.ItemsSource=chatSessions.Where(v=>ChatSessionRules.Matches(v.Title,ChatSearch.Text)).OrderByDescending(v=>v.Updated).ToArray();ChatSessionList.SelectedItem=ChatSessionList.Items.Cast<ChatSession>().FirstOrDefault(v=>v.Id==activeChatId);CurrentChatTitle.Text=chatSessions.FirstOrDefault(v=>v.Id==activeChatId)?.Title??"Nova conversa";HistoryRestoreButton.Visibility=archiveProtected?Visibility.Visible:Visibility.Collapsed;HistoryState.Text=chatSessions.Count+" conversa(s) • "+(Memory.IsChecked==true&&!archiveProtected?"salvas neste PC":archiveProtected?"histórico salvo disponível":"somente nesta sessão");}finally{refreshingChatList=false;}}
    private bool CanSwitchChat(){if(busy||listening||conversation||localFreeTalk||localLoading){Status.Text="Encerre a conversa por voz ou a consulta antes de trocar de chat.";return false;}return string.IsNullOrWhiteSpace(Input.Text)&&codeAttachment==null&&chatAttachment==null||MessageBox.Show(this,"Descartar a mensagem ainda não enviada e seus anexos?","Nova",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}
    private void FilterChatSessions(object sender,TextChangedEventArgs e){if(chatHistoryReady)RefreshChatList();}
    private void SelectChatSession(object sender,SelectionChangedEventArgs e){if(!chatHistoryReady||refreshingChatList||ChatSessionList.SelectedItem is not ChatSession selected||selected.Id==activeChatId)return;if(!CanSwitchChat()){RefreshChatList();return;}SnapshotChatSession();ActivateSession(selected);PersistChatArchive();}
    private void NewChatSession(object sender,RoutedEventArgs e){if(!CanSwitchChat())return;SnapshotChatSession();if(chatSessions.Count>=30){MessageBox.Show(this,"Limite de 30 conversas. Exclua uma antes de criar outra.","Nova",MessageBoxButton.OK,MessageBoxImage.Information);return;}var item=MakeSession();chatSessions.Add(item);ChatSearch.Clear();ActivateSession(item);PersistChatArchive();}
    private void RenameChatSession(object sender,RoutedEventArgs e){if(busy)return;var index=chatSessions.FindIndex(v=>v.Id==activeChatId);if(index<0)return;var w=new Window{Owner=this,Title="Renomear conversa",Width=400,Height=170,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground,ResizeMode=ResizeMode.NoResize};var panel=new StackPanel{Margin=new Thickness(16)};var input=new TextBox{Text=chatSessions[index].Title,MaxLength=80};var ok=new Button{Content="Salvar",IsDefault=true};ok.Click+=(_,_)=>w.DialogResult=true;panel.Children.Add(input);panel.Children.Add(ok);w.Content=panel;if(w.ShowDialog()!=true)return;chatSessions[index]=chatSessions[index] with{Title=ChatSessionRules.Title(input.Text)};RefreshChatList();PersistChatArchive();}
    private void DeleteChatSession(object sender,RoutedEventArgs e){if(!CanSwitchChat()||MessageBox.Show(this,"Excluir esta conversa?","Nova",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;chatSessions.RemoveAll(v=>v.Id==activeChatId);var next=chatSessions.OrderByDescending(v=>v.Updated).FirstOrDefault();if(next==null){next=MakeSession();chatSessions.Add(next);}ActivateSession(next);PersistChatArchive();if(Memory.IsChecked!=true&&IO.File.Exists(ChatArchivePath))Status.Text="Conversa removida da sessão; cópia antiga permanece. Use Apagar todo o histórico.";}
    private void ClearAllChatSessions(){if(!CanSwitchChat()||MessageBox.Show(this,"Apagar todas as conversas desta sessão e os arquivos de histórico deste PC?","Nova",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;try{IO.File.Delete(ChatArchivePath);IO.File.Delete(ChatArchivePath+".tmp");IO.File.Delete(HistoryPath);}catch{Status.Text="Não foi possível apagar todos os arquivos de histórico.";return;}archiveProtected=false;chatSessions.Clear();var item=MakeSession();chatSessions.Add(item);ActivateSession(item);Status.Text="Histórico apagado.";}
    private void DuplicateChatSession(object sender,RoutedEventArgs e){
        if(!CanSwitchChat()||chatSessions.Count>=30)return;SnapshotChatSession();var old=chatSessions.FirstOrDefault(v=>v.Id==activeChatId);if(old==null)return;
        var copy=new ChatSession(Guid.NewGuid(),ChatSessionRules.Title(old.Title+" (cópia)"),DateTimeOffset.UtcNow,CleanChatMessages(old.Messages));chatSessions.Add(copy);ChatSearch.Clear();ActivateSession(copy);PersistChatArchive();
    }
    private void RestoreSavedHistory(object sender,RoutedEventArgs e){
        if(!CanSwitchChat()||!IO.File.Exists(ChatArchivePath))return;
        if(MessageBox.Show(this,"Restaurar as conversas salvas e substituir as conversas abertas desta sessão?","Nova",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        try{
            if(new IO.FileInfo(ChatArchivePath).Length>32_000_000)throw new InvalidOperationException();
            var archive=JsonSerializer.Deserialize<ChatArchive>(ProtectedData.Unprotect(IO.File.ReadAllBytes(ChatArchivePath),null,DataProtectionScope.CurrentUser))??throw new InvalidOperationException();
            var restored=archive.Sessions.Where(v=>v!=null&&v.Id!=Guid.Empty&&v.Messages!=null).OrderByDescending(v=>v.Updated).DistinctBy(v=>v.Id).Take(30).Select(v=>v with{Title=ChatSessionRules.Title(v.Title),Messages=CleanChatMessages(v.Messages)}).ToList();
            chatSessions.Clear();chatSessions.AddRange(restored);var chosen=chatSessions.FirstOrDefault(v=>v.Id==archive.Active)??chatSessions.FirstOrDefault();if(chosen==null){chosen=MakeSession();chatSessions.Add(chosen);}
            restoringChat=true;archiveProtected=false;Memory.IsChecked=true;restoringChat=false;SaveHistoryChoice(true);ChatSearch.Clear();ActivateSession(chosen);
        }catch{Status.Text="Não foi possível restaurar o histórico. A cópia não foi apagada.";}finally{restoringChat=false;}
    }
    private void ChatHistoryChanged(object sender,RoutedEventArgs e){
        if(!chatHistoryReady||restoringChat)return;
        if(Memory.IsChecked==true&&archiveProtected){restoringChat=true;Memory.IsChecked=false;restoringChat=false;MessageBox.Show(this,"Há um histórico salvo. Use Restaurar histórico salvo ou Apagar todo o histórico antes de iniciar um novo arquivo.");RefreshChatList();return;}
        SaveHistoryChoice(Memory.IsChecked==true);if(Memory.IsChecked==true)SnapshotChatSession();else{archiveProtected=IO.File.Exists(ChatArchivePath);RefreshChatList();}
    }
}
