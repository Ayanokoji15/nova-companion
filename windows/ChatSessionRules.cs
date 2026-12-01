namespace NovaCompanion;
internal static class ChatSessionRules {
    internal static string Title(string? value){var s=string.Join(" ",(value??"").Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries));return s.Length==0?"Nova conversa":s.Length>70?s[..67]+"…":s;}
    internal static bool Matches(string title,string? query)=>string.IsNullOrWhiteSpace(query)||title.Contains(query.Trim(),StringComparison.CurrentCultureIgnoreCase);
    internal static bool TextExtension(string ext)=>new[]{".txt",".md",".csv",".json",".xml",".html",".css",".js",".ts",".cs",".py",".sql",".java",".cpp",".c",".h",".pas",".log",".pdf",".docx"}.Contains(ext,StringComparer.OrdinalIgnoreCase);
    internal static bool ImageExtension(string ext)=>new[]{".png",".jpg",".jpeg"}.Contains(ext,StringComparer.OrdinalIgnoreCase);
}
