namespace NovaCompanion;
internal static class NovaModuleRules {
    internal static int Family(int id)=>id switch{0 or 1 or 12=>0,3 or 11=>3,4 or 17=>4,16 or 18=>16,_=>id};
    internal static bool SwarmEligible(int id)=>id==5||AiRoutingPolicy.IsFreeOnline(id);
    internal static bool SwarmPair(int first,int second)=>SwarmEligible(first)&&SwarmEligible(second)&&Family(first)!=Family(second);
    internal static string Limit(string? text,int limit){var value=(text??"").Trim();return value.Length<=limit?value:value[..limit];}
    internal static string[] Queries(string text)=>text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Where(v=>v.Length<=250).Distinct(StringComparer.OrdinalIgnoreCase).Take(3).ToArray();
    internal static string[] Completions(string prefix,string text){
        if(prefix.Length==0||prefix.Length>100||text.Length>128000)return Array.Empty<string>();
        string[] keywords={"public","private","protected","internal","class","interface","return","async","await","function","const","let","var","string","bool","int","namespace","using","import","def","for","foreach","while","try","catch","throw","new","null","true","false"};
        return System.Text.RegularExpressions.Regex.Matches(text,@"[\p{L}_][\p{L}\p{N}_]{1,99}").Select(m=>m.Value).Concat(keywords).Where(v=>v.Length>prefix.Length&&v.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.Ordinal).OrderBy(v=>v.Length).ThenBy(v=>v,StringComparer.Ordinal).Take(15).ToArray();
    }
    internal static bool ValidReminder(string title,DateTimeOffset due,DateTimeOffset now)=>!string.IsNullOrWhiteSpace(title)&&title.Length<=160&&due>now&&due<=now.AddYears(1);
    internal static DateTimeOffset NextDaily(DateTimeOffset due,DateTimeOffset now){var local=due.ToLocalTime().DateTime;var next=now.ToLocalTime().Date.Add(local.TimeOfDay);if(next<=now.ToLocalTime().DateTime)next=next.AddDays(1);return new DateTimeOffset(next,TimeZoneInfo.Local.GetUtcOffset(next));}
}
