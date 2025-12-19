using System.Text.Json;

namespace RadioStream.Server;

public class ClientSettings
{
    public string? ApiUrl { get; set; } = null;
    private static FileInfo SettingsFile { get; set; } = new FileInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Settings.db"));
    private static JsonSerializerOptions JsonOption = new() { WriteIndented = true };
    public static ClientSettings CurrentSettings = Load();

    public static ClientSettings Load()
    {
        if (SettingsFile.Exists)
        {
            var Json = File.ReadAllText(SettingsFile.FullName);
            return JsonSerializer.Deserialize<ClientSettings>(Json, JsonOption) ?? new ClientSettings();
        }
        else
        { 
            return new ClientSettings();
        }
    }
    public void Save()
    {
        var Json = JsonSerializer.Serialize(this, JsonOption);
        File.WriteAllText(SettingsFile.FullName, Json);
    }


}
