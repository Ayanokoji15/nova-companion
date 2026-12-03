using System.Globalization;
using System.Text;
namespace NovaCompanion;
internal static class NovaVoiceRules{
    // Explicit tests must report the selected engine, never silently substitute another.
    internal static bool AllowPiperFallback(bool test,bool closed,bool canceled)=>!test&&!closed&&!canceled;
    internal static bool IsStopWord(string text){
        var normalized=string.Concat(text.Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).ToLowerInvariant().Trim().TrimEnd('.','!','?').Trim();
        return normalized is "pare" or "para" or "pare de falar" or "para de falar" or "silencio" or "nova pare";
    }
}
