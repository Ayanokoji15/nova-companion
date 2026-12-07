using System.Globalization;
using System.Text;
namespace NovaCompanion;
internal static class NovaVoiceRules{
    // Explicit tests must report the selected engine, never silently substitute another.
    internal static bool AllowPiperFallback(bool test,bool closed,bool canceled)=>!test&&!closed&&!canceled;
    // A lower threshold after onset retains quiet syllables and isolated final words.
    internal static bool IsVoicedFrame(double rms,double noiseFloor,bool speechStarted)
        => rms>Math.Clamp(noiseFloor*(speechStarted?1.5:2.2),speechStarted?110:150,1800);
    // A duration-only follow-up replays the last spoken reply. Full requests
    // with a subject still go through the selected chat provider.
    internal static TimeSpan? ReplayDuration(string text){
        var match=System.Text.RegularExpressions.Regex.Match(text.Trim(),
            @"^(?:(?:continue(?:\s+falando)?|repita|fale|reproduza)(?:\s+isso)?\s+)?por\s+(?<amount>[0-9]{1,6}|[\p{L}]+)\s+(?<unit>segundos?|minutos?|horas?)[.!?]*$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        if(!match.Success)return null;
        string amount=match.Groups["amount"].Value.ToLowerInvariant();
        if(!int.TryParse(amount,out int count)){
            count=amount switch{
                "um" or "uma"=>1,"dois" or "duas"=>2,"três" or "tres"=>3,"quatro"=>4,
                "cinco"=>5,"seis"=>6,"sete"=>7,"oito"=>8,"nove"=>9,"dez"=>10,
                "onze"=>11,"doze"=>12,"treze"=>13,"quatorze" or "catorze"=>14,"quinze"=>15,
                "dezesseis"=>16,"dezessete"=>17,"dezoito"=>18,"dezenove"=>19,"vinte"=>20,
                "trinta"=>30,"quarenta"=>40,"cinquenta"=>50,"sessenta"=>60,_=>0
            };
        }
        int secondsPerUnit=match.Groups["unit"].Value.ToLowerInvariant()[0] switch{'h'=>3600,'m'=>60,_=>1};
        long seconds=(long)count*secondsPerUnit;
        return seconds is >0 and <=86400?TimeSpan.FromSeconds(seconds):null;
    }
    internal static bool IsStopWord(string text){
        var normalized=string.Concat(text.Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).ToLowerInvariant().Trim().TrimEnd('.','!','?').Trim();
        return normalized is "pare" or "para" or "pare de falar" or "para de falar" or "silencio" or "nova pare";
    }
}
