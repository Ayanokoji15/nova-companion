using System.Security.Cryptography;
using System.Text;
namespace NovaCompanion;
internal static class NovaDemoRules{
    internal const int MaxCheckpointBytes=128000;
    internal static string CheckpointId(string root,string relative)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(root.TrimEnd('\\','/').ToUpperInvariant()+"\n"+relative.Replace('\\','/').ToUpperInvariant())));
    internal static bool ValidCheckpoint(string expectedRoot,string expectedFile,string storedRoot,string storedFile,byte[]? content)=>content!=null&&content.Length<=MaxCheckpointBytes&&string.Equals(expectedRoot,storedRoot,StringComparison.OrdinalIgnoreCase)&&string.Equals(expectedFile,storedFile,StringComparison.OrdinalIgnoreCase);
    // Deliberately static preview: no arbitrary script, network, local file access or browser bridge.
    internal const string PreviewPolicy="default-src 'none'; style-src 'unsafe-inline'; img-src data:; font-src data:; script-src 'none'; connect-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'";
    internal static string PreviewDocument(string html)=>"<!doctype html><meta charset=\"utf-8\"><meta http-equiv=\"Content-Security-Policy\" content=\""+PreviewPolicy+"\">"+html;
    internal const string DemoHtml="""
<!doctype html>
<html lang="pt-BR">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Painel de estudos</title>
<style>
body{font:16px system-ui;margin:0;background:#111827;color:#e5e7eb}
main{max-width:850px;margin:48px auto;padding:24px}
h1{font-size:36px;color:#c4b5fd}p{line-height:1.6}
.cards{display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:16px}
article{background:#202a40;border:1px solid #34415e;border-radius:16px;padding:22px}
strong{font-size:28px;color:#a7f3d0;display:block}
progress{width:100%;accent-color:#a78bfa}
small{color:#b9c2d6}
</style>
</head>
<body><main>
<h1>Meu painel de estudos</h1>
<p>Organize sua semana e acompanhe suas metas.</p>
<div class="cards">
<article><small>Matérias</small><strong>3</strong>Português, matemática e informática</article>
<article><small>Meta semanal</small><strong>5 h</strong><progress value="2" max="5">2/5</progress></article>
<article><small>Próxima atividade</small><strong>Revisão</strong>20 minutos de exercícios</article>
</div>
<p><small>Projeto estático de exemplo criado pela Nova. Dados ilustrativos.</small></p>
</main></body></html>
""";
    internal const string DemoReadme="# Painel de estudos — exemplo local\n\nEste projeto estático foi criado pelo modelo de exemplo do Nova Code, não gerado por uma IA.\n\n1. Abra index.html.\n2. Clique Prévia HTML para visualizar sem scripts nem rede.\n3. Crie um Checkpoint.\n4. Edite o título ou solicite uma mudança à IA configurada.\n5. Revise o diff, salve e abra novamente a prévia.\n6. Restaure o checkpoint na aba, revise e salve se desejar.\n";
}
