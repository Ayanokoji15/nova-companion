namespace NovaCompanion;
internal static class AiRoutingPolicy {
    internal static bool IsPaid(int index)=>index>=6&&index<=10;
    internal static int[] Chain(int selected)=>selected==2?new[]{0,3,4,5}:selected>=0&&selected<=10?new[]{selected}:Array.Empty<int>();
    internal static int RequestLimit(string value)=>int.TryParse(value,out var n)?Math.Clamp(n,0,30):0;
    internal static bool CanSendPaid(int index,int attempted,int limit,bool confirmed)=>IsPaid(index)&&attempted>=0&&attempted<Math.Clamp(limit,0,30)&&confirmed;
}