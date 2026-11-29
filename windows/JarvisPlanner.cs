using System.Windows;
using System.Net.Http;
using System.Text.Json;
namespace NovaCompanion;
public partial class MainWindow {
    private async void PlanJarvisTask(object sender,RoutedEventArgs e){
        if(busy||listening||jarvisJob!=null||!JarvisAllowed)return;
        var goal=JarvisCommand.Text.Trim();
        if(goal.Length==0||goal.Length>600){JarvisResult.Text="Descreva um objetivo de até 600 caracteres.";return;}
        if(Online.IsChecked!=true||string.IsNullOrWhiteSpace(ApiKey.Password)){JarvisResult.Text="Ative a IA online para propor planos. Comandos explícitos funcionam offline.";return;}
        if(chatBlockedUntil>DateTimeOffset.UtcNow){JarvisResult.Text=ChatFailure();return;}
        if(MessageBox.Show("Enviar somente este objetivo à Groq para propor um plano? Nenhuma ação será executada.\n\n"+goal,"Nova JARVIS",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        busy=true;using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(35));jarvisJob=cts;
        try{
            JarvisResult.Text="Preparando proposta...";
            var system="Gere somente JSON com propriedade steps, array de 1 a 6 strings. Comandos permitidos: abrir calculadora, abrir bloco de notas, abrir explorador, abrir paint, abrir configurações do windows, abrir gerenciador de tarefas, monitorar computador, listar arquivos, criar pasta NOME, abrir site https://URL. Não use ponto e vírgula, novas linhas, comandos adicionais, scripts, caminhos absolutos, teclado ou cliques. Se impossível, steps vazio. Nenhuma ação é executada.";
            using var req=new HttpRequestMessage(HttpMethod.Post,"https://api.groq.com/openai/v1/chat/completions");
            req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",ApiKey.Password.Trim());
            req.Content=System.Net.Http.Json.JsonContent.Create(new{model=SelectedChatModel,messages=new[]{new{role="system",content=system},new{role="user",content=goal}},reasoning_effort="low",max_completion_tokens=512,include_reasoning=false,response_format=new{type="json_object"}});
            using var res=await http.SendAsync(req,cts.Token);
            if(!res.IsSuccessStatusCode){RecordChatError(res);JarvisResult.Text=ChatFailure();return;}
            using var doc=JsonDocument.Parse(await res.Content.ReadAsStringAsync(cts.Token));
            using var proposal=JsonDocument.Parse(doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()??"");
            var steps=proposal.RootElement.GetProperty("steps").EnumerateArray().Select(x=>x.GetString()??"").ToArray();
            if(steps.Length==0||steps.Length>6){JarvisResult.Text="Não há proposta compatível com os limites.";return;}
            foreach(var x in steps){
                var step=ParseJarvisStep(x);
                if(x.Length>200||x.Contains(';')||x.Any(char.IsControl)||step==null||step.Kind is not ("open" or "monitor" or "list" or "folder" or "web")){JarvisResult.Text="Proposta inválida. Nada foi executado.";return;}
            }
            if(!JarvisAllowed||cts.IsCancellationRequested)return;
            JarvisCommand.Text="executar tarefa: "+string.Join("; ",steps);
            JarvisResult.Text="Proposta gerada. Revise e edite antes de usar Revisar e executar. Nenhuma ação executada.";
        }catch(OperationCanceledException){if(!closed)JarvisResult.Text="Planejamento cancelado.";}
        catch{if(!closed)JarvisResult.Text="Não consegui gerar um plano válido. Use comandos explícitos.";}
        finally{jarvisJob=null;busy=false;if(conversation&&!awaitingSpeech)resumeTimer.Start();}
    }
}