# Nova 0.9.36 — testes de aceitação
- [ ] Abrir Nova Code em projeto existente e vazio; contexto sugerido, consentimento, seleção de Claude e automático gratuito.
- [ ] Pedir mudança pequena em arquivo longo; verificar patch único e antes/depois; rejeitar âncora duplicada/ausente, caminho externo, conflito e proposta truncada.
- [ ] Criar dois arquivos em pasta existente; revisão automática, aplicar às abas, Salvar todos, teste do projeto autorizado. Recusar revisão mantém disco intacto.
- [ ] Recuperar prompt após resposta inválida ou falta de contexto.
- [ ] Abrir pacote COMPLETO; selecionar local em português sem Groq e Whisper com chave; confirmar autorização.
- [ ] Medidor responde ao microfone, estados ouvindo/pensando/falando, retorno à escuta, interrupção durante transcrição e durante resposta.
- [ ] Parar voz durante consulta, fechar app, trocar chat; microfone liberado; não enviar mensagens tardias.
- [ ] Testar Piper com fones e alto-falantes, ruído, fala baixa, pausas, qualidade e latência; comandos "pare" quando autorizados.
- [ ] CI: testes de patches, build Standard/instalador, Piper WAV e Vosk smoke, pacote completo.
- [ ] Regressão: Smart API, Ollama, avatar, histórico, anexos, Vision e JARVIS.
Status: candidato; aprovação manual não realizada. Smoke test não mede acurácia de transcrição.