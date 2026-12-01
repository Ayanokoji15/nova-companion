# Aceitação v0.9.38
- Criar perfil universal compatível, selecionar no chat e Nova Code, testar resposta, reiniciar, trocar perfil e excluir chave; verificar que nunca entra em fallback gratuito.
- Rejeitar HTTP remoto, URL com credenciais/query e formato inválido. Confirmar cobrança por consulta e respeitar limite.
- MCP Hub: cadastrar executável local confiável e argumentos JSON, conectar, descobrir ferramentas, revisar schema, executar com confirmação, cancelar/desconectar, testar protocolo antigo e erro do servidor. Nenhum autostart.
- REA: DLL própria, verificar arquivo normal e recusar reparse point; analisar pacote e explicar com autorização.
- Validar voz, editor, chat, instalador, tamanho completo REA e teste MCP no CI.
- Limitações: somente stdio local e Chat Completions; sem OAuth genérico, MCP HTTP, execução autônoma, garantia de sandbox ou chave compartilhada entre provedores.
