using System.IO;
using System.Text;
namespace NovaCompanion;
// Non-secret preferences only. Keep existing file formats; credentials remain in NovaProtectedStorage.
internal static class NovaPreferenceFile{
    internal static void WriteAllText(string path,string value){
        var full=Path.GetFullPath(path);var dir=Path.GetDirectoryName(full)!;
        Directory.CreateDirectory(dir);
        var temp=Path.Combine(dir,".nova-pref-"+Guid.NewGuid().ToString("N")+".tmp");
        bool created=false;
        try{
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                created=true;var bytes=Encoding.UTF8.GetBytes(value);stream.Write(bytes);stream.Flush(true);
            }
            File.Move(temp,full,true);created=false;
        }finally{if(created)try{File.Delete(temp);}catch{}}
    }
}
