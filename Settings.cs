using System.IO;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DFlashCards;

class Preferences
{
    public bool Light { get; set; }
    public bool Updates { get; set; } = true;
    public string Model { get; set; } = "gemma4:e2b";
    static string FileName => Path.Combine(Path.GetDirectoryName(Library.FileName)!, "preferences.json");
    public static Preferences Current = Read();
    static Preferences Read()
    {
        try { return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(FileName)) ?? new(); }
        catch (Exception) { return new(); }
    }
    public void Write()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
        File.WriteAllText(FileName, JsonSerializer.Serialize(this));
    }
}
public partial class MainWindow
{
    static readonly Version BuildVersion = typeof(MainWindow).Assembly.GetName().Version!;
    const string ReleasePage = "https://github.com/dhruv-bajaj/DFlashCards/releases/latest";
    static readonly HttpClient updates = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 1048576 };
    void Setup()
    {
        Light.IsChecked = Preferences.Current.Light; Auto.IsChecked = Preferences.Current.Updates;
        Theme(); VersionLabel.Text = "DFlashCards  " + BuildVersion.ToString(3);
        Loaded += async (_, _) =>
        {
            if (Preferences.Current.Updates) _ = CheckRelease(false);
            await RefreshModels(false);
        };
    }
    void Theme()
    {
        void Set(string key, string dark, string light) => Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(Preferences.Current.Light ? light : dark));
        Set("Base", "#0D111B", "#EFF1F8");
        Set("Surface", "#151B27", "#FFFFFF");
        Set("Field", "#101620", "#FFFFFF");
        Set("Ink", "#EFF3FA", "#191D34");
        Set("Muted", "#B0BDCD", "#535D77");
        Set("Card", "#252E3E", "#EEF0FA");
        Set("Line", "#354154", "#CAD0E0");
        Set("Selected", "#1A493F", "#E4E5FF");
        Set("Accent", "#68EDBD", "#4942CE");
        Set("OnAccent", "#092D26", "#FFFFFF");
        Set("Warning", "#FFCB92", "#9D450B");
        ModelStatus.Text = "Local  /  " + Preferences.Current.Model;
    }
    void Options(object s, RoutedEventArgs e)
    {
        Preferences.Current.Light = Light.IsChecked == true; Preferences.Current.Updates = Auto.IsChecked == true;
        Theme(); try { Preferences.Current.Write(); } catch (Exception ex) { Status.Text = ex.Message; }
    }
    async void Reload(object s, RoutedEventArgs e) => await RefreshModels(true);
    async Task RefreshModels(bool manual)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            var data = await Generator.client.GetFromJsonAsync<JsonElement>("http://127.0.0.1:11434/api/tags", timeout.Token);
            var names = data.GetProperty("models").EnumerateArray().Where(m => !m.TryGetProperty("remote_host", out _))
                .Select(m => m.GetProperty("name").GetString()!).Where(n => !n.Contains("cloud", StringComparison.OrdinalIgnoreCase)).ToArray();
            Models.ItemsSource = names; Models.SelectedItem = Preferences.Current.Model;
            ModelStatus.Text = Models.SelectedIndex < 0 ? "Choose a model in Settings" : "Ollama  /  " + Preferences.Current.Model;
            if (manual) Status.Text = $"Connected to Ollama. Found {names.Length} local models.";
        }
        catch (Exception) { ModelStatus.Text = "Ollama offline"; if (manual) Status.Text = "Start Ollama on port 11434 and try again."; }
    }
    void ChooseModel(object s, SelectionChangedEventArgs e)
    {
        if (Models.SelectedItem is not string model || model == Preferences.Current.Model) return;
        Preferences.Current.Model = model; Options(s, e); Status.Text = "Selected " + model;
    }
    internal static Version ParseRelease(JsonElement data)
    {
        string tag = data.GetProperty("tag_name").GetString()!;
        if (data.GetProperty("draft").GetBoolean() || data.GetProperty("prerelease").GetBoolean() ||
            !tag.StartsWith('v') || !Version.TryParse(tag[1..], out var v) || v.Build < 0 ||
            !data.GetProperty("assets").EnumerateArray().Any(a => a.GetProperty("name").GetString() == "DFlashCards-Setup.exe" && a.GetProperty("state").GetString() == "uploaded")) throw new InvalidDataException();
        return new Version(v.Major, v.Minor, v.Build, 0);
    }
    async Task CheckRelease(bool manual)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/dhruv-bajaj/DFlashCards/releases/latest");
            req.Headers.UserAgent.ParseAdd("DFlashCards/" + BuildVersion.ToString(3));
            using var response = await updates.SendAsync(req);
            response.EnsureSuccessStatusCode();
            var version = ParseRelease(await response.Content.ReadFromJsonAsync<JsonElement>());
            if (version > BuildVersion) { Update.Content = "Get version " + version.ToString(3); Update.Visibility = Visibility.Visible; }
            if (manual) Status.Text = version > BuildVersion ? "A newer installer is available." : "You have the latest version.";
        }
        catch (Exception) { if (manual) Status.Text = "Could not verify the latest release. Try Open releases."; }
    }
    async void CheckNow(object s, RoutedEventArgs e) => await CheckRelease(true);
    void OpenRelease(object s, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(ReleasePage) { UseShellExecute = true }); } catch (Exception ex) { Status.Text = ex.Message; }
    }
}
