using System.IO;
using System.Text.Json;
namespace NovaCompanion;
// Structural checks only; the renderer still validates the complete VRM.
internal static class NovaVrmRules {
    // 0 = bundled NOVA, 1 = personal import, 2 = private secondary import.
    internal static int NormalizeSlot(int stored,bool hasPersonal)=>stored is >=0 and <=2?stored:hasPersonal?1:0;
    internal static int ResolveSlot(int selected,bool hasPersonal,bool hasSecondary)=>selected==1&&hasPersonal?1:selected==2&&hasSecondary?2:0;
    private const int MaxBytes=100*1024*1024,MaxJson=20*1024*1024;
    private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    internal static void Validate(Stream stream){
        Require(stream.CanRead&&stream.CanSeek,"Arquivo VRM não pode ser lido.");
        Require(stream.Length>20&&stream.Length<=MaxBytes,"Modelo VRM deve ter até 100 MB.");
        stream.Position=0;
        using var reader=new BinaryReader(stream,System.Text.Encoding.UTF8,true);
        Require(reader.ReadUInt32()==0x46546C67&&reader.ReadUInt32()==2&&reader.ReadUInt32()==stream.Length,"Cabeçalho GLB inválido.");
        uint size=reader.ReadUInt32(),type=reader.ReadUInt32();
        Require(type==0x4E4F534A&&size>0&&size<=MaxJson&&size%4==0&&size<=stream.Length-20,"Bloco JSON VRM inválido.");
        try{
            using var doc=JsonDocument.Parse(reader.ReadBytes((int)size),new JsonDocumentOptions{MaxDepth=128});
            var root=doc.RootElement;
            Require(root.ValueKind==JsonValueKind.Object,"Documento VRM inválido.");
            Require(root.TryGetProperty("extensions",out var ext)&&ext.ValueKind==JsonValueKind.Object,"O arquivo não contém extensão VRM.");
            bool vrm1=ext.TryGetProperty("VRMC_vrm",out var vrm);
            if(!vrm1)Require(ext.TryGetProperty("VRM",out vrm),"O arquivo não contém extensão VRM.");
            Require(vrm.ValueKind==JsonValueKind.Object&&vrm.TryGetProperty("humanoid",out var human)&&human.ValueKind==JsonValueKind.Object,"VRM sem esqueleto humanoide.");
            // Require a head binding, a mesh and a skin. Other rig/expressions are checked at rendering.
            var bones=vrm.GetProperty("humanoid").GetProperty("humanBones");
            bool head=vrm1?bones.ValueKind==JsonValueKind.Object&&bones.TryGetProperty("head",out var bone)&&bone.ValueKind==JsonValueKind.Object&&bone.TryGetProperty("node",out var node)&&node.TryGetInt32(out var index)&&index>=0:
                bones.ValueKind==JsonValueKind.Array&&bones.EnumerateArray().Any(b=>b.ValueKind==JsonValueKind.Object&&b.TryGetProperty("bone",out var name)&&name.ValueKind==JsonValueKind.String&&name.GetString()=="head"&&b.TryGetProperty("node",out var n)&&n.TryGetInt32(out var j)&&j>=0);
            Require(head,"VRM sem articulação da cabeça.");
            foreach(var key in new[]{"meshes","skins"}){
                Require(root.TryGetProperty(key,out var array)&&array.ValueKind==JsonValueKind.Array&&array.GetArrayLength()>0,"VRM sem malha articulada.");
            }
            foreach(var key in new[]{"buffers","images"}){
                if(!root.TryGetProperty(key,out var items))continue;
                Require(items.ValueKind==JsonValueKind.Array,"Recurso VRM inválido.");
                foreach(var item in items.EnumerateArray()){
                    Require(item.ValueKind==JsonValueKind.Object,"Recurso VRM inválido.");
                    if(item.TryGetProperty("uri",out var uri))Require(uri.ValueKind==JsonValueKind.String&&uri.GetString()!.StartsWith("data:",StringComparison.Ordinal),"O modelo precisa ser autocontido; dependências externas não são permitidas.");
                }
            }
        }catch(JsonException){throw new InvalidOperationException("JSON do modelo VRM inválido.");}
        catch(KeyNotFoundException){throw new InvalidOperationException("Esqueleto VRM incompleto.");}
        while(stream.Position<stream.Length){
            Require(stream.Length-stream.Position>=8,"Bloco GLB truncado.");
            uint length=reader.ReadUInt32();reader.ReadUInt32();
            Require(length%4==0&&length<=stream.Length-stream.Position,"Bloco GLB fora dos limites.");
            stream.Position+=length;
        }
    }
}
