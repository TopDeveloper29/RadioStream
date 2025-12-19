using System.Text.Json;

namespace RadioStream.Server;

public class ApiSettings
{
    public string? MediaUrl { get; set; } = null;
    public float Volume { get; set; } = 50;
    private static FileInfo SettingsFile { get; set; } = new FileInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Settings.db"));
    private static JsonSerializerOptions JsonOption = new() { WriteIndented = true };
    public static ApiSettings Load()
    {
        if (SettingsFile.Exists)
        {
            var Json = File.ReadAllText(SettingsFile.FullName);
            return JsonSerializer.Deserialize<ApiSettings>(Json, JsonOption) ?? new ApiSettings();
        }
        else
        { 
            return new ApiSettings();
        }
    }
    public void Save()
    {
        var Json = JsonSerializer.Serialize(this, JsonOption);
        File.WriteAllText(SettingsFile.FullName, Json);
    }


}
