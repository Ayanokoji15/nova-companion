using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;

namespace NovaCompanion;

internal static class AvatarBrowser
{
    public const string Page = "https://nova-avatar.local/index.html";
    public static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "avatar3d");

    // Both editions serve only the renderer and their current local model.
    public static void Configure(CoreWebView2 core, CoreWebView2Environment env, Func<string?> selectedModel)
    {
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
        core.WebResourceRequested += (_, e) =>
        {
            var url = e.Request.Uri;
            if (url.StartsWith("blob:", StringComparison.Ordinal) || url.StartsWith("data:", StringComparison.Ordinal)) return;
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
                uri.Host == "nova-avatar.local" && uri.Port == 443)
            {
                var path = uri.AbsolutePath;
                try
                {
                    if (path == "/model.vrm")
                    {
                        var file = selectedModel() ?? throw new FileNotFoundException();
                        if (new FileInfo(file).Length is < 20 or > 100 * 1024 * 1024) throw new InvalidDataException();
                        e.Response = Serve(file, "application/octet-stream");
                        return;
                    }
                    if (path == "/index.html" || Regex.IsMatch(path, @"^/assets/[A-Za-z0-9_-][A-Za-z0-9._-]*\.(js|css)$"))
                    {
                        var mime = Path.GetExtension(path) switch
                        {
                            ".js" => "text/javascript", ".css" => "text/css", _ => "text/html"
                        };
                        e.Response = Serve(Path.Combine(Assets, path.TrimStart('/')), mime + "; charset=utf-8");
                        return;
                    }
                }
                catch
                {
                    e.Response = env.CreateWebResourceResponse(null, 404, "Not found", "");
                    return;
                }
            }
            e.Response = env.CreateWebResourceResponse(null, 403, "Blocked", "");
        };
        core.NavigationStarting += (_, e) => e.Cancel = e.Uri != Page;
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
        core.DownloadStarting += (_, e) => e.Cancel = true;

        CoreWebView2WebResourceResponse Serve(string file, string mime) =>
            env.CreateWebResourceResponse(File.OpenRead(file), 200, "OK", "Content-Type: " + mime + "\r\nCache-Control: no-store");
    }
}
