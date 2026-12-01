namespace NovaCompanion;
internal static class CodeDiffRules {
    internal sealed record Line(char Kind,int OldNumber,int NewNumber,string Text);
    internal sealed record Diff(List<Line> Lines,int Added,int Removed,bool Simplified);
    private static string[] Split(string text)=>text.Length==0?Array.Empty<string>():text.Replace("\r\n","\n").Replace('\r','\n').Split('\n');
    internal static Diff Compare(string before,string after){
        var a=Split(before);var b=Split(after);int prefix=0,suffix=0;
        while(prefix<a.Length&&prefix<b.Length&&a[prefix]==b[prefix])prefix++;
        while(suffix<a.Length-prefix&&suffix<b.Length-prefix&&a[a.Length-1-suffix]==b[b.Length-1-suffix])suffix++;
        int n=a.Length-prefix-suffix,m=b.Length-prefix-suffix;
        var lines=new List<Line>();int added=0,removed=0;
        for(int i=0;i<prefix;i++)lines.Add(new(' ',i+1,i+1,a[i]));
        bool simple=(long)(n+1)*(m+1)>1_000_000;
        if(simple){
            for(int i=0;i<n;i++){lines.Add(new('-',prefix+i+1,0,a[prefix+i]));removed++;}
            for(int j=0;j<m;j++){lines.Add(new('+',0,prefix+j+1,b[prefix+j]));added++;}
        }else{
            var dp=new int[n+1,m+1];
            for(int i=n-1;i>=0;i--)for(int j=m-1;j>=0;j--)dp[i,j]=a[prefix+i]==b[prefix+j]?1+dp[i+1,j+1]:Math.Max(dp[i+1,j],dp[i,j+1]);
            int x=0,y=0;
            while(x<n||y<m){
                if(x<n&&y<m&&a[prefix+x]==b[prefix+y]){lines.Add(new(' ',prefix+x+1,prefix+y+1,a[prefix+x]));x++;y++;}
                else if(x<n&&(y==m||dp[x+1,y]>=dp[x,y+1])){lines.Add(new('-',prefix+x+1,0,a[prefix+x]));x++;removed++;}
                else{lines.Add(new('+',0,prefix+y+1,b[prefix+y]));y++;added++;}
            }
        }
        for(int i=0;i<suffix;i++)lines.Add(new(' ',a.Length-suffix+i+1,b.Length-suffix+i+1,a[a.Length-suffix+i]));
        return new(lines,added,removed,simple);
    }
}
