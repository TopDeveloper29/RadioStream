using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RadioStream.Server;

public class ApiServer
{
    public static ApiSettings Settings { get; set; } = ApiSettings.Load();
    private WebMediaPlayer? MediaPlayer { get; set; }
    private HttpListenerResponse? LastResonse;
    private readonly string LocalUrl = $"http://{GetLocalIPAddress()}:2829/";

    public async Task Start(string? Port)
    {
        if (Settings.MediaUrl != null)
        {
            MediaPlayer = new WebMediaPlayer();
            await MediaPlayer.Start(Settings.MediaUrl);
        }

        // Create an HTTP listener
        HttpListener listener = new();
        var Url = Port != null ? LocalUrl.Replace("2829", Port) : LocalUrl;
        var FwPort = int.Parse(Url.Split(":").Last().TrimEnd('/'));
        FirewallHelper.AddInboundPortRuleIfMissing($"RadioStream.Server ({FwPort})", FwPort);
        listener.Prefixes.Add(Url);
        listener.Start();

        Log($"Listening for requests at {Url}", LogLevel.Information);

        // Handle requests asynchronously
        Task.Run(() => HandleRequests(listener));

        Console.ReadLine();
        listener.Stop();
    }

    private async Task HandleRequests(HttpListener listener)
    {
        try
        {
            while (listener.IsListening)
            {
                var context = await listener.GetContextAsync();
                var request = context.Request;
                LastResonse = context.Response;

                Log($"{request.Url?.AbsolutePath}{request.Url?.Query}", LogLevel.Information);

                // Basic routing
                switch (request.Url?.AbsolutePath.ToLower())
                {
                    case "/setmediaurl":
                    case "/smu":
                        var Url = request.Url.Query.Split(["?url="], StringSplitOptions.None).Last();
                        Settings.MediaUrl = Url;
                        Settings.Save();

                        try
                        {
                            MediaPlayer?.Stop();
                            MediaPlayer = null;
                            MediaPlayer = new WebMediaPlayer();
                            await MediaPlayer.Start(Settings.MediaUrl ?? Url);
                            Thread.Sleep(3000);
                            MediaPlayer.Volume = Settings.Volume;
                            Log($"[SetMediaUrl] MediaPlayer is now {MediaPlayer.Status} at {MediaPlayer.Volume}%", LogLevel.Sucess);
                            ApiReturn(MediaPlayer.Status.ToString());
                        }
                        catch (Exception ex)
                        {
                            Log("[SetMediaUrl]" + ex, LogLevel.Error);
                            ApiReturn("505 - internal server error");
                        }

                        break;
                    case "/getmediaurl":
                    case "/gmu":
                        try
                        {
                            Log($"[GetMediaUrl] Url: {Settings.MediaUrl ?? "N/A"}", LogLevel.Sucess);
                            ApiReturn(Settings.MediaUrl ?? "N/A");
                        }
                        catch (Exception ex)
                        {
                            Log("[SetMediaUrl]" + ex, LogLevel.Error);
                            ApiReturn("505 - internal server error");
                        }

                        break;
                    case "/favicon.ico":
                        break;
                    case "/service-worker.js":
                        Log("Server starting...", LogLevel.Information);
                        break;
                    case "/sync":
                    case "/s":
                        try
                        {
                            if (Settings.MediaUrl == null)
                                return;

                            var WasPlaying = MediaPlayer?.Status == StreamingPlaybackState.Play;
                            MediaPlayer?.Stop();
                            MediaPlayer = null;
                            MediaPlayer = new WebMediaPlayer();
                            if (await MediaPlayer.Start(Settings.MediaUrl))
                            {
                                Thread.Sleep(3000);
                                MediaPlayer.Volume = Settings.Volume;

                                if (WasPlaying)
                                    MediaPlayer.PlayPause();

                                Log($"[Sync] MediaPlayer is now {MediaPlayer.Status} at {MediaPlayer.Volume}%", LogLevel.Sucess);
                            }
                            else
                            {
                                Log($"[Sync] MediaPlayer do not start (check if media url is valid)", LogLevel.Warning);
                            }
                            ApiReturn(MediaPlayer.Status.ToString());
                        }
                        catch (Exception ex)
                        {
                            Log("[Sync]" + ex, LogLevel.Error);
                            ApiReturn("505 - internal server error");
                        }

                        break;
                    case "/playpause":
                    case "/pp":
                        try
                        {
                            if (MediaPlayer == null || Settings.MediaUrl == null) throw new Exception("MediaPlayer was null");

                            if (MediaPlayer.Status == StreamingPlaybackState.Stopped)
                                if (!await MediaPlayer.Start(Settings.MediaUrl))
                                    return;

                            MediaPlayer.PlayPause();
                            Log($"[PlayPause] MediaPlayer is now {MediaPlayer.Status}", LogLevel.Sucess);
                            ApiReturn(MediaPlayer.Status.ToString());
                        }
                        catch (Exception ex)
                        {
                            Log("[PlayPause]" + ex, LogLevel.Error);
                        }

                        break;
                    case "/getstate":
                    case "/gs":
                        try
                        {
                            if (MediaPlayer == null) throw new Exception("MediaPlayer was null");

                            ApiReturn(MediaPlayer.Status.ToString());
                            Log($"[GetState] MediaPlayer is now {MediaPlayer.Status}", LogLevel.Sucess);
                        }
                        catch (Exception ex)
                        {
                            Log("[GetState]" + ex, LogLevel.Error);
                            ApiReturn("505 - internal server error");
                        }
                        break;
                    case "/setvolume":
                    case "/sv":
                        try
                        {
                            if (MediaPlayer == null) throw new Exception("MediaPlayer was null");


                            var Volume = request.Url.Query.Split(["?percent="], StringSplitOptions.None).Last();
                            if (float.TryParse(Volume, out var ParsedVolume))
                            {
                                Settings.Volume = ParsedVolume;
                                Settings.Save();
                                MediaPlayer.Volume = ParsedVolume;
                                Log($"[SetVolume] MediaPlayer is now {MediaPlayer.Status} at {MediaPlayer.Volume}%", LogLevel.Sucess);
                                ApiReturn(MediaPlayer.Volume.ToString());
                            }
                        }
                        catch (Exception ex)
                        {
                            Log("[SetVolume]" + ex, LogLevel.Error);
                            ApiReturn("505 internal server error");
                        }
                        break;
                    case "/getvolume":
                    case "/gv":
                        try
                        {
                            if (MediaPlayer == null) throw new Exception("MediaPlayer was null");

                            ApiReturn(MediaPlayer.Volume.ToString());
                            Log($"[GetVolume] MediaPlayer is {MediaPlayer.Status} at {MediaPlayer.Volume}%", LogLevel.Sucess);

                        }
                        catch (Exception ex)
                        {
                            Log("[GetVolume]" + ex, LogLevel.Error);
                            ApiReturn("505 - internal server error");
                        }
                        break;

                    default:
                        Log($"User request page that do not exist", LogLevel.Warning);
                        ApiReturn("404 - Not Found");
                        break;
                }
            }

        }
        catch (Exception e) { Log(e, LogLevel.Error); }

    }
    public static void Log(object Message, LogLevel Level = LogLevel.None)
    {
        Console.ForegroundColor = Level switch
        {
            LogLevel.Error => ConsoleColor.Red,
            LogLevel.Warning => ConsoleColor.Yellow,
            LogLevel.Information => ConsoleColor.Blue,
            LogLevel.Sucess => ConsoleColor.Green,
            _ => ConsoleColor.White,
        };
        Console.Write(Level);
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write($" | {Message} | ");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(DateTime.Now);
        File.AppendAllText($@"{AppDomain.CurrentDomain.BaseDirectory}\ApiServer.log", Level + $"{Level} | {Message} | {DateTime.Now}\n");
        Console.ForegroundColor = ConsoleColor.White;

    }
    private async void ApiReturn(string Message)
    {
        if (LastResonse != null)
        {
            Log($"ApiReturn: {Message}", LogLevel.Information);
            LastResonse.StatusCode = 200;
            byte[] buffer = Encoding.UTF8.GetBytes(Message);
            LastResonse.ContentLength64 = buffer.Length;
            await LastResonse.OutputStream.WriteAsync(buffer);
        }
        else
        {
            Log("Could not return value, LastResponse was null", LogLevel.Warning);
        }
    }
    private static string GetLocalIPAddress()
    {
        var host = Dns.GetHostEntry(Dns.GetHostName());
        foreach (var ip in host.AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                return ip.ToString();
            }
        }
        throw new Exception("No network adapters with an IPv4 address in the system!");
    }
}

public enum LogLevel
{
    None = -1,
    Information = 1,
    Warning = 2,
    Error = 3,
    Sucess = 0
}
