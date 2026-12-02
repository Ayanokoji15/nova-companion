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
    internal static string BalanceHint(string text){
        if(text.Length==0||text.Length>128000)return"";
        var stack=new Stack<char>();bool orderMismatch=false;
        int curly=0,paren=0,bracket=0;bool str=false,verbatim=false,chr=false,lineComment=false,blockComment=false;
        for(int i=0;i<text.Length;i++){
            char c=text[i];char n=i+1<text.Length?text[i+1]:'\0';
            if(lineComment){if(c=='\n')lineComment=false;continue;}
            if(blockComment){if(c=='*'&&n=='/'){blockComment=false;i++;}continue;}
            if(str){if(verbatim){if(c=='"'){if(n=='"')i++;else str=false;}}else if(c=='\\')i++;else if(c=='"')str=false;continue;}
            if(chr){if(c=='\\')i++;else if(c=='\'')chr=false;continue;}
            if(c=='/'&&n=='/'){lineComment=true;i++;continue;}
            if(c=='/'&&n=='*'){blockComment=true;i++;continue;}
            if(c=='@'&&n=='"'){str=true;verbatim=true;i++;continue;}
            if(c=='"'){str=true;verbatim=false;continue;}
            if(c=='\''){chr=true;continue;}
            if(c is '{' or '(' or '[')stack.Push(c);
            else if(c is '}' or ')' or ']'){
                char expected=c=='}'?'{':c==')'?'(':'[';
                if(stack.Count==0||stack.Pop()!=expected)orderMismatch=true;
            }
            if(c=='{')curly++;else if(c=='}')curly--;else if(c=='(')paren++;else if(c==')')paren--;else if(c=='[')bracket++;else if(c==']')bracket--;
        }
        var parts=new List<string>(4);
        if(orderMismatch)parts.Add("ordem dos delimitadores");
        if(curly!=0)parts.Add("chaves "+(curly>0?"+":"")+curly);
        if(paren!=0)parts.Add("parênteses "+(paren>0?"+":"")+paren);
        if(bracket!=0)parts.Add("colchetes "+(bracket>0?"+":"")+bracket);
        return parts.Count==0?"":"  • ⚠ possível desbalanceamento: "+string.Join(", ",parts);
    }
    internal static bool ValidReminder(string title,DateTimeOffset due,DateTimeOffset now)=>!string.IsNullOrWhiteSpace(title)&&title.Length<=160&&due>now&&due<=now.AddYears(1);
    internal static DateTimeOffset NextDaily(DateTimeOffset due,DateTimeOffset now){var local=due.ToLocalTime().DateTime;var next=now.ToLocalTime().Date.Add(local.TimeOfDay);if(next<=now.ToLocalTime().DateTime)next=next.AddDays(1);return new DateTimeOffset(next,TimeZoneInfo.Local.GetUtcOffset(next));}
}
