using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using NovaCompanion;

if (args.Length != 4) throw new ArgumentException("Expected model, greeting, stop and follow-up WAVs");
using (var cold = new ConversationListener(Path.GetFullPath(args[0]), -1))
{
    int stops = 0;
    cold.Interrupt += () => { stops++; cold.EndPlayback(); };
    cold.Phrase += _ => throw new Exception("First stop was submitted as chat");
    cold.BeginPlayback("Uma frase comprida sobre estrelas.");
    Feed(cold, args[2]);
    if (stops != 1) throw new Exception($"First playback canceled {stops} times");
    Console.WriteLine("First playback stop passed.");
}

using var listener = new ConversationListener(Path.GetFullPath(args[0]), -1);
var phrases = new List<string>();
int interruptions = 0;
listener.Phrase += phrases.Add;
listener.Interrupt += () => { interruptions++; listener.EndPlayback(); };

static void Feed(ConversationListener listener, string path)
{
    using var wav = new WaveFileReader(path);
    var pcm = new SampleToWaveProvider16(new WdlResamplingSampleProvider(wav.ToSampleProvider(), 16000));
    var buffer = new byte[1920];
    int count, total = 0;
    while ((count = pcm.Read(buffer, 0, buffer.Length)) > 0)
    {
        total += count;
        listener.ProcessFrame(buffer, count);
    }
    if (total < 3200) throw new Exception("Audio fixture is too short");
    Array.Clear(buffer);
    for (int i = 0; i < 30; i++) listener.ProcessFrame(buffer, buffer.Length);
}

Feed(listener, args[1]);
if (phrases.Count != 1 || ConversationCore.Normalize(phrases[0]) != "ola tudo bem")
    throw new Exception("Unexpected greeting: " + string.Join(", ", phrases));
listener.BeginPlayback("Olá, tudo bem?");
Feed(listener, args[1]);
if (interruptions != 0 || phrases.Count != 1) throw new Exception("Echo passed through");
listener.EndPlayback();
listener.BeginPlayback("Uma frase comprida sobre estrelas.");
Feed(listener, args[2]);
if (interruptions != 1 || phrases.Count != 1) throw new Exception($"Stop canceled {interruptions} times or was submitted as chat");
listener.EndPlayback();
listener.BeginPlayback("Uma frase comprida sobre estrelas.");
Feed(listener, args[3]);
if (interruptions != 2 || phrases.Count != 2) throw new Exception("Follow-up was lost or canceled twice");
if (ConversationCore.Normalize(phrases[1]) != "que horas sao") throw new Exception("Unexpected follow-up: " + phrases[1]);
Console.WriteLine($"Passed greeting, echo, stop and interruption. Follow-up recognized as: {phrases[1]}");
