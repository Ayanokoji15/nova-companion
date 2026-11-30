# Nova Smart API — aceitação Windows
- [ ] OpenRouter OAuth: consentimento, cancelamento, sucesso, reinício e reutilização da chave.
- [ ] ChatGPT: login e seleção manual; nunca entra na rota gratuita automática.
- [ ] Importar variáveis existentes com autorização; não sobrescrever chave salva; recusar importação; testar sem variáveis; não exibir chaves.
- [ ] Selecionar Groq 20B com fallback e simular HTTP 429; verificar alternativa autorizada, rótulo e cooldown.
- [ ] Desativar fallback; modelo explícito não troca automaticamente.
- [ ] Simular cota de todas as rotas; sem requisição paga.
- [ ] Ollama instalado com modelo local; detectar sem chave e sem download; rejeitar cloud e embeddings.
- [ ] Sem internet: rota local; sem Ollama: instrução de configuração.
- [ ] Alterar modelo durante consulta/cancelar; não continuar envio a outro provedor.
- [ ] Abrir e fechar Nova Code e chat mantendo seleção; verificar avatar padrão da v0.9.29.
- [ ] Reiniciar e verificar preferências; testar chaves inválidas e consentimentos recusados.
Resultado: pendente de execução real.

- [ ] Usuário novo abre no chat, encontra exemplos e botão Conectar IA, consegue configurar OpenRouter sem copiar chave.
- [ ] Navegação Conversar, Programar, Ver minha tela, Ações e Configurações sempre acessível acima do avatar.
- [ ] Modos simples e opções avançadas recolhidas; testar conta conectada, desconectada e IA local ausente.
- [ ] Ajuda funciona offline sem executar ações; exemplos preenchem texto sem enviar.
