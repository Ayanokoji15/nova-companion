using System.Text.Json;
namespace NovaCompanion;
internal sealed record McpToolInfo(string Name,string Description,string Schema){public override string ToString()=>Name;}
internal static class McpHubRules {
    internal static bool SupportedProtocol(string? value)=>value is "2024-11-05" or "2025-03-26" or "2025-06-18" or "2025-11-25";
    internal static bool ParseArgs(string text,out string[] args){
        args=Array.Empty<string>();if(text.Length>12000)return false;
        try{var items=JsonSerializer.Deserialize<string[]>(text);if(items==null||items.Length>40||items.Any(v=>v==null||v.Length>2048||v.Contains('\0')))return false;args=items;return true;}catch{return false;}
    }
    internal static bool ParseObject(string text,out JsonElement args){
        args=default;if(text.Length>32000)return false;
        try{using var doc=JsonDocument.Parse(text,new JsonDocumentOptions{MaxDepth=32});if(doc.RootElement.ValueKind!=JsonValueKind.Object)return false;args=doc.RootElement.Clone();return true;}catch{return false;}
    }
}
