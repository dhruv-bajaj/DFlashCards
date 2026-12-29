using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace DFlashCards;

public partial class MainWindow
{
    record DeckRow(string Name, int Count, int Flags)
    {
        public string Details => $"{Count} {(Count == 1 ? "card" : "cards")}  ·  {Flags} starred";
    }
    record Row(Entry Item)
    {
        public string Star => Item.Card.Marked ? "★" : "☆";
    }
    string[] Selection() => Decks.SelectedItems.Cast<DeckRow>().Select(x => x.Name).ToArray();
    IEnumerable<Entry> Current() { var names = Selection().ToHashSet(); return library.Where(x => names.Contains(x.Deck)); }
    static List<Entry> Chosen(ListBox box) => box.SelectedItems.Cast<Row>().Select(x => x.Item).ToList();
    IEnumerable<Entry> Revision() => library.Where(x => x.Card.Marked && (x.Deck + " " + x.Card.Question).Contains(Query.Text, StringComparison.OrdinalIgnoreCase));
    void RefreshDecks(string? focus = null)
    {
        var names = focus == null ? Selection() : new[] { focus };
        var groups = library.GroupBy(x => x.Deck).OrderBy(g => g.Key)
            .Select(g => new DeckRow(g.Key, g.Count(), g.Count(x => x.Card.Marked))).ToList();
        Decks.ItemsSource = groups;
        foreach (var group in groups.Where(g => names.Contains(g.Name))) Decks.SelectedItems.Add(group);
        if (Decks.SelectedIndex < 0 && groups.Count > 0) Decks.SelectedIndex = 0;
        Summary.Text = $"{groups.Count} decks      /      {library.Count} cards      /      {library.Count(e => e.Card.Marked)} marked";
        Filter(null!, null!);
        var saved = library.Select(x => x.Card).ToHashSet(ReferenceEqualityComparer.Instance); study.RemoveAll(c => !saved.Contains(c));
        if (index >= study.Count) index = 0; if (library.Count == 0 && Tabs.SelectedIndex == 5) Tabs.SelectedIndex = 0;
        ShowCard(); Home();
    }
    void Filter(object s, RoutedEventArgs e)
    {
        if (Marked == null) return;
        var names = Selection().ToHashSet();
        Cards.ItemsSource = library.Where(x => names.Contains(x.Deck) && (x.Card.Question + " " + x.Card.Answer).Contains(Search.Text, StringComparison.OrdinalIgnoreCase)).Select(x => new Row(x)).ToList();
        Marked.ItemsSource = Revision().Select(x => new Row(x)).ToList(); EnableTools();
    }
    void Navigate(object s, SelectionChangedEventArgs e)
    {
        if (e.OriginalSource != Tabs || !IsLoaded) return;
        if (Tabs.SelectedIndex == 0) Home(); if (Tabs.SelectedIndex == 5 && study.Count == 0 && library.Count > 0) BeginSession(library, false);
        if (Tabs.SelectedIndex != 5 && full) Fullscreen();
    }
    void GoCreate(object s, RoutedEventArgs e) => Tabs.SelectedIndex = 1;
    void GoDecks(object s, RoutedEventArgs e) => Tabs.SelectedIndex = 3;
    void ReviewMarked(object s, RoutedEventArgs e) => Tabs.SelectedIndex = 4;
    void MixAll(object s, RoutedEventArgs e) => BeginSession(library, true);
    void StudyDeck(object s, RoutedEventArgs e) => BeginSession(Current(), false);
    void MixDeck(object s, RoutedEventArgs e) => BeginSession(Current(), true);
    void StudyMarked(object s, RoutedEventArgs e) => BeginSession(Revision(), false);
    void MixMarked(object s, RoutedEventArgs e) => BeginSession(Revision(), true);
    void BeginSession(IEnumerable<Entry> entries, bool shuffle)
    {
        var batch = entries.Select(x => x.Card).ToList();
        if (batch.Count == 0) { Status.Text = "No cards here yet. Save or mark some cards first."; return; }
        study = batch; index = 0;
        if (shuffle) Mix(this, null!); else ShowCard();
        Tabs.SelectedIndex = 5;
        Status.Text = shuffle ? "Shuffled for this session." : "Study session started.";
    }
    void Mix(object s, RoutedEventArgs e)
    {
        var batch = study.ToArray(); Random.Shared.Shuffle(batch); study = batch.ToList(); index = 0; ShowCard();
    }
    void Previous(object s, RoutedEventArgs e) { if (index > 0) index--; ShowCard(); }
    void Next(object s, RoutedEventArgs e) { if (study.Count == 0) return; if (index + 1 == study.Count) { Status.Text = $"Session complete. You reviewed {study.Count} cards."; study.Clear(); index = 0; ShowCard(); Home(); Tabs.SelectedIndex = 0; return; } index++; ShowCard(); }
    void Reveal(object s, RoutedEventArgs e) => ShowCard(Answer.Text == "");
    void ShowCard(bool reveal = false)
    {
        var c = study.ElementAtOrDefault(index);
        Progress.Maximum = Math.Max(1, study.Count); Progress.Value = c == null ? 0 : index + 1; Flag.IsEnabled = Flip.IsEnabled = Reshuffle.IsEnabled = Forward.IsEnabled = c != null; BackCard.IsEnabled = index > 0; Forward.Content = index == study.Count - 1 ? "Finish" : "Next  →"; Position.Text = c == null ? "" : $"{index + 1} / {study.Count}";
        Question.Text = c?.Question ?? "Choose a deck or save cards to start studying.";
        StudySource.Text = c == null ? "" : library.First(x => ReferenceEquals(x.Card, c)).Deck + "   /   " + c.Source;
        Answer.Text = reveal ? c?.Answer ?? "" : "";
        Evidence.Text = reveal && c?.Quote.Length > 0 ? "Source excerpt\n" + c.Quote : "";
        Flip.Content = reveal ? "Hide answer" : "Reveal answer";
        Flag.Content = c?.Marked == true ? "★  Marked for revision" : "☆  Mark for revision";
        Flag.SetResourceReference(ForegroundProperty, c?.Marked == true ? "Warning" : "Ink");
    }
    bool Commit(List<Entry> changes, string? focus = null)
    {
        try { Library.Save(changes); } catch (Exception err) { Status.Text = err.Message; return false; }
        library.Clear(); library.AddRange(changes); RefreshDecks(focus); Status.Text = "Library saved."; return true;
    }
    void Toggle(IEnumerable<Card> items)
    {
        var batch = items.ToList(); if (batch.Count == 0) { Status.Text = "Select cards first."; return; }
        bool shown = Answer.Text != "";
        foreach (var c in batch) c.Marked = !c.Marked;
        if (!Commit([.. library])) foreach (var c in batch) c.Marked = !c.Marked;
        ShowCard(shown);
    }
    void ToggleCurrent(object s, RoutedEventArgs e) => Toggle(study.Skip(index).Take(1));
    void ToggleCards(object s, RoutedEventArgs e) => Toggle(Chosen(Cards).Select(x => x.Card));
    void Unmark(object s, RoutedEventArgs e) => Toggle(Chosen(Marked).Select(x => x.Card));
    void DeleteCards(object s, RoutedEventArgs e)
    {
        var batch = Chosen(Cards);
        if (batch.Count > 0 && Confirm($"Permanently delete {batch.Count} selected cards?"))
            Commit(library.Where(x => !batch.Any(y => ReferenceEquals(x, y))).ToList());
    }
    void DeleteDeck(object s, RoutedEventArgs e)
    {
        var names = Selection();
        if (names.Length == 1 && Confirm($"Delete {names[0]} and all {Current().Count()} of its cards?")) Commit(library.Where(x => x.Deck != names[0]).ToList());
        else if (names.Length != 1) Status.Text = "Choose one deck.";
    }
    void Manual(object s, RoutedEventArgs e) => Editor(null, false);
    void Rename(object s, RoutedEventArgs e) => Editor(null, true);
    void Edit(object s, RoutedEventArgs e)
    {
        var rows = Chosen(Cards); if (rows.Count == 1) Editor(rows[0], false); else Status.Text = "Select one card to edit.";
    }
    void Editor(Entry? old, bool rename)
    {
        var names = Selection();
        if (rename && names.Length != 1) { Status.Text = "Choose one deck."; return; }
        var win = new Window { Title = rename ? "Rename deck" : old == null ? "New card" : "Edit card", Owner = this, Width = 550, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Background, Resources = Resources };
        var panel = new StackPanel { Margin = new Thickness(24) }; win.Content = panel;
        TextBox Field(string title, string text, int height)
        {
            panel.Children.Add(new TextBlock { Text = title });
            var box = new TextBox { Text = text, Height = height, AcceptsReturn = height > 50, Margin = new Thickness(0, 6, 0, 14) };
            panel.Children.Add(box); return box;
        }
        var name = Field("Deck", old?.Deck ?? (rename || Tabs.SelectedIndex == 3 ? names.FirstOrDefault() ?? "" : Deck.Text.Trim()), 42);
        var q = rename ? null : Field("Question", old?.Card.Question ?? "", 92);
        var a = rename ? null : Field("Answer", old?.Card.Answer ?? "", 150);
        var save = new Button { Content = "Save", Style = (Style)Resources["primary"] }; var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; footer.Children.Add(new Button { Content = "Cancel", IsCancel = true }); footer.Children.Add(save); panel.Children.Add(footer); win.Loaded += (_, _) => { if (q != null && name.Text.Length > 0) q.Focus(); else name.Focus(); };
        save.Click += (_, _) =>
        {
            var deck = name.Text.Trim();
            if (deck == "" || (!rename && (string.IsNullOrWhiteSpace(q!.Text) || string.IsNullOrWhiteSpace(a!.Text)))) { MessageBox.Show(win, "Fill in each field."); return; }
            var changes = library.ToList();
            if (rename)
            {
                if (library.Any(x => x.Deck == deck) && deck != names[0]) { MessageBox.Show(win, "That deck already exists."); return; }
                changes = changes.Select(x => x.Deck == names[0] ? x with { Deck = deck } : x).ToList();
            }
            else
            {
                var card = new Card(q!.Text.Trim(), a!.Text.Trim(), old?.Card.Quote ?? "", old?.Card.Source ?? "Manual") { Marked = old?.Card.Marked ?? false };
                if (old != null) changes[changes.FindIndex(x => ReferenceEquals(x, old))] = new(deck, card); else changes.Add(new(deck, card));
            }
            if (Commit(changes, deck)) { Search.Clear(); Tabs.SelectedIndex = 3; win.DialogResult = true; }
        };
        win.ShowDialog();
    }
    bool full; WindowState previous;
    void Fullscreen()
    {
        if (!full) previous = WindowState;
        WindowState = WindowState.Normal; WindowStyle = full ? WindowStyle.SingleBorderWindow : WindowStyle.None;
        WindowState = full ? previous : WindowState.Maximized; full = !full; Rail.Visibility = VisibleIf(!full); Tabs.Tag = full ? "focus" : "";
    }
    void Shortcuts(object s, KeyEventArgs e)
    {
        if (Tabs.SelectedIndex != 5 || Keyboard.Modifiers != ModifierKeys.None) return;
        switch (e.Key)
        {
            case Key.F11: Fullscreen(); break;
            case Key.Escape: if (full) Fullscreen(); else GoDecks(s, e); break;
            case Key.Space: Reveal(s, e); break;
            case Key.Left: Previous(s, e); break;
            case Key.Right: Next(s, e); break;
            case Key.S: Mix(s, e); break;
            case Key.R: ToggleCurrent(s, e); break;
            default: return;
        }
        e.Handled = true;
    }
}
