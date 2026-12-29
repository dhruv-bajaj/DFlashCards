using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Collections.ObjectModel;
namespace DFlashCards;

public partial class MainWindow : Window
{
    readonly List<Entry> library = Library.Load();
    readonly ObservableCollection<Card> drafts = new();
    List<Card> study = new();
    CancellationTokenSource? pending;
    string target = "";
    int index;
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--test") { Test(args); return; }
        using var mutex = new Mutex(true, "Local\\DFlashCardsDesktop", out var first);
        if (!first) { MessageBox.Show("DFlashCards is already open."); return; }
        try { new Application().Run(new MainWindow()); }
        catch (Exception e) { MessageBox.Show(e.GetBaseException().Message, "DFlashCards"); }
    }
    public MainWindow()
    {
        InitializeComponent();
        var icon = new System.Windows.Media.Imaging.IconBitmapDecoder(new Uri("pack://application:,,,/DFlashCards;component/DFlashCards.ico"), System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        Brand.Source = icon.Frames.OrderBy(frame => frame.PixelWidth).Last();
        Drafts.ItemsSource = drafts; Setup(); RefreshDecks(); LabelDrafts();
        Closing += (_, e) => { if ((pending != null || drafts.Count > 0) && !Confirm("Stop generation and discard unsaved drafts?")) e.Cancel = true; else pending?.Cancel(); };
    }
    bool Confirm(string s) => MessageBox.Show(this, s, "DFlashCards", MessageBoxButton.YesNo) == MessageBoxResult.Yes;
    void AddFiles(IEnumerable<string> files)
    {
        foreach (var path in files) if (!Files.Items.Contains(path)) Files.Items.Add(path); if (Deck.Text.Trim() == "" && Files.Items.Count > 0) Deck.Text = Path.GetFileNameWithoutExtension((string)Files.Items[0]); Validate();
        Status.Text = $"{Files.Items.Count} files selected. Each section runs locally in sequence.";
    }
    void PickFiles(object s, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Multiselect = true, Filter = "Study materials|" + Import.Formats };
        if (dialog.ShowDialog() == true) AddFiles(dialog.FileNames);
    }
    void PickFolder(object s, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog();
        if (dialog.ShowDialog() != true) return;
        try { AddFiles(Import.Folder(dialog.FolderName)); } catch (Exception ex) { Status.Text = ex.Message; }
    }
    void Clear(object s, RoutedEventArgs e) { Files.Items.Clear(); Notes.Clear(); Validate(); Status.Text = "Sources cleared."; }
    void Cancel(object s, RoutedEventArgs e) => pending?.Cancel();

    async void Generate(object s, RoutedEventArgs e)
    {
        if (drafts.Count > 0) { Tabs.SelectedIndex = 2; Status.Text = "Save or discard the remaining drafts before starting again."; return; }
        target = Deck.Text.Trim();
        if (target == "" || (Files.Items.Count == 0 && string.IsNullOrWhiteSpace(Notes.Text))) { Status.Text = "Enter a deck name and add study material."; return; }
        pending = new(); var token = pending.Token;
        Models.IsEnabled = Inputs.IsEnabled = Start.IsEnabled = false; Stop.IsEnabled = true; Validate();
        Status.Text = "Reading sources…";
        var paths = Files.Items.Cast<string>().ToArray(); var notes = Notes.Text;
        var skipped = new List<string>();
        try
        {
            var parts = await Task.Run(() =>
            {
                var list = new List<Passage>();
                foreach (var path in paths)
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        var sections = Import.Read(path).SelectMany(Import.Split).ToList();
                        if (sections.Count == 0) skipped.Add(Path.GetFileName(path));
                        list.AddRange(sections);
                    }
                    catch (Exception) { skipped.Add(Path.GetFileName(path)); }
                }
                list.AddRange(Import.Split(new("Pasted notes", notes)));
                return list;
            }, token);
            if (parts.Count == 0) { Status.Text = "No readable text found. Scans and encrypted files require conversion."; return; }
            var seen = library.Where(x => x.Deck == target).Select(x => x.Card.Question).ToHashSet(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < parts.Count; i++)
            {
                token.ThrowIfCancellationRequested();
                Status.Text = $"Section {i + 1} of {parts.Count}   /   {parts[i].Source}   /   {drafts.Count} drafts";
                try
                {
                    foreach (var card in await Generator.Generate(parts[i], token))
                        if (seen.Add(card.Question)) drafts.Add(card);
                }
                catch (Exception err) when (err is System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException) { skipped.Add(parts[i].Source); }
                LabelDrafts();
            }
            Status.Text = $"{drafts.Count} new cards with matching excerpts. Duplicate questions and unmatched quotes were filtered.";
        }
        catch (OperationCanceledException) { Status.Text = token.IsCancellationRequested ? "Stopped. Completed drafts are available." : "Ollama timed out."; }
        catch (Exception ex) { Status.Text = "Generation interrupted. Check Ollama and the selected model. " + ex.Message; }
        finally
        {
            if (skipped.Count > 0) Status.Text += $" Skipped {skipped.Count} files or sections, including {skipped[0]}.";
            pending.Dispose(); pending = null; Models.IsEnabled = Inputs.IsEnabled = Start.IsEnabled = true; Stop.IsEnabled = false;
            LabelDrafts(); if (drafts.Count > 0 && Tabs.SelectedIndex == 1) Tabs.SelectedIndex = 2;
        }
    }
    void SaveAll(object s, RoutedEventArgs e) => Save(true);
    void SaveSelected(object s, RoutedEventArgs e) => Save(false);
    void Save(bool all)
    {
        var batch = drafts.Where(c => all || c.Selected).ToList();
        if (batch.Count == 0) { Status.Text = "No cards selected."; return; }
        var entries = batch.Select(c => new Entry(target, c)).ToList();
        try { Library.Save([.. library, .. entries]); } catch (Exception err) { Status.Text = "Save failed. " + err.Message; return; }
        library.AddRange(entries);
        foreach (var c in batch) drafts.Remove(c);
        LabelDrafts(); Search.Clear(); RefreshDecks(target); if (drafts.Count == 0 && pending == null) { Files.Items.Clear(); Notes.Clear(); Deck.Clear(); Validate(); Tabs.SelectedIndex = 3; }
        Status.Text = $"Saved {entries.Count} cards to {target}.";
    }
    void Discard(object s, RoutedEventArgs e)
    {
        if (pending != null) { Status.Text = "Stop generation on the Generate tab first."; return; }
        if (drafts.Count > 0 && Confirm("Discard all remaining drafts?")) { drafts.Clear(); LabelDrafts(); Status.Text = "Drafts discarded."; }
    }
}
