# Colaboração ChatGPT e Claude Code
O repositório é a fonte de verdade. Cada agente trabalha em uma branch própria, registra commits e usa PR para revisão humana. Não compartilhar chaves, dados pessoais, histórico ou tokens de login entre agentes. Não ativar cobrança automática ou instalar plugins sem consentimento.

## Primeira revisão
Base: v0.9.35. Prioridades: testar qualidade real de voz (Piper/Vosk, Whisper, interrupção e retorno à escuta), testar agente multi-arquivo (criação, edição, conflitos e limites de caminhos), revisar autenticação e cotas, verificar regressões WPF. Leia PROJECT.md e docs/tests-v0.9.34.md e docs/tests-v0.9.35.md. Não declarar aprovação de testes manuais sem executá-los.

## Processo
1. Conecte este repositório privado pelo Claude Code oficial, autorizando somente o acesso necessário.
2. Crie branch claude/review-v0935 a partir da v0.9.35. Não sobrescreva a branch de versão.
3. Analise arquivos e faça alterações pequenas e revisáveis. Execute testes autorizados.
4. Abra PR com evidências, riscos, limitações e lista de testes. ChatGPT e Claude podem revisar a mesma PR em sessões independentes.

## Integração no app
Claude via API oficial Anthropic é uma rota paga explícita, independente da IA do chat e fora de Smart API gratuito. Modelos e chave devem pertencer à conta do usuário. Nunca utilizar cookies, tokens de sessão web ou chaves de outro usuário. A configuração da API não conecta a sessão de ChatGPT ao Claude.
