using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace NovaCompanion;

public partial class MainWindow
{
    private WebView2? avatar;
    private bool avatarLoaded;
    private string avatarMood = "idle";
    private double speechLevel;

    private void StartAvatar(object sender, RoutedEventArgs e) => _ = LoadAvatar();

    private async Task LoadAvatar()
    {
        if (avatar != null) return;
        AvatarRetry.Visibility = Visibility.Collapsed;
        AvatarHint.Text = "Carregando NOVA 3D…";
        var model = Path.Combine(AppContext.BaseDirectory, "avatar-pack", "model.vrm");
        if (!File.Exists(model) || !File.Exists(Path.Combine(AvatarBrowser.Assets, "index.html")))
        {
            ShowAvatarError("Arquivos 3D ausentes. Reinstale o NOVA Voice.");
            return;
        }

        try
        {
            var view = new WebView2
            {
                Focusable = false, AllowExternalDrop = false,
                DefaultBackgroundColor = System.Drawing.Color.FromArgb(38, 35, 56)
            };
            avatar = view;
            AvatarHost.Child = view;
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Data, "avatar3d", "browser"));
            if (avatar != view) return;
            await view.EnsureCoreWebView2Async(env);
            if (avatar != view) return;
            var core = view.CoreWebView2;
            AvatarBrowser.Configure(core, env, () => model);
            void Failed() => Dispatcher.InvokeAsync(() =>
            {
                if (avatar == view) ShowAvatarError("NOVA 3D indisponível. A conversa continua funcionando.");
            });
            core.ProcessFailed += (_, _) => Failed();
            core.NavigationCompleted += (_, args) => { if (!args.IsSuccess) Failed(); };
            core.WebMessageReceived += (_, args) =>
            {
                if (avatar != view || args.Source != AvatarBrowser.Page) return;
                try
                {
                    using var message = JsonDocument.Parse(args.WebMessageAsJson);
                    switch (message.RootElement.GetProperty("type").GetString())
                    {
                        case "ready":
                            core.PostWebMessageAsJson("""{"type":"load"}""");
                            break;
                        case "loaded":
                            avatarLoaded = true;
                            AvatarHint.Text = "";
                            SendAvatarState();
                            break;
                        case "error":
                            Failed();
                            break;
                    }
                }
                catch { Failed(); }
            };
            core.Navigate(AvatarBrowser.Page);
            await Task.Delay(TimeSpan.FromSeconds(25));
            if (avatar == view && !avatarLoaded) Failed();
        }
        catch
        {
            ShowAvatarError("Não foi possível iniciar o 3D. Verifique o WebView2 Runtime.");
        }
    }

    private void ShowAvatarError(string text)
    {
        DisposeAvatar();
        AvatarHint.Text = text;
        AvatarRetry.Visibility = Visibility.Visible;
    }

    private void DisposeAvatar()
    {
        var view = avatar;
        avatar = null;
        avatarLoaded = false;
        AvatarHost.Child = null;
        view?.Dispose();
    }

    private void SetAvatarMood(string mood)
    {
        avatarMood = mood;
        speechLevel = 0;
        SendAvatarState();
    }

    private void OnSpeechLevel(CancellationTokenSource job, double level)
    {
        // Audio callbacks run on the playback thread and may arrive after interruption.
        Dispatcher.InvokeAsync(() =>
        {
            if (job != response || avatarMood != "speaking") return;
            speechLevel = Math.Round(level, 3);
            SendAvatarState();
        });
    }

    private void SendAvatarState()
    {
        if (!avatarLoaded || avatar == null) return;
        try
        {
            avatar.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new
            {
                type = "state", mood = avatarMood, level = speechLevel,
                motion = SystemParameters.ClientAreaAnimation, paused = WindowState == WindowState.Minimized
            }));
        }
        catch { ShowAvatarError("A conexão com a personagem foi interrompida."); }
    }
}
