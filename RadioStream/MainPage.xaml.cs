using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using RadioStream.Class;
using RadioStream.Server;

namespace RadioStream;

public sealed partial class MainPage : Page
{
    private bool UserManipulating { get; set; } = false;
    private RadioStreamApiClient ApiClient { get; set; } = new RadioStreamApiClient();
    private CancellationTokenSource? CurrentUpdateTask_Cts { get; set; }
    private Task? CurrentUpdateTask { get; set; }
    public MainPage() => InitializeComponent();

    #region Page handlers
    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        CurrentUpdateTask = UpdateTask();
        if (!string.IsNullOrWhiteSpace(ClientSettings.CurrentSettings.ApiUrl))
        {
            ApiUrl.Text = ClientSettings.CurrentSettings.ApiUrl;
            var Media_Url = await ApiClient.GetMediaUrl();
            if (!string.IsNullOrWhiteSpace(Media_Url))
            {
                MediaUrl.Text = Media_Url;
                var State = await ApiClient.GetState();
                UpdateButtonIcon(State);
                var Volume = await ApiClient.GetVolume();
                SetVolume(Volume);
                SetEnable(true);
                CurrentUpdateTask.Start();
            }
        }
    }
    private async void MediaUrl_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        if (IsValidUrl(sender.Text))
        {
            MainInfoBar.Visibility = Visibility.Collapsed;
            await ApiClient.SetMediaUrl(sender.Text);
            SetEnable(true);
        }
        else
        {
            MainInfoBar.Severity = InfoBarSeverity.Warning;
            MainInfoBar.Message = "Please specify a valid url";
            MainInfoBar.Visibility = Visibility.Visible;
            MainInfoBar.IsOpen = true;
            SetEnable(false);
        }
    }
    private async void ApiUrl_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        if (IsValidUrl(sender.Text))
        {
            CurrentUpdateTask_Cts?.Cancel();
            CurrentUpdateTask = UpdateTask();
            CurrentUpdateTask.Start();
            MainInfoBar.Visibility = Visibility.Collapsed;
            ClientSettings.CurrentSettings.ApiUrl = sender.Text;
            ClientSettings.CurrentSettings.Save();
            SetEnable(true);
            MediaUrl.Text = await ApiClient.GetMediaUrl();
            Volume.Value = (double)await ApiClient.GetVolume();
        }
        else
        {
            MainInfoBar.Severity = InfoBarSeverity.Warning;
            MainInfoBar.Message = "Please specify a valid url";
            MainInfoBar.Visibility = Visibility.Visible;
            MainInfoBar.IsOpen = true;
            SetEnable(false);
        }
    }
    private void Volume_ManipulationStarted(object sender, Microsoft.UI.Xaml.Input.ManipulationStartedRoutedEventArgs e) => UserManipulating = true;

    private async void Volume_ManipulationCompleted(object sender, Microsoft.UI.Xaml.Input.ManipulationCompletedRoutedEventArgs e)
    {
        var NewVolume = await ApiClient.SetVolume((float)Volume.Value);
        SetVolume(NewVolume);
        UserManipulating = false;
    }
    private void MainInfoBar_CloseButtonClick(InfoBar sender, object args) => MainInfoBar.Visibility = Visibility.Collapsed;
    private async void PlayPauseButton_Click(object sender, RoutedEventArgs e)
    {
        var NewState = await ApiClient.PlayPause();
        UpdateButtonIcon(NewState);
    }
    private async void Sync_Click(object sender, RoutedEventArgs e) => await ApiClient.Sync();

    #endregion

    #region Helper method
    public static bool IsValidUrl(string urlString)
    {
        // Attempt to create an absolute URI from the input string.
        bool result = Uri.TryCreate(urlString, UriKind.Absolute, out Uri? validatedUri);

        // Check if TryCreate was successful AND the scheme is http or https.
        if (result && (validatedUri?.Scheme == Uri.UriSchemeHttp || validatedUri?.Scheme == Uri.UriSchemeHttps))
        {
            return true;
        }

        return false;
    }
    private void SetEnable(bool Enabled)
    {
        Volume.IsEnabled = Enabled;
        PlayPauseButton.IsEnabled = Enabled;
        MediaUrl.IsEnabled = Enabled;
    }
    private void UpdateButtonIcon(string NewState)
    {
        if (NewState == "Play")
            PlayPauseIcon.Glyph = "\uE769";
        else
            PlayPauseIcon.Glyph = "\uE768";

    }
    private void SetVolume(float NewVolume)
    {
        VolumeText.Text = Math.Round(NewVolume,0) + "%";
        Volume.Value = (double)NewVolume;
    }
    private Task UpdateTask()
    {
        CurrentUpdateTask_Cts = new CancellationTokenSource();
        return new Task(async () =>
        {
            var Exit = false;

            while (Exit == false)
            {
                var State = await ApiClient.GetState();
                var Volume = await ApiClient.GetVolume();
                DispatcherQueue.TryEnqueue(() =>
                {
                    UpdateButtonIcon(State);

                    if(UserManipulating == false)
                        SetVolume(Volume);

                    Exit = (IsLoaded == false);
                });
                Thread.Sleep(1500);
            }
        },CurrentUpdateTask_Cts.Token);
    }
    #endregion

}
