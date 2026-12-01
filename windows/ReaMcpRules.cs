using System.Text.Json;
namespace NovaCompanion;
internal static class ReaMcpRules {
    internal const string Version="7.0.0";
    internal static readonly string[] ToolNames={"inspect_managed_artifact","inspect_managed_native_boundaries","inspect_artifact"};
    internal static bool AllowedTool(string name)=>ToolNames.Contains(name,StringComparer.Ordinal);
    internal static bool AllowedExtension(string tool,string extension)=>AllowedTool(tool)&&(tool=="inspect_artifact"?new[]{".zip",".apk",".jar",".exe",".dll"}:new[]{".exe",".dll"}).Contains(extension,StringComparer.OrdinalIgnoreCase);
    internal static object Arguments(string tool,string path){
        if(!AllowedTool(tool)||!AllowedExtension(tool,System.IO.Path.GetExtension(path))||!System.IO.Path.IsPathFullyQualified(path))throw new InvalidOperationException("Alvo ou ferramenta não autorizados.");
        var args=new Dictionary<string,object>{{"path",path}};
        if(tool!="inspect_managed_native_boundaries")args["detail"]="summary";
        return args;
    }
    internal static bool HasTool(JsonElement result,string name){
        if(!AllowedTool(name)||!result.TryGetProperty("tools",out var tools)||tools.ValueKind!=JsonValueKind.Array)return false;
        return tools.EnumerateArray().Any(t=>t.TryGetProperty("name",out var n)&&n.GetString()==name&&t.TryGetProperty("inputSchema",out var schema)&&schema.TryGetProperty("properties",out var props)&&props.TryGetProperty("path",out _));
    }
}
