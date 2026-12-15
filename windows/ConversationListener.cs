using NAudio.Wave;
using System.Text.Json;
using Vosk;

namespace NovaCompanion;

internal sealed class ConversationListener : IDisposable
{
    private readonly object sync = new();
    private readonly Model model;
    private readonly VoskRecognizer recognizer;
    private readonly WaveInEvent input;
    private readonly SpeechGate gate = new();
    private bool speaking, paused, disposed, interrupted;
    internal event Action<string>? Phrase;
    internal event Action? Interrupt;
    internal event Action? Disconnected;
    internal event Action<byte[],int>? Audio;

    internal ConversationListener(string folder, int microphone)
    {
        model = new Model(folder);
        try
        {
            recognizer = new VoskRecognizer(model,16000);
            recognizer.SetMaxAlternatives(2);
            input = new WaveInEvent { DeviceNumber=microphone, WaveFormat=new WaveFormat(16000,16,1), BufferMilliseconds=60 };
            input.DataAvailable += Capture;
            input.RecordingStopped += (_,_) => { if (!disposed) Disconnected?.Invoke(); };
        }
        catch { model.Dispose(); throw; }
    }

    internal void Start() => input.StartRecording();

    internal void Pause(bool value)
    {
        lock(sync)
        {
            if(disposed || paused==value) return;
            paused=value;
            recognizer.Reset();
        }
    }

    internal void BeginPlayback(string text)
    {
        lock(sync)
        {
            if(disposed) return;
            recognizer.Reset();
            gate.Begin(text);
            speaking=true;
            interrupted=false;
        }
    }

    internal void EndPlayback()
    {
        lock(sync)
        {
            if(disposed || !speaking) return;
            speaking=false;
            if(!interrupted)
            {
                recognizer.Reset();
                gate.End(Environment.TickCount64);
            }
        }
    }

    // Favor a close runner-up only for short, read-only questions. Never infer an action.
    internal static string Transcript(JsonElement result)
    {
        if (!result.TryGetProperty("alternatives",out var options) || options.GetArrayLength()==0)
            return result.TryGetProperty("text",out var single) ? single.GetString() ?? "" : "";

        var best=options[0].GetProperty("text").GetString() ?? "";
        if (options.GetArrayLength()<2 || best.Length==0 || best.Length>24 || NovaVoiceRules.IsStopWord(best))
            return best;

        var next=options[1].GetProperty("text").GetString() ?? "";
        if (options[0].GetProperty("confidence").GetDouble()-options[1].GetProperty("confidence").GetDouble()>1.5)
            return best;
        var first=ConversationCore.Normalize(best);
        var second=ConversationCore.Normalize(next);
        return second is "que horas sao" or "que dia e hoje" or "qual e o meu nome" or "qual e o seu nome"
            && first.Split(' ')[0]==second.Split(' ')[0] ? next : best;
    }

    private void Capture(object? sender,WaveInEventArgs e) => ProcessFrame(e.Buffer,e.BytesRecorded);

    internal void ProcessFrame(byte[] buffer,int length)
    {
        bool cancel=false;
        string? phrase=null;
        lock(sync)
        {
            if(disposed || paused || (!speaking && !interrupted && gate.InTail(Environment.TickCount64))) return;
            Audio?.Invoke(buffer,length);
            bool final=recognizer.AcceptWaveform(buffer,length);
            if(!final && (!speaking || interrupted)) return;
            using var json=JsonDocument.Parse(final ? recognizer.Result() : recognizer.PartialResult());
            var text=final ? Transcript(json.RootElement) : json.RootElement.GetProperty("partial").GetString() ?? "";
            if(speaking && !interrupted)
            {
                if(!gate.IsInterruption(text,final)) return;
                interrupted=true;
                cancel=true;
            }
            if(final && text.Length>0)
            {
                if(!NovaVoiceRules.IsStopWord(text)) phrase=text;
                else if(!interrupted) cancel=true;
                if(interrupted) gate.End(Environment.TickCount64);
                interrupted=false;
            }
        }
        if(cancel) Interrupt?.Invoke();
        if(phrase!=null) Phrase?.Invoke(phrase);
    }

    public void Dispose()
    {
        lock(sync)
        {
            if(disposed) return;
            disposed=true;
            input.DataAvailable-=Capture;
        }
        input.Dispose();
        recognizer.Dispose();
        model.Dispose();
    }
}
