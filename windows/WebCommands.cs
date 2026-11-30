using System.Windows;
using System.Diagnostics;
namespace NovaCompanion;
public partial class MainWindow {
    // Follow-ups are session-only and expire. They never authorize a navigation without confirmation.
    private DateTimeOffset websiteClarificationUntil=DateTimeOffset.MinValue;
    private string? lastSearchQuery;
    private int webCancelGeneration;
    private string? WebsiteIntent(string text){
        var result=WebIntentRules.Website(text);
        if(result!=null){websiteClarificationUntil=result.Length==0?DateTimeOffset.UtcNow.AddMinutes(2):DateTimeOffset.MinValue;return result;}
        if(DateTimeOffset.UtcNow<websiteClarificationUntil){
            websiteClarificationUntil=DateTimeOffset.MinValue;
            var resolved=WebIntentRules.Followup(text);
            if(resolved!=null)return resolved;
        }
        return null;
    }
    private string OpenWebsiteConfirmed(string url){
        if(string.IsNullOrEmpty(url))return "Qual site você quer abrir? Diga apenas o nome ou endereço HTTPS. Exemplo: ChatGPT.";
        if(WebSearch.IsChecked!=true)return "Ative Pesquisa na internet nas configurações.";
        if(!JarvisAllowed)return "Ative as automações locais em Nova JARVIS para abrir o navegador.";
        var safe=WebIntentRules.Resolve(url);if(safe==null)return "Endereço HTTPS não reconhecido.";
        if(MessageBox.Show(this,"Abrir no navegador padrão?\n"+safe,"Nova • navegador",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return "Abertura cancelada.";
        if(!JarvisAllowed)return "Automação interrompida.";
        try{Process.Start(new ProcessStartInfo(safe){UseShellExecute=true});return "Solicitei a abertura de "+safe+" no navegador padrão.";}catch{return "O Windows não conseguiu abrir o navegador.";}
    }
    private async Task<string> HandleWebSearch(string query,bool browser){
        if(WebSearch.IsChecked!=true)return "Pesquisa externa desativada. Ative Pesquisa na internet nas configurações.";
        if(WebIntentRules.IsReference(query)){
            if(string.IsNullOrWhiteSpace(lastSearchQuery))return "Qual assunto você quer pesquisar?";
            query=lastSearchQuery;
        }
        if(string.IsNullOrWhiteSpace(query)||query.Length>250)return "Informe um assunto de até 250 caracteres.";
        lastSearchQuery=query;
        if(browser)return OpenWebsiteConfirmed(WebIntentRules.GoogleSearch(query));
        return await SearchPublic(query);
    }
}