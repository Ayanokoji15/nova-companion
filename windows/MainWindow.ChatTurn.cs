namespace NovaCompanion;

public partial class MainWindow
{
    private enum ChatTurnKind { Companion, Website, Search, Jarvis, VisualMemory, App, Vision, Weather, Dollar, Dialogue }

    private sealed record ChatTurn(ChatTurnKind Kind, string Argument)
    {
        internal bool IncludeInHistory => Kind is ChatTurnKind.Weather or ChatTurnKind.Dollar or ChatTurnKind.Dialogue;
    }

    private ChatTurn ClassifyChatTurn(string text)
    {
        var appCommand = NovaInteractionRules.NormalizeAppOpen(text);
        var actionText = appCommand ?? text;
        if (IsCompanionCommand(text)) return new(ChatTurnKind.Companion, text);

        var visual = IsVisualQuestion(text);
        if (appCommand == null)
        {
            if (!visual && WebIntentRules.Search(text) is { } search) return new(ChatTurnKind.Search, search);
            if (WebsiteIntent(text) is { } website) return new(ChatTurnKind.Website, website);
        }

        if (IsJarvisRequest(actionText)) return new(ChatTurnKind.Jarvis, actionText);
        if (IsVisualMemoryQuestion(text)) return new(ChatTurnKind.VisualMemory, text);
        if (IsAppQuestion(text)) return new(ChatTurnKind.App, text);
        if (visual) return new(ChatTurnKind.Vision, text);
        if (WeatherPlace(text) is { } place) return new(ChatTurnKind.Weather, place);
        if (IsDollarQuery(text)) return new(ChatTurnKind.Dollar, text);
        return new(ChatTurnKind.Dialogue, actionText);
    }

    private async Task<string?> ResolveChatTurn(ChatTurn turn, string text)
    {
        // Navigation takes precedence over local action, vision and dialogue handlers.
        if (turn.Kind is not (ChatTurnKind.Companion or ChatTurnKind.Website or ChatTurnKind.Search)
            && NavigateCommand(text) is { } navigation)
            return navigation;

        return turn.Kind switch
        {
            ChatTurnKind.Companion => CompanionCommand(text),
            ChatTurnKind.Website => OpenWebsiteConfirmed(turn.Argument),
            ChatTurnKind.Search => await HandleWebSearch(turn.Argument, WebIntentRules.BrowserSearch(text)),
            ChatTurnKind.Jarvis => await RunJarvisCommand(turn.Argument),
            ChatTurnKind.VisualMemory => AnswerVisualMemory(),
            ChatTurnKind.App => AnswerAppQuestion(),
            ChatTurnKind.Vision => await AskVisionFromChat(text),
            ChatTurnKind.Weather => await WeatherAnswer(turn.Argument),
            ChatTurnKind.Dollar => await DollarQuote(),
            _ => LocalDialogue(text) ?? Respond(CleanCommand(turn.Argument)),
        };
    }
}
