namespace NovaCompanion;
internal static class NovaSecurityRules{
    internal const int CredentialLimit=2_000_000;
    internal const int HistoryLimit=32_000_000;
    internal static bool SafeImageDimensions(int width,int height)=>width>0&&height>0&&width<=8192&&height<=8192&&(long)width*height<=24_000_000;
    private static readonly HashSet<string> OsEnvironment=new(new[]{"PATH","SystemRoot","WINDIR","TEMP","TMP","USERPROFILE","APPDATA","LOCALAPPDATA","ProgramFiles","ProgramFiles(x86)","ProgramW6432","ProgramData","HOMEDRIVE","HOMEPATH","COMSPEC","PATHEXT","PROCESSOR_ARCHITECTURE","NUMBER_OF_PROCESSORS","USERNAME","OS","SYSTEMDRIVE"},StringComparer.OrdinalIgnoreCase);
    internal static bool AllowedEnvironment(string key)=>OsEnvironment.Contains(key);
    internal static bool ValidOAuthCode(string? code)=>!string.IsNullOrWhiteSpace(code)&&code.Length<=8192&&!code.Any(char.IsControl);
    internal static bool FixedState(string? actual,string expected)=>actual!=null&&actual.Length==expected.Length&&System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes(actual),System.Text.Encoding.UTF8.GetBytes(expected));
}
