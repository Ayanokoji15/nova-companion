using System.Windows;
using System.Windows.Controls;
namespace NovaCompanion;
public partial class CodeIdeWindow{
    private readonly Dictionary<DependencyObject,string> codeOriginals=new();
    internal void LocalizeCode(Func<string,string> translate){
        void Walk(DependencyObject n){
            if(n is TextBlock t&&!System.Windows.Data.BindingOperations.IsDataBound(t,TextBlock.TextProperty)&&t!=ProjectTitle&&t!=Breadcrumb&&t!=IdeStatus&&t!=AiLabel&&t!=CursorStatus){if(!codeOriginals.ContainsKey(t))codeOriginals[t]=t.Text;t.Text=translate(codeOriginals[t]);}
            else if(n is Button b&&b.Content is string s){if(!codeOriginals.ContainsKey(b))codeOriginals[b]=s;b.Content=translate(codeOriginals[b]);}
            foreach(var child in LogicalTreeHelper.GetChildren(n).OfType<DependencyObject>())Walk(child);
        }
        Walk(this);
    }
}
