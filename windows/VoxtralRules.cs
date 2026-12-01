namespace NovaCompanion;
internal static class VoxtralRules {
    internal const string TranscriptionEndpoint="https://api.mistral.ai/v1/audio/transcriptions";
    internal const string SpeechEndpoint="https://api.mistral.ai/v1/audio/speech";
    internal const string TranscriptionModel="voxtral-mini-transcribe-3";
    internal const string SpeechModel="voxtral-mini-tts-3-0";
    internal const string RealtimeEndpoint="wss://api.mistral.ai/v1/audio/transcriptions/realtime?model=voxtral-mini-transcribe-realtime-3";
    internal const int RealtimeRate=16000;
    internal const int RealtimeDelay=480;
    internal const int MaxCalls=20;
    internal static bool VoiceId(string? id)=>!string.IsNullOrEmpty(id)&&id.Length<=100&&id.All(c=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-');
    internal static bool CanCall(int used,bool consent)=>consent&&used>=0&&used<MaxCalls;
}
