namespace NovaCompanion;
internal static class NovaModuleRules {
    internal static int Family(int id)=>id switch{0 or 1 or 12=>0,3 or 11=>3,4 or 17=>4,16 or 18=>16,_=>id};
    internal static bool SwarmEligible(int id)=>id==5||AiRoutingPolicy.IsFreeOnline(id);
    internal static bool SwarmPair(int first,int second)=>SwarmEligible(first)&&SwarmEligible(second)&&Family(first)!=Family(second);
    internal static string Limit(string? text,int limit){var value=(text??"").Trim();return value.Length<=limit?value:value[..limit];}
    internal static string[] Queries(string text)=>text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Where(v=>v.Length<=250).Distinct(StringComparer.OrdinalIgnoreCase).Take(3).ToArray();
    internal static bool ValidReminder(string title,DateTimeOffset due,DateTimeOffset now)=>!string.IsNullOrWhiteSpace(title)&&title.Length<=160&&due>now&&due<=now.AddYears(1);
    internal static DateTimeOffset NextDaily(DateTimeOffset due,DateTimeOffset now){var local=due.ToLocalTime().DateTime;var next=now.ToLocalTime().Date.Add(local.TimeOfDay);if(next<=now.ToLocalTime().DateTime)next=next.AddDays(1);return new DateTimeOffset(next,TimeZoneInfo.Local.GetUtcOffset(next));}
}
