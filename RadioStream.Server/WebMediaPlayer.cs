using NAudio.Wave;

namespace RadioStream.Server;

public class WebMediaPlayer
{
    private BufferedWaveProvider? bufferedWaveProvider { get; set; }
    private IWavePlayer? waveOut { get; set; }
    private bool MediaDownloaded { get; set; }
    private HttpClient? WebMediaClient { get; set; }
    private VolumeWaveProvider16? VolumeProvider { get; set; }
    public bool IsVolumeSetReady
    {
        get
        {
            if (VolumeProvider != null)
            {
                return true;
            }
            return false;
        }
    }
    public float Volume
    {
        get => (VolumeProvider?.Volume * 50) ?? 0;
        set => VolumeProvider?.Volume = (value / 50);
    }

    public StreamingPlaybackState Status { get; private set; }

    public WebMediaPlayer(string Url)
    {
        Status = StreamingPlaybackState.Buffering;
        ThreadPool.QueueUserWorkItem(StreamMp3, Url);
    }

    public void PlayPause()
    {
        if (waveOut == null)
            return;

            if (Status == StreamingPlaybackState.Play)
            {
                waveOut.Pause();
                Status = StreamingPlaybackState.Pause;
            }
            else
            {
                waveOut.Play();
                Status = StreamingPlaybackState.Play;
            }

    }
    public void Stop()
    {
        Status = StreamingPlaybackState.Stopped;
        waveOut?.Stop();
        waveOut?.Dispose();
        waveOut = null;
        bufferedWaveProvider = null;
        WebMediaClient = null;
    }

    private void StreamMp3(object state)
    {
        MediaDownloaded = false;
        var url = (string)state;
        if (WebMediaClient == null) WebMediaClient = new HttpClient();
        Stream stream;
        try
        {
            stream = WebMediaClient.GetStreamAsync(url).Result;
        }
        catch (Exception e)
        {
            ApiServer.Log(e, LogLevel.Error);
            return;
        }

        var buffer = new byte[16384 * 4];
        IMp3FrameDecompressor decompressor = null;
        try
        {
            using (stream)
            {
                var readFullyStream = new WebMediaStream(stream);
                do
                {
                    if (IsBufferNearlyFull)
                    {
                        Thread.Sleep(500);
                    }
                    else
                    {
                        Mp3Frame frame;
                        try
                        {
                            frame = Mp3Frame.LoadFromStream(readFullyStream);
                        }
                        catch (EndOfStreamException)
                        {
                            MediaDownloaded = true;
                            break;
                        }
                        if (frame == null) break;

                        if (decompressor == null)
                        {
                            decompressor = CreateFrameDecompressor(frame);
                            bufferedWaveProvider = new BufferedWaveProvider(decompressor.OutputFormat);
                            bufferedWaveProvider.BufferDuration = TimeSpan.FromSeconds(20);
                        }

                        if (bufferedWaveProvider != null)
                        {
                            var decompressed = decompressor.DecompressFrame(frame, buffer, 0);
                            bufferedWaveProvider.AddSamples(buffer, 0, decompressed);

                            if (bufferedWaveProvider != null && waveOut == null)
                            {
                                CreateWaveOut();
                            }
                        }
                    }

                } while (Status != StreamingPlaybackState.Stopped);

                decompressor?.Dispose();
            }
        }
        finally
        {
            decompressor?.Dispose();
        }
    }
    private static IMp3FrameDecompressor CreateFrameDecompressor(Mp3Frame frame)
    {
        WaveFormat waveFormat = new Mp3WaveFormat(frame.SampleRate, frame.ChannelMode == ChannelMode.Mono ? 1 : 2,
            frame.FrameLength, frame.BitRate);
        return new AcmMp3FrameDecompressor(waveFormat);
    }

    private bool IsBufferNearlyFull => bufferedWaveProvider != null && bufferedWaveProvider.BufferLength - bufferedWaveProvider.BufferedBytes < bufferedWaveProvider.WaveFormat.AverageBytesPerSecond / 4;

    private void CreateWaveOut()
    {
        if (waveOut == null && bufferedWaveProvider != null)
        {
            waveOut = new WaveOutEvent
            {
                DesiredLatency = 200 // ms (optional, helps with streaming)
            };

            VolumeProvider = new VolumeWaveProvider16(bufferedWaveProvider)
            {
                Volume = ApiServer.Settings.Volume / 50
            };

            waveOut.Init(VolumeProvider);
            waveOut.Play();

            Status = StreamingPlaybackState.Play;
        }
    }


}

public enum StreamingPlaybackState
{
    Stopped,
    Play,
    Buffering,
    Pause
}
