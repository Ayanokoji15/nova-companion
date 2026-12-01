# Nova Companion — demonstração para o TCC

## Objetivo
Prototipar uma assistente de IA para Windows que centraliza conversas, voz, visão de tela e programação assistida, mantendo controle humano sobre dados e ações.

## Roteiro (6 a 8 minutos)
1. Problema: fragmentação das ferramentas de IA, dependência de internet/cotas e dificuldade para iniciantes.
2. Abra a Nova, mostre histórico, escolha do provedor e troca por comando. Faça uma pergunta real; identifique o provedor efetivamente usado.
3. Demonstre voz com Piper/Vosk (português) ou serviço online autorizado. Se a rede falhar, use a demonstração de síntese local ou um comando básico, explicando a diferença entre reconhecimento, síntese e modelo de linguagem.
4. Nova Code: crie o projeto exemplo (template local, não geração por IA), abra index.html, prévia estática, checkpoint. Peça uma melhoria a um modelo configurado, revise as alterações, aplique na aba e salve. Se não houver IA disponível, edite manualmente e mostre o checkpoint; não apresente uma edição manual como geração.
5. Mostre Nova Vision com uma janela de exemplo sem informações privadas, a memória editável e a central Guardian. Não envie tela sem consentimento.
6. Conclusão: aplicação modular C#/.NET/WPF, APIs opcionais, modelos locais separados, dados protegidos por DPAPI, limites de tamanho e execução supervisionada.

## Antes de apresentar
- Teste usando a mesma máquina, microfone, rede e conta. Leve pacote completo e uma cópia do projeto exemplo no disco D: ou pendrive.
- Verifique versão e tamanho em VERSAO.txt, teste voz e conexão real, mantenha o instalador e dados privados fora da demonstração.
- Teste prévia em Windows com Edge WebView2 Runtime. A prévia é estática, não executa JavaScript nem carrega arquivos externos. Não prometa um terminal irrestrito: o painel tem comandos predefinidos.
- Faça a checklist de aceitação abaixo. CI não valida áudio, login real, legibilidade ou experiência humana.

## Critérios de aceitação
- [ ] Instalação e inicialização sem falhas; pacote completo menor que 1 GB.
- [ ] Login e troca de IA; falha de conexão explicada.
- [ ] Chat, histórico e memória restaurados após reinício.
- [ ] Voz de entrada/saída, interrupção e microfone mudo.
- [ ] Projeto exemplo, prévia estática, checkpoint persistente, revisão e salvamento.
- [ ] Pesquisa com fontes reais e datas; falha sem inventar resultados.
- [ ] Vision e ações locais autorizadas; parada de emergência.
- [ ] Site oficial e download da versão de teste aprovada.

## Escopo pós-TCC
GitHub remoto (commit/push/PR), terminal genérico, prévia dinâmica isolada, agente iterativo, streaming TTS/full-duplex, localização integral, pesquisa de páginas, rotinas fora do app, assinatura digital e atualização automática. Não são promessas de funcionalidades já disponíveis.
