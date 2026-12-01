using System.Security.Cryptography;
using System.Text.Json;
using IO=System.IO;
namespace NovaCompanion;
// Reduces accidental link traversal and partial writes. Not a sandbox against processes running as the same Windows user.
internal static class NovaProtectedStorage{
    internal static void CheckPath(string path){
        var full=IO.Path.GetFullPath(path);
        for(var directory=new IO.DirectoryInfo(IO.Path.GetDirectoryName(full)!);directory!=null;directory=directory.Parent){
            if(directory.Exists&&(directory.Attributes&IO.FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Pasta de dados redirecionada por link.");
        }
        if(IO.File.Exists(full)&&(IO.File.GetAttributes(full)&IO.FileAttributes.ReparsePoint)!=0)throw new InvalidOperationException("Arquivo de dados é um link.");
    }
    internal static byte[] Read(string path,int limit){
        CheckPath(path);
        using var stream=new IO.FileStream(path,IO.FileMode.Open,IO.FileAccess.Read,IO.FileShare.Read);
        if(stream.Length<=0||stream.Length>limit)throw new InvalidOperationException("Arquivo protegido fora do limite.");
        var encrypted=new byte[(int)stream.Length];stream.ReadExactly(encrypted);
        try{return ProtectedData.Unprotect(encrypted,null,DataProtectionScope.CurrentUser);}finally{Array.Clear(encrypted);}
    }
    internal static T? ReadJson<T>(string path,int limit=NovaSecurityRules.CredentialLimit){
        var bytes=Read(path,limit);try{return JsonSerializer.Deserialize<T>(bytes);}finally{Array.Clear(bytes);}
    }
    internal static void WriteJson<T>(string path,T value,int limit=NovaSecurityRules.CredentialLimit)=>Write(path,JsonSerializer.SerializeToUtf8Bytes(value),limit);
    // Takes ownership of plaintext byte[] and clears it even if storage fails.
    internal static void Write(string path,byte[] plaintext,int limit=NovaSecurityRules.CredentialLimit){
        byte[]? encrypted=null;string? temp=null;
        try{
            if(plaintext.Length>limit)throw new InvalidOperationException("Dados protegidos fora do limite.");
            CheckPath(path);var dir=IO.Path.GetDirectoryName(path)!;IO.Directory.CreateDirectory(dir);CheckPath(path);
            encrypted=ProtectedData.Protect(plaintext,null,DataProtectionScope.CurrentUser);
            if(encrypted.Length>limit)throw new InvalidOperationException("Dados criptografados fora do limite.");
            var candidate=IO.Path.Combine(dir,".nova-"+Guid.NewGuid().ToString("N")+".tmp");
            using(var stream=new IO.FileStream(candidate,IO.FileMode.CreateNew,IO.FileAccess.Write,IO.FileShare.None)){temp=candidate;stream.Write(encrypted);stream.Flush(true);}
            CheckPath(path);IO.File.Move(temp,path,true);temp=null;
        }finally{Array.Clear(plaintext);if(encrypted!=null)Array.Clear(encrypted);if(temp!=null)try{CheckPath(temp);IO.File.Delete(temp);}catch{}}
    }
}
