namespace NovaCompanion;
internal static class UniversalApiRules {
    internal static bool ValidEndpoint(string? value){
        if(string.IsNullOrWhiteSpace(value)||value.Length>1500||!Uri.TryCreate(value,UriKind.Absolute,out var u)||!string.IsNullOrEmpty(u.UserInfo)||!string.IsNullOrEmpty(u.Query)||!string.IsNullOrEmpty(u.Fragment))return false;
        if(u.Scheme!="https"&&!(u.Scheme=="http"&&u.IsLoopback))return false;
        return u.AbsolutePath.EndsWith("/chat/completions",StringComparison.Ordinal)&&!string.IsNullOrEmpty(u.Host);
    }
}
