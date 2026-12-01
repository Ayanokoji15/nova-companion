# Aceitação do Voxtral Realtime

- Configurações > voz > configurar Mistral: salvar chave autorizada. Não fornecer chave em logs, commits ou capturas.
- Conversar por voz > Voxtral 3 Realtime; verificar consentimento explícito, cancelar e confirmar ausência de conexão.
- Falar em português, verificar legenda parcial e resposta após silêncio; medir latência real.
- Silenciar durante captura e durante transcrição; confirmar interrupção dos envios futuros, descarte local e retomada após ativar. Encerrar fecha socket.
- Desconectar rede durante fala: não deve haver fallback automático nem nova cobrança automática.
- Testar limite de 20 sessões/chamadas combinadas; usar Vosk/Piper depois.
- Teste de API e UX exige Windows, chave e autorização. Realtime só para STT; TTS por WAV, conversa por turnos, não full-duplex.
