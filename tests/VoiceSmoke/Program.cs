using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System.Text.Json;
if(args.Length!=2)throw new ArgumentException("Expected model and WAV path");
using var model=new Vosk.Model(Path.GetFullPath(args[0]));
using var recognizer=new Vosk.VoskRecognizer(model,16000f);
using var wav=new WaveFileReader(args[1]);
var sampler=new WdlResamplingSampleProvider(wav.ToSampleProvider(),16000);
var pcm=new SampleToWaveProvider16(sampler);
var buffer=new byte[3200];int count,total=0;var results=new List<string>();
while((count=pcm.Read(buffer,0,buffer.Length))>0){total+=count;if(recognizer.AcceptWaveform(buffer,count))results.Add(recognizer.Result());}
results.Add(recognizer.FinalResult());
if(total<16000)throw new Exception("Audio fixture is too short");
foreach(var result in results){using var doc=JsonDocument.Parse(result);if(!doc.RootElement.TryGetProperty("text",out var text)||text.ValueKind!=JsonValueKind.String)throw new Exception("Invalid Vosk result");Console.WriteLine("Recognition: "+text.GetString());}
Console.WriteLine("Piper WAV and Vosk pipeline loaded and processed "+total+" PCM bytes (not an accuracy test).");