# Revisão de bugs v0.9.44 RC — ChatGPT

Base: 6dbda01. Revisão estática, sem execução Windows.

## Correções deste lote
- P0: reconhecimento local já enfileirado no Dispatcher podia chegar a HandleLocalSpeech mesmo após mute ou mudança do gate. Revalidar modo atual e mute antes de executar.
- P1: carregamento local cancelado mantinha localLoading até terminar; callback antigo podia limpar estado novo. Invalidar imediatamente e aplicar finally apenas à geração correspondente.
- P1: evento RecordingStopped do dispositivo antigo podia terminar uma nova gravação; validar identidade da captura. Exceção ao parar gravação agora fecha sessão e informa falha.
- P1: chat aplicava conversão de URL e negrito também dentro de blocos de código, alterando conteúdo copiável. Separar blocos delimitados por três crases, inclusive incompletos; conservar URLs inválidas como texto sem link.
- P2: diagnóstico do ditado local deve verificar DLL antes de oferecer Vosk.

## Pendências confirmadas por inspeção
- P1: LocalWake.HandleLocalSpeech e MainWindow.FinishWhisper substituem Input.Text com fala reconhecida e chamam Submit; rascunho digitado pode ser perdido, ou anexo pendente pode ser enviado com mensagem de voz. Revisar fluxo de entrada isolado e consentimento de anexos.
- P1: reconhecimento de ditado Windows usa SetInputToDefaultAudioDevice, não o dispositivo escolhido na interface. Documentar limitação ou implementar captura compatível.
- P2: idioma de interface altera idioma de conversa e pode encerrar sessão via ConversationLanguageChanged; evitar interrupção inesperada e completar traduções dinâmicas.
- P2: VoiceInterrupt.StopGrammar está declarada mas não aplicada aos recognizers; avaliar gramática limitada e falsos positivos com fones. Não confundir com cancelamento de eco real.
- P2: preferências não protegidas por gravação atômica (também observado pelo Claude); coordenar helper com Mistral.

## Testes de regressão manuais pendentes
1. Silenciar imediatamente após fala local, inclusive antes de chegar ao Dispatcher: nenhum comando deve ser enviado.
2. Encerrar enquanto Vosk carrega, recomeçar; nenhum callback antigo pode alterar nova sessão.
3. Parar/reativar gravação online rapidamente; callback antigo não deve encerrar gravação nova.
4. Resposta com bloco de código contendo URL, **operador**, comentário e bloco incompleto deve copiar literalmente.
5. Testar ditado sem DLL Vosk; deve indicar pacote ausente, sem enviar áudio automaticamente.

Nenhum bump de versão. CI e execução física pendentes.

## Lote 2 — correções e revisão solicitada ao Mistral
- P1 rascunho/anexo: Submit recebe texto falado separadamente, não limpa Input nem consome anexo de chat; texto falado não muda página atual. Envio manual permanece intacto.
- P1 ditado Windows: não abre silenciosamente o microfone padrão se outro dispositivo foi escolhido. Exibe explicação e alternativas (Vosk/Whisper). Limitação da API nativa permanece explícita.
- P2 idioma: alterar interface preserva idioma de reconhecimento durante sessão ativa/ditado/fala; mudança explícita de idioma de conversa continua encerrando para reconfigurar. Estados da voz passam pelo tradutor existente; tradução integral das mensagens dinâmicas ainda não concluída.
- P2 pare: gramática Vosk restrita, validação de texto final em vez de hipótese parcial; testes de aceitação/rejeição de comandos. Pode acrescentar latência; falso positivo/eco devem ser medidos no Windows.
- P2 preferências: helper NovaPreferenceFile usa temporário exclusivo no mesmo diretório, flush e substituição; aplicado a 12 arquivos de preferências, mantém formato. Não altera cofre DPAPI. Testes de criação/substituição/limpeza adicionados.

Solicitação ao Mistral: revisar este lote, especialmente Submit, compatibilidade do construtor Vosk com gramática, arquivos de preferências e CI; reconciliar a remoção de mouthTimer do PR #5 em MainWindow.xaml.cs/VoiceEngine.cs sem descartar as correções. Não declarar testes de áudio aprovados sem execução física. Sem mudança de versão.
