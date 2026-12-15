using System.Diagnostics;
using System.Globalization;
using System.Text;
using NAudio.Wave;
namespace NovaCompanion;
internal sealed class PartialVoiceException:Exception{}
internal static class PiperPlayback {

    internal static async Task PlayAsync(string text,string pack,int rate,int style,int output,float volume,Action<double> meter,Action<WaveOutEvent,long> onStarted,CancellationToken token){
        var exe=System.IO.Path.Combine(pack,"piper","piper.exe");var model=System.IO.Path.Combine(pack,"pt_BR-faber-medium.onnx");
        if(!System.IO.File.Exists(exe)||!System.IO.File.Exists(model)||!System.IO.File.Exists(model+".json"))throw new System.IO.FileNotFoundException();
        using var config=System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(model+".json"));
        int sampleRate=config.RootElement.GetProperty("audio").GetProperty("sample_rate").GetInt32();
        if(sampleRate<8000||sampleRate>48000)throw new InvalidOperationException("Formato inválido");
        var psi=new ProcessStartInfo(exe){WorkingDirectory=System.IO.Path.GetDirectoryName(exe)!,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardInputEncoding=new UTF8Encoding(false)};
        foreach(var arg in new[]{"--model",model,"--output_raw","--length_scale",Math.Clamp(1.0-rate*.075+(style==1?.12:style==2?-.10:0),.6,1.6).ToString(CultureInfo.InvariantCulture),"--sentence_silence",style==1?"0.35":style==2?"0.12":"0.2"})psi.ArgumentList.Add(arg);
        using var process=Process.Start(psi)??throw new InvalidOperationException();
        using var reg=token.Register(()=>{try{if(!process.HasExited)process.Kill(true);}catch{}});
        var errors=process.StandardError.ReadToEndAsync();
        var provider=new BufferedWaveProvider(new WaveFormat(sampleRate,16,1)){BufferDuration=TimeSpan.FromSeconds(4),ReadFully=true};
        using var player=new WaveOutEvent{DeviceNumber=output,DesiredLatency=100};
        bool started=false;var clock=Stopwatch.StartNew();
        try{
            player.Init(new AvatarMeterProvider(provider,meter));player.Volume=volume;
            await process.StandardInput.WriteLineAsync(text.Replace("\r"," ").Replace("\n"," "));process.StandardInput.Close();
            var bytes=new byte[8194];int carry=0;
            void StartPlayback(){
                if(started)return;token.ThrowIfCancellationRequested();
                player.Play();started=true;
                onStarted(player,clock.ElapsedMilliseconds);
            }
            while(true){
                int n=await process.StandardOutput.BaseStream.ReadAsync(bytes.AsMemory(carry,8192),token);
                if(n==0)break;
                n+=carry;int aligned=n&~1;
                while(provider.BufferLength-provider.BufferedBytes<aligned){
                    token.ThrowIfCancellationRequested();if(started&&player.PlaybackState!=PlaybackState.Playing)throw new PartialVoiceException();
                    await Task.Delay(20,token);
                }
                if(aligned>0)provider.AddSamples(bytes,0,aligned);
                carry=n-aligned;if(carry>0)bytes[0]=bytes[aligned];
                if(!started&&provider.BufferedDuration.TotalMilliseconds>=150)StartPlayback();
            }
            await process.WaitForExitAsync(token);await errors;
            if(process.ExitCode!=0||(!started&&provider.BufferedBytes==0))throw new InvalidOperationException("Piper sem áudio");
            if(!started)StartPlayback();
            while(provider.BufferedBytes>0){token.ThrowIfCancellationRequested();if(player.PlaybackState!=PlaybackState.Playing)throw new PartialVoiceException();await Task.Delay(40,token);}
            await Task.Delay(200,token);
        }catch(OperationCanceledException){throw;}
        catch when(started){throw new PartialVoiceException();}
        finally{try{player.Stop();}catch{}try{if(!process.HasExited)process.Kill(true);}catch{}provider.ClearBuffer();}
    }
}
internal sealed class AvatarMeterProvider : IWaveProvider {
    private readonly IWaveProvider source;private readonly Action<double> level;
    public AvatarMeterProvider(IWaveProvider source,Action<double> level){this.source=source;this.level=level;}
    public WaveFormat WaveFormat=>source.WaveFormat;
    public int Read(byte[] buffer,int offset,int count){
        int n=source.Read(buffer,offset,count);double sum=0;int samples=0;
        if(WaveFormat.BitsPerSample==16&&WaveFormat.Encoding==WaveFormatEncoding.Pcm){
            for(int i=offset;i+1<offset+n;i+=2){short v=(short)(buffer[i]|buffer[i+1]<<8);double x=v/32768d;sum+=x*x;samples++;}
        }
        level(samples>0?Math.Sqrt(sum/samples):0);return n;
    }
}