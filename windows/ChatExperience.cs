using System.Windows;
namespace NovaCompanion;
public partial class MainWindow {
    private string lastNovaReply="";
    private bool sidebarHidden;
    private void ResetChatWelcome(){lastNovaReply="";ChatWelcome.Visibility=Visibility.Visible;Chat.Visibility=Visibility.Collapsed;}
    private void ToggleChatSidebar(object sender,RoutedEventArgs e){sidebarHidden=!sidebarHidden;RestoreChatSidebar();}
    private void RestoreChatSidebar(){if(SidebarColumn==null||CompanionSidebar==null)return;bool hide=sidebarHidden&&ChatPage.Visibility==Visibility.Visible;SidebarColumn.Width=new GridLength(hide?0:228);CompanionSidebar.Visibility=hide?Visibility.Collapsed:Visibility.Visible;}
    private void SetChatPending(bool pending){if(closed)return;ChatSendButton.IsEnabled=!pending;ChatSessionList.IsEnabled=!pending;ChatCancelButton.Visibility=pending?Visibility.Visible:Visibility.Collapsed;}
    private void CancelChatTurn(object sender,RoutedEventArgs e){if(!busy)return;webCancelGeneration++;CancelAiTransport();CancelPublicSearch();CancelAccountRequests();visionCancel?.Cancel();jarvisJob?.Cancel();discardAudio=true;Status.Text="Cancelamento solicitado.";}
    private void CopyLastNovaReply(object sender,RoutedEventArgs e){if(string.IsNullOrEmpty(lastNovaReply))return;try{Clipboard.SetText(lastNovaReply);Status.Text="Resposta copiada.";}catch{Status.Text="Não foi possível copiar.";} }
}
