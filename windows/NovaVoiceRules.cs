using System.Globalization;
using System.Text;
namespace NovaCompanion;
internal static class NovaVoiceRules{
    // Explicit tests must report the selected engine, never silently substitute another.
    internal static bool AllowPiperFallback(bool test,bool closed,bool canceled)=>!test&&!closed&&!canceled;
    // A lower threshold after onset retains quiet syllables and isolated final words.
    internal static bool IsVoicedFrame(double rms,double noiseFloor,bool speechStarted)
        => rms>Math.Clamp(noiseFloor*(speechStarted?1.5:2.2),speechStarted?110:150,1800);
    internal static bool IsStopWord(string text){
        var normalized=string.Concat(text.Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).ToLowerInvariant().Trim().TrimEnd('.','!','?').Trim();
        return normalized is "pare" or "para" or "pare de falar" or "para de falar" or "silencio" or "nova pare";
    }
}
