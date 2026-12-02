using System.Windows;
using IO=System.IO;
namespace NovaCompanion;
// Diagnóstico: guarda o fim da saída do último comando autorizado e, se falhou, oferece levar o erro ao agente.
// Nada é enviado automaticamente: o texto vai para o campo do agente, o usuário revisa, e "Trabalhar no projeto" ainda pede o contexto.
public partial class CodeIdeWindow
{
    private const int TailLimit=6000;
    private string lastCommandText="",lastCommandTail="";
    private int lastExitCode=-1;
    private void BeginCommandCapture(string exe,string[] args)
    {
        lastCommandText=IO.Path.GetFileName(exe)+" "+string.Join(" ",args.Select(a=>a.Contains(' ')?"\""+a+"\"":a));
        lastCommandTail="";lastExitCode=-1;
        FixErrorButton.Visibility=Visibility.Collapsed;
    }
    private void CaptureCommandText(char[] buffer,int count)
    {
        lastCommandTail+=new string(buffer,0,count);
        if(lastCommandTail.Length>TailLimit)lastCommandTail=lastCommandTail[^TailLimit..];
    }
    private void UpdateFixButton()
    {
        FixErrorButton.Visibility=lastExitCode>0&&lastCommandTail.Length>0?Visibility.Visible:Visibility.Collapsed;
    }
    private void FixCommandError(object sender,RoutedEventArgs e)
    {
        if(working||lastExitCode<=0)return;
        if(root!=null)lastCommandTail=lastCommandTail.Replace(root,"<projeto>",StringComparison.OrdinalIgnoreCase);
        AgentInput.Text="O comando \""+lastCommandText+"\" terminou com erro "+lastExitCode+". Diagnostique a causa e proponha a correção mínima nos arquivos do projeto.\n\nSaída (últimas linhas):\n"+lastCommandTail.Trim();
        AgentInput.Focus();
        IdeStatus.Text="Revise o texto (pode conter dados privados) e use Trabalhar no projeto para gerar a correção.";
    }
}
