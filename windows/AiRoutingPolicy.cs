namespace NovaCompanion;
internal static class AiRoutingPolicy {
    internal const int DefaultModel=2;
    internal static int RestoreModel(int selected,bool defaultApplied)=>selected<0||selected>20||(!defaultApplied&&selected<=1)?DefaultModel:selected;
    internal static bool IsPaid(int index)=>(index>=6&&index<=10)||index is 19 or 20;
    internal static int[] Chain(int selected)=>selected==2?new[]{4,3,11,14,15,12,1,0,16,18,17,5}:selected>=0&&selected<=20?new[]{selected}:Array.Empty<int>();
    internal static bool IsFreeOnline(int index)=>index is 0 or 1 or 3 or 4 or 11 or 12 or 14 or 15 or 16 or 17 or 18;
    internal static int[] SmartChain(int selected,bool fallback)=>selected==2?Chain(2):fallback&&IsFreeOnline(selected)?new[]{selected}.Concat(Chain(2).Where(i=>i!=selected)).ToArray():Chain(selected);
    internal static bool FreeRouterModel(string id)=>id=="openrouter/free"||id.EndsWith(":free",StringComparison.Ordinal);
    internal static int RequestLimit(string value)=>int.TryParse(value,out var n)?Math.Clamp(n,0,30):0;
    internal static bool CanSendPaid(int index,int attempted,int limit,bool confirmed)=>IsPaid(index)&&attempted>=0&&attempted<Math.Clamp(limit,0,30)&&confirmed;
}