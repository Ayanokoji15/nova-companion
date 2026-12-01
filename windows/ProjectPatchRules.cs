using System.Text;
namespace NovaCompanion;
internal static class ProjectPatchRules {
    internal static bool TryApply(string original,IEnumerable<(string Old,string New)> edits,out string result){
        result=original;var current=original;int count=0;
        foreach(var (oldValue,newValue) in edits){
            if(++count>12||string.IsNullOrEmpty(oldValue)||oldValue==newValue||oldValue.Contains('\0')||newValue.Contains('\0'))return false;
            string old=oldValue,replacement=newValue;
            int index=current.IndexOf(old,StringComparison.Ordinal);
            if(index<0&&current.Contains("\r\n",StringComparison.Ordinal)){
                old=old.Replace("\r\n","\n").Replace("\n","\r\n");
                replacement=replacement.Replace("\r\n","\n").Replace("\n","\r\n");
                index=current.IndexOf(old,StringComparison.Ordinal);
            }
            if(index<0||current.IndexOf(old,index+1,StringComparison.Ordinal)>=0)return false;
            if((long)current.Length-old.Length+replacement.Length>128000)return false;
            current=current[..index]+replacement+current[(index+old.Length)..];
            if(Encoding.UTF8.GetByteCount(current)>128000)return false;
        }
        if(count==0||current==original)return false;result=current;return true;
    }
}
