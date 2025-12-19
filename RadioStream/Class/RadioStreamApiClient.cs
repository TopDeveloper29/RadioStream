using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using RadioStream.Server;

namespace RadioStream.Class;

internal class RadioStreamApiClient
{
    private HttpClient ApiClient = new HttpClient();
    public async Task<string> GetMediaUrl()
    {
        if (!string.IsNullOrWhiteSpace(ClientSettings.CurrentSettings.ApiUrl))
        {
            try
            {
                var Result = await ApiClient.GetAsync($"{ClientSettings.CurrentSettings.ApiUrl}/gmu");
                if (Result != null)
                {
                    var Url = await Result.Content.ReadAsStringAsync();
                    Debug.WriteLine("URL:" + Url);
                    return Url;
                }
            }
            catch 
            {
                return string.Empty;    
            }
   
        }
        return string.Empty;

    }
    public async Task SetMediaUrl(string Url)
    {
        if (!string.IsNullOrWhiteSpace(ClientSettings.CurrentSettings.ApiUrl))
        {
            try
            {
                var Result = await ApiClient.GetAsync($"{ClientSettings.CurrentSettings.ApiUrl}/smu?url={Url}");
            }
            catch
            { }
        }
    }
    public async Task Sync()
    {
        if (!string.IsNullOrWhiteSpace(ClientSettings.CurrentSettings.ApiUrl))
        {
            try
            {
                var Result = await ApiClient.GetAsync($"{ClientSettings.CurrentSettings.ApiUrl}/s");
            }
            catch
            { }
        }
    }
    public async Task<string> GetState()
    {
        if (!string.IsNullOrWhiteSpace(ClientSettings.CurrentSettings.ApiUrl))
        {
            try
            {
                var Result = await ApiClient.GetAsync($"{ClientSettings.CurrentSettings.ApiUrl}/gs");
                if (Result != null)
                    return await Result.Content.ReadAsStringAsync();
            }
            catch { }

        }
        return string.Empty;

    }
    public async Task<string> PlayPause()
    {
        if (!string.IsNullOrWhiteSpace(ClientSettings.CurrentSettings.ApiUrl))
        {
            try
            {
                var Result = await ApiClient.GetAsync($"{ClientSettings.CurrentSettings.ApiUrl}/pp");
                if (Result != null)
                    return await Result.Content.ReadAsStringAsync();
            }
            catch { }
        }
        return string.Empty;

    }
    public async Task<float> GetVolume()
    {
        if (!string.IsNullOrWhiteSpace(ClientSettings.CurrentSettings.ApiUrl))
        {
            try
            {
                var Result = await ApiClient.GetAsync($"{ClientSettings.CurrentSettings.ApiUrl}/gv");
                if (Result != null && Result.IsSuccessStatusCode)
                {
                    var Volume = await Result.Content.ReadAsStringAsync();
                    if (Volume != null && float.TryParse(Volume, out var RealVolume))
                        return RealVolume;
                }
            }catch { }
        }
        return 50;
    }
    public async Task<float> SetVolume(float TargetVolume)
    {
        if (!string.IsNullOrWhiteSpace(ClientSettings.CurrentSettings.ApiUrl))
        {
            try
            {
                var Result = await ApiClient.GetAsync($"{ClientSettings.CurrentSettings.ApiUrl}/sv?percent={TargetVolume}");
                if (Result != null && Result.IsSuccessStatusCode)
                {
                    var NewVolume = await Result.Content.ReadAsStringAsync();
                    if (NewVolume != null && float.TryParse(NewVolume, out var RealNewVolume))
                        return RealNewVolume;

                }
            }
            catch {  };
        }
        return 50;
    }
}
