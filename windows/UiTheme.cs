using System.Windows;
using IO=System.IO;
namespace NovaCompanion;
// Tema visual da Nova. Escuro é o padrão; "system" segue o Windows. Guarda só a escolha (sem dados pessoais).
public static class UiTheme
{
    public const string Dark="dark",Light="light",FollowWindows="system";
    private static readonly string PathFile=IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovaCompanion","ui-theme.txt");
    public static string Mode{get;private set;}=Dark;
    public static string Normalize(string? mode)=>mode is Light or FollowWindows?mode:Dark;
    public static void ApplySaved()
    {
        var mode=Dark;
        try{if(IO.File.Exists(PathFile))mode=Normalize(IO.File.ReadAllText(PathFile).Trim());}catch{}
        Apply(mode,false);
    }
    public static void Apply(string? mode,bool save=true)
    {
        Mode=Normalize(mode);
        var light=Mode==Light||(Mode==FollowWindows&&SystemUsesLight());
        var uri=new Uri(light?"Themes/NovaLight.xaml":"Themes/NovaDark.xaml",UriKind.Relative);
        var merged=Application.Current.Resources.MergedDictionaries;
        var next=new ResourceDictionary{Source=uri};
        if(merged.Count>0)merged[0]=next;else merged.Add(next);
        if(!save)return;
        try{IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(PathFile)!);NovaPreferenceFile.WriteAllText(PathFile,Mode);}catch{}
    }
    private static bool SystemUsesLight()
    {
        try{return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0) is int v&&v==1;}
        catch{return false;}
    }
}
