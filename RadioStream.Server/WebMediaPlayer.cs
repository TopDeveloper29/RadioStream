using System;
using NAudio.Wave;

namespace RadioStream.Server;

public class WebMediaPlayer
{
    private BufferedWaveProvider? BufferedWaveProvider { get; set; }
    private WaveOutEvent? WaveOut { get; set; }
    private bool MediaDownloaded { get; set; }
    private HttpClient? WebMediaClient { get; set; }
    private VolumeWaveProvider16? VolumeProvider { get; set; }
    private DateTime? LastPauseTime { get; set; }
    public event EventHandler? SyncIsRequired;
    public float Volume
    {
        get
        {
            try
            {
                if (VolumeProvider == null)
                    return 0;

                // Convert linear volume back to percent
                return (float)(Math.Log10(VolumeProvider.Volume) * 20 + 60) * 100f / 60f;
            }
            catch (Exception ex)
            {
                ApiServer.Log($"[VOLUME_GET] Fail to get volume, {ex.Message}", LogLevel.Error);
                return 5;
            }
        }
        set
        {
            try
            {
                if (VolumeProvider == null)
                    return;

                // Clamp input
                var percent = Math.Clamp(value, 0f, 100f);

                // Convert percent to dB range (-60 dB to 0 dB)
                var dB = (percent / 100f) * 60f - 60f;

                // Convert dB to linear gain
                VolumeProvider.Volume = (float)Math.Pow(10, dB / 20f);
            }
            catch (Exception ex)
            {
                ApiServer.Log($"[VOLUME_SET] Fail to set volume, {ex.Message}", LogLevel.Error);
            }
        }
    }

    public StreamingPlaybackState Status { get; private set; } = StreamingPlaybackState.Stopped;

    public async Task<bool> Start(string Url)
    {
        if (await IsUrlReachableAsync(Url))
        {
            Status = StreamingPlaybackState.Buffering;
            ThreadPool.QueueUserWorkItem(StreamMp3, Url);
            return true;
        }
        return false;
    }

    public void PlayPause()
    {
        if (WaveOut == null)
            return;

        if (Status == StreamingPlaybackState.Play)
        {
            LastPauseTime = DateTime.Now;
            WaveOut.Pause();
            Status = StreamingPlaybackState.Pause;
        }
        else
        {
            if (LastPauseTime != null && (DateTime.Now - LastPauseTime.Value).TotalMinutes > 15)
            {
                Stop();
                SyncIsRequired?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                WaveOut.Play();
                Status = StreamingPlaybackState.Play;
            }
        }

    }
    public void Stop()
    {
        if (WaveOut == null)
            return;

        Status = StreamingPlaybackState.Stopped;
        WaveOut?.Stop();
        WaveOut?.Dispose();
        WaveOut = null;
        BufferedWaveProvider = null;
        WebMediaClient = null;
    }

    private void StreamMp3(object state)
    {
        MediaDownloaded = false;
        var url = (string)state;
        WebMediaClient ??= new HttpClient();
        Stream stream;
        try
        {
            stream = WebMediaClient.GetStreamAsync(url).Result;
        }
        catch (Exception e)
        {
            ApiServer.Log(e, LogLevel.Error);
            Stop();
            return;
        }

        var buffer = new byte[16384 * 4];
        AcmMp3FrameDecompressor? decompressor = null;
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
                            BufferedWaveProvider = new(decompressor.OutputFormat)
                            {
                                BufferDuration = TimeSpan.FromSeconds(20)
                            };
                        }

                        if (BufferedWaveProvider != null)
                        {
                            var decompressed = decompressor.DecompressFrame(frame, buffer, 0);
                            BufferedWaveProvider.AddSamples(buffer, 0, decompressed);

                            if (BufferedWaveProvider != null && WaveOut == null)
                            {
                                CreateWaveOut();
                            }
                        }
                    }

                } while (Status != StreamingPlaybackState.Stopped);

                decompressor?.Dispose();
            }
        }
        catch
        {
            Stop();
        }
        finally
        {
            decompressor?.Dispose();
        }
    }
    private static AcmMp3FrameDecompressor CreateFrameDecompressor(Mp3Frame frame)
    {
        WaveFormat waveFormat = new Mp3WaveFormat(frame.SampleRate, frame.ChannelMode == ChannelMode.Mono ? 1 : 2,
            frame.FrameLength, frame.BitRate);
        return new AcmMp3FrameDecompressor(waveFormat);
    }

    private bool IsBufferNearlyFull => BufferedWaveProvider != null && BufferedWaveProvider.BufferLength - BufferedWaveProvider.BufferedBytes < BufferedWaveProvider.WaveFormat.AverageBytesPerSecond / 4;

    private void CreateWaveOut()
    {
        if (WaveOut == null && BufferedWaveProvider != null)
        {
            WaveOut = new WaveOutEvent
            {
                DesiredLatency = 200 // ms (optional, helps with streaming)
            };

            VolumeProvider = new VolumeWaveProvider16(BufferedWaveProvider)
            {
                Volume = ApiServer.Settings.Volume / 50
            };

            WaveOut.Init(VolumeProvider);
        }
    }

    public static async Task<bool> IsUrlReachableAsync(string url, int timeoutMs = 10000)
    {
        try
        {
            using var client = new HttpClient
            {
                Timeout = TimeSpan.FromMilliseconds(timeoutMs)
            };

            using var request = new HttpRequestMessage(HttpMethod.Head, url);
            using var response = await client.SendAsync(request);

            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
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
