using System.Windows;
using System.Windows.Input;
using System.Speech.Synthesis;
using System.Diagnostics;
using System.Globalization;
namespace NovaCompanion;
public partial class MainWindow : Window
{
    private SpeechSynthesizer? speech;
    public MainWindow()
    {
        InitializeComponent();
        try { speech = new SpeechSynthesizer(); } catch { }
        Add("Nova", "Olá! Estou no modo offline. Digite ajuda para ver meus comandos.");
    }
    private void Add(string name,string text){Chat.AppendText(name+": "+text+Environment.NewLine+Environment.NewLine);Chat.ScrollToEnd();}
    private void Send(object sender,RoutedEventArgs e)=>Submit();
    private void InputKey(object sender,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;Submit();}}
    private void Submit(){var text=Input.Text.Trim();if(text.Length==0)return;Input.Clear();Add("Você",text);var answer=Respond(text);Add("Nova",answer);if(Voice.IsChecked==true)try{speech?.SpeakAsyncCancelAll();speech?.SpeakAsync(answer);}catch{Add("Sistema","Voz indisponível neste dispositivo.");}}
    private static string Respond(string text)
    {
        var cmd=text.Trim().ToLowerInvariant();
        if(cmd=="ajuda")return "Comandos: hora, data, calc 2+3, abrir calculadora, abrir bloco de notas.";
        if(cmd=="hora"||cmd=="que horas são?")return "Agora são "+DateTime.Now.ToString("HH:mm");
        if(cmd=="data")return "Hoje é "+DateTime.Now.ToString("dd/MM/yyyy");
        if(cmd.StartsWith("calc "))return Calculate(cmd[5..]);
        if(cmd is "abrir calculadora" or "abrir bloco de notas"){try{Process.Start(new ProcessStartInfo(cmd=="abrir calculadora"?"calc.exe":"notepad.exe"){UseShellExecute=true});return "Aplicativo aberto.";}catch{return "Não consegui abrir o aplicativo.";}}
        return "Comando não reconhecido no modo offline. Digite ajuda.";
    }
    private static string Calculate(string s)
    {
        var m=System.Text.RegularExpressions.Regex.Match(s,@"^\s*(-?\d+(?:[.,]\d+)?)\s*([+\-*/])\s*(-?\d+(?:[.,]\d+)?)\s*$");
        if(!m.Success)return "Use dois números e um operador, por exemplo calc 5*3.";
        if(!double.TryParse(m.Groups[1].Value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out var a)||!double.TryParse(m.Groups[3].Value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out var b))return "Número inválido.";
        if(m.Groups[2].Value=="/"&&b==0)return "Não é possível dividir por zero.";
        double r=m.Groups[2].Value switch {"+"=>a+b,"-"=>a-b,"*"=>a*b,_=>a/b};return double.IsFinite(r)?r.ToString(CultureInfo.GetCultureInfo("pt-BR")):"Resultado fora do limite.";
    }
    protected override void OnClosed(EventArgs e){speech?.Dispose();base.OnClosed(e);}
}