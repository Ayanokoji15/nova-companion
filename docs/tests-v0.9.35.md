# Aceitação v0.9.35
- Abrir Nova Code e Configurar Claude; verificar chave inválida, válida, lista de modelos e persistência.
- Importar variável ANTHROPIC_API_KEY explicitamente; remover credencial; verificar DPAPI e ausência de chave em logs.
- Escolher Claude no editor sem mudar IA do chat. Reiniciar e conferir seleção.
- Recusar cobrança, atingir limite pago e testar HTTP 429; nenhuma troca automática paga.
- Gerar proposta multi-arquivo Claude estruturada; revisar e salvar; rejeitar resposta truncada, caminho fora do projeto e conflito externo.
- Testar modelo gratuito no editor e chat normal independentemente.
- Verificar pacote COMPLETO: Piper e Vosk reconhecidos, resposta falada, escuta contínua, parar e microfone liberado.
- Executar regressão v0.9.34 e build Standard/instalador.
- Nenhuma validação real de API ou de áudio sem conta/dispositivo.
