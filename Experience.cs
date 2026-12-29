using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.IO;
namespace DFlashCards;

public partial class MainWindow
{
    static Visibility VisibleIf(bool condition) => condition ? Visibility.Visible : Visibility.Collapsed;
    void Home()
    {
        var empty = library.Count == 0;
        var count = library.Count(e => e.Card.Marked);
        FirstSteps.Visibility = VisibleIf(empty);
        HomeLibrary.Visibility = HomeCreate.Visibility = Existing.Visibility = Browser.Visibility = VisibleIf(!empty);
        NoDecks.Visibility = VisibleIf(empty);
        StudyTab.IsEnabled = !empty;
        if (empty) Summary.Text = "Your library is empty. Create your first deck below.";
        Eyebrow.Text = empty ? "GET STARTED" : study.Count > 0 ? "CURRENT SESSION" : "YOUR LIBRARY";
        Welcome.Text = empty ? "Turn notes into flashcards" : study.Count > 0 ? $"Continue at card {index + 1} of {study.Count}" : "Ready to study?";
        Intro.Text = empty ? "Import your material and review the suggested cards, or write your own." : count == 0 ? "Star any card during study to save it for revision." : $"{count} marked for revision. Pick up a session or practise the cards you starred.";
        MainAction.Content = empty ? "Import or paste notes" : study.Count > 0 ? "Resume study" : "Study all";
        SecondAction.Content = empty ? "Write a card" : count > 0 ? "Review marked" : "Shuffle all";
        Recent.ItemsSource = library.AsEnumerable().Reverse().GroupBy(x => x.Deck).Take(5).Select(g => new DeckRow(g.Key, g.Count(), g.Count(x => x.Card.Marked))).ToList();
    }
    void PrimaryAction(object s, RoutedEventArgs e)
    {
        if (library.Count == 0) GoCreate(s, e);
        else if (study.Count == 0) BeginSession(library, false);
        else Tabs.SelectedIndex = 5;
    }
    void SecondaryAction(object s, RoutedEventArgs e)
    {
        if (library.Count == 0) Manual(s, e);
        else if (library.Any(x => x.Card.Marked)) { Query.Clear(); StudyMarked(s, e); }
        else MixAll(s, e);
    }
    void AddToDeck(object s, RoutedEventArgs e)
    {
        if (pending == null && drafts.Count == 0 && Selection().Length == 1) Deck.Text = Selection()[0];
        GoCreate(s, e);
    }
    void OpenSettings(object s, RoutedEventArgs e) => Tabs.SelectedIndex = 6;
    void OpenDeck(object s, RoutedEventArgs e)
    {
        Search.Clear(); RefreshDecks(((DeckRow)((Button)s).DataContext).Name); GoDecks(s, e);
    }
    void OpenStudy(object s, RoutedEventArgs e) { OpenDeck(s, e); StudyDeck(s, e); }
    void OpenMix(object s, RoutedEventArgs e) { OpenDeck(s, e); MixDeck(s, e); }
    void StarRow(object s, RoutedEventArgs e) => Toggle(new[] { ((Row)((Button)s).DataContext).Item.Card });
    void EnableTools(object? s = null, RoutedEventArgs? e = null)
    {
        if (RemoveMany == null || Marked == null) return;
        StarMany.IsEnabled = RemoveMany.IsEnabled = Cards.SelectedItems.Count > 0;
        EditOne.IsEnabled = Cards.SelectedItems.Count == 1;
        RemoveStars.Visibility = VisibleIf(Marked.SelectedItems.Count > 0);
        RenameDeck.IsEnabled = RemoveDeck.IsEnabled = Decks.SelectedItems.Count == 1;
        ReadDeck.IsEnabled = ShuffleDeck.IsEnabled = Decks.SelectedItems.Count > 0;
        RevStudy.IsEnabled = RevShuffle.IsEnabled = Marked.Items.Count > 0;
        NoMarks.Visibility = VisibleIf(Marked.Items.Count == 0);
        MarkHint.Text = Query.Text.Length == 0 ? "No starred cards yet" : "No matching cards";
        NoCards.Text = Cards.Items.Count != 0 ? "" : Decks.SelectedItems.Count == 0 ? "Choose a deck" : "No matching cards";
        DeckTitle.Text = Decks.SelectedItems.Count == 1 ? Selection()[0] : $"{Decks.SelectedItems.Count} decks";
    }
    void PickExisting(object s, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = Existing, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var entry in Decks.Items.Cast<DeckRow>())
        {
            var item = new MenuItem { Header = entry.Name }; item.Click += (_, _) => Deck.Text = entry.Name; menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }
    void Validate(object? s = null, RoutedEventArgs? e = null)
    {
        if (Deck == null || Tip == null) return;
        FileArea.Visibility = VisibleIf(Files.Items.Count > 0);
        Busy.Visibility = Stop.Visibility = VisibleIf(pending != null);
        var missing = Files.Items.Count == 0 && string.IsNullOrWhiteSpace(Notes.Text);
        Start.IsEnabled = pending == null && (drafts.Count > 0 || (!missing && Deck.Text.Trim().Length > 0));
        Start.Content = pending != null ? "Generating…" : drafts.Count > 0 ? "Review drafts  →" : "Generate drafts  →";
        Tip.Text = pending != null ? "You can stop and keep completed drafts." : drafts.Count > 0 ? "Save or discard existing drafts before generating more." : missing ? "Add files or paste notes to get started." : Deck.Text.Trim() == "" ? "Enter a deck name to continue." : $"{Files.Items.Count} files  ·  {Notes.Text.Length} pasted characters";
    }
    void DropSources(object s, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        try
        {
            var valid = Import.Formats.Split(';').Select(p => p[1..]).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var files = paths.SelectMany(p => Directory.Exists(p) ? Import.Folder(p) : new[] { p }).Where(p => valid.Contains(Path.GetExtension(p))).ToList();
            if (files.Count > 0) AddFiles(files); else Status.Text = "Drop a supported file or folder.";
        }
        catch (Exception ex) { Status.Text = ex.Message; }
    }
    void RemoveFile(object s, RoutedEventArgs e)
    {
        foreach (var file in Files.SelectedItems.Cast<string>().ToArray()) Files.Items.Remove(file);
        Validate();
    }
    void SelectDrafts(object s, RoutedEventArgs e) => ChooseDrafts(true);
    void ClearDrafts(object s, RoutedEventArgs e) => ChooseDrafts(false);
    void ChooseDrafts(bool value) { foreach (var card in drafts) card.Selected = value; Drafts.Items.Refresh(); LabelDrafts(); }
    void DraftCount(object s, RoutedEventArgs e) => Dispatcher.InvokeAsync(LabelDrafts);
    void LabelDrafts()
    {
        var n = drafts.Count(c => c.Selected);
        DraftTab.Header = drafts.Count == 0 ? "Drafts" : $"Drafts ({drafts.Count})";
        SaveBar.Visibility = Drafts.Visibility = VisibleIf(drafts.Count > 0);
        EmptyDrafts.Visibility = VisibleIf(drafts.Count == 0);
        DraftLabel.Text = drafts.Count == 0 ? "Generated cards appear here before you save them." : $"{target}   ·   {n} of {drafts.Count} selected. Check each answer against the excerpt.";
        Keep.Content = $"Save selected ({n})"; Keep.IsEnabled = n > 0;
        Validate();
    }
    void Tap(object s, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject node)
        {
            while (node != null && node != Face)
            {
                if (node is System.Windows.Controls.Primitives.ScrollBar || node is System.Windows.Controls.Primitives.Thumb) return;
                node = System.Windows.Media.VisualTreeHelper.GetParent(node);
            }
            Reveal(s, e);
        }
    }
}
