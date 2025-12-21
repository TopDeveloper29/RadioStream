using RadioStream.Server;

public static class Program
{
    public static async Task Main(string[] args)
    {
        // Start API server
        var Server = new ApiServer();
        await Server.Start(args?.FirstOrDefault());
    }
}


