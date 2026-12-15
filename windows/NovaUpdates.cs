using System.Windows;
using System.Net.Http;
using System.Text.Json;
using System.Diagnostics;
using IO=System.IO;
namespace NovaCompanion;
public partial class MainWindow {
    private const string ReleasePage="https://nova-companion-nova-labs11.vercel.app/#download";
    private static readonly HttpClient updateHttp=new(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(10),MaxResponseContentBufferSize=1_000_000};
    private bool updateReady,checkingUpdate;
    private string UpdatePreferencePath=>IO.Path.Combine(IO.Path.GetDirectoryName(PreferencesPath)!,"updates-enabled.txt");
    private void LoadUpdatePreference(){try{AutoUpdateCheck.IsChecked=IO.File.Exists(UpdatePreferencePath)&&IO.File.ReadAllText(UpdatePreferencePath)=="1";}catch{}updateReady=true;if(AutoUpdateCheck.IsChecked==true)_=CheckUpdateCore();}
    private void UpdatePreferenceChanged(object sender,RoutedEventArgs e){if(!updateReady)return;try{IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(UpdatePreferencePath)!);NovaPreferenceFile.WriteAllText(UpdatePreferencePath,AutoUpdateCheck.IsChecked==true?"1":"0");}catch{UpdateStatus.Text="Não foi possível salvar preferência.";}}
    private async void CheckNovaUpdate(object sender,RoutedEventArgs e)=>await CheckUpdateCore();
    private async Task CheckUpdateCore(){
        if(checkingUpdate||closed)return;checkingUpdate=true;UpdateStatus.Text="Verificando versões publicadas...";
        try{
            using var req=new HttpRequestMessage(HttpMethod.Get,"https://api.github.com/repos/Ayanokoji15/nova-companion/releases/latest");req.Headers.UserAgent.ParseAdd("NovaCompanion/"+App.ProductVersion);
            using var res=await updateHttp.SendAsync(req);
            if(closed)return;
            if(res.StatusCode==System.Net.HttpStatusCode.NotFound){UpdateStatus.Text="Nenhuma release estável publicada no GitHub. Abra o site oficial para conferir versões de teste disponíveis.";return;}
            res.EnsureSuccessStatusCode();using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync());var tag=doc.RootElement.GetProperty("tag_name").GetString()??"";
            if(!Version.TryParse(tag.TrimStart('v'),out var latest))throw new InvalidOperationException();
            var current=typeof(MainWindow).Assembly.GetName().Version??new Version(0,9,35);
            var normalizedLatest=new Version(latest.Major,latest.Minor,Math.Max(0,latest.Build),Math.Max(0,latest.Revision));
            var normalizedCurrent=new Version(current.Major,current.Minor,Math.Max(0,current.Build),Math.Max(0,current.Revision));
            var info=typeof(MainWindow).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute),false).OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion??"";
            bool newer=normalizedLatest>normalizedCurrent||(normalizedLatest==normalizedCurrent&&info.Split('+')[0].Contains('-'));
            UpdateStatus.Text=newer?"Nova versão publicada: "+tag+". Abra a página de versões e confira o instalador oficial.":"Você está na versão atual ou mais recente que a release pública.";
            if(newer)Status.Text="Atualização disponível: "+tag;
        }catch{if(!closed)UpdateStatus.Text="Não foi possível verificar atualizações. Nenhuma instalação foi iniciada.";}finally{checkingUpdate=false;}
    }
    private void OpenNovaReleases(object sender,RoutedEventArgs e){try{Process.Start(new ProcessStartInfo(ReleasePage){UseShellExecute=true});}catch{UpdateStatus.Text="Abra nova-companion-nova-labs11.vercel.app no navegador.";}}
}
