using System.Globalization;
using System.Text;
namespace NovaCompanion;
internal static class NovaVoiceRules{
    internal static bool IsStopWord(string text){
        var normalized=string.Concat(text.Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).ToLowerInvariant().Trim().TrimEnd('.','!','?').Trim();
        return normalized is "pare" or "para" or "pare de falar" or "para de falar" or "silencio" or "nova pare";
    }
}
