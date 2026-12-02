using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Text.RegularExpressions;
using System.Diagnostics;
namespace NovaCompanion;
public partial class MainWindow {
    private static readonly Regex SourceUrl=new(@"https?://[^\s<>]+",RegexOptions.IgnoreCase|RegexOptions.Compiled);
    private void AddReadableText(Paragraph paragraph,string text,bool allowLinks){
        if(!allowLinks){paragraph.Inlines.Add(new Run(text));return;}
        if(!text.Contains("```")){
            text=Regex.Replace(text,@"(?m)^[ \t]*#{1,6}[ \t]+(.+)$","**$1**");
            text=Regex.Replace(text,@"(?m)^[ \t]*[-*+][ \t]+","• ");
            text=Regex.Replace(text,@"(?m)^[ \t]*(?:[-*_][ \t]*){3,}\r?$","");
        }
        int offset=0;
        foreach(Match match in SourceUrl.Matches(text)){
            AddStyledText(paragraph,text[offset..match.Index]);
            var raw=match.Value.TrimEnd('.',',',';',')',']');
            if(allowLinks&&Uri.TryCreate(raw,UriKind.Absolute,out var uri)&&WebIntentRules.Resolve(uri.AbsoluteUri)!=null){
                var host=uri.IdnHost;
                var link=new Hyperlink(new Run("Abrir fonte · "+host)){NavigateUri=uri,ToolTip=uri.AbsoluteUri};link.SetResourceReference(TextElement.ForegroundProperty,"Nova.Fg.Accent");
                link.RequestNavigate+=(_,e)=>{e.Handled=true;if(MessageBox.Show(this,"Abrir este endereço no navegador?\n"+e.Uri.AbsoluteUri,"Nova • fonte externa",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)try{Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri){UseShellExecute=true});}catch{Status.Text="Não foi possível abrir a fonte.";}};
                paragraph.Inlines.Add(link);
            }else if(!allowLinks)paragraph.Inlines.Add(new Run(match.Value));
            else paragraph.Inlines.Add(new Run("[endereço não disponível]"));
            if(allowLinks&&raw.Length<match.Length)paragraph.Inlines.Add(new Run(match.Value[raw.Length..]));
            offset=match.Index+match.Length;
        }
        AddStyledText(paragraph,text[offset..]);
    }
    private static void AddStyledText(Paragraph p,string text){
        foreach(var part in Regex.Split(text,@"(\*\*[^*\r\n]+\*\*)")){
            if(part.StartsWith("**")&&part.EndsWith("**")&&part.Length>4)p.Inlines.Add(new Bold(new Run(part[2..^2])));
            else if(part.Length>0)p.Inlines.Add(new Run(part));
        }
    }
    private static string SpokenText(string answer)=>SourceUrl.Replace(Regex.Replace(answer,@"(?s)```.*?```"," Código disponível no chat. "),"").Replace("**","").Replace("`","").Trim();
}