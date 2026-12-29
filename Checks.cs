using System.IO;
using System.IO.Compression;
using System.Text;
namespace DFlashCards;

public partial class MainWindow
{
    static void Test(string[] args)
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        Library.FileName = Path.Combine(dir, "test.json");
        try
        {
            void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine(name + " OK"); }
            foreach (var ext in new[] { "txt", "md", "html", "docx", "pptx", "pdf" })
            {
                var path = Path.Combine(dir, "test." + ext);
                if (ext is "docx" or "pptx")
                {
                    using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
                    using var writer = new StreamWriter(zip.CreateEntry(ext == "docx" ? "word/document.xml" : "ppt/slides/slide1.xml").Open());
                    writer.Write("<root><p><t>Sample</t></p></root>");
                }
                else if (ext == "pdf")
                {
                    var data = "%PDF-1.4\n"; var offsets = new List<int>();
                    string stream = "BT /F1 16 Tf 20 50 Td (Sample) Tj ET\n";
                    foreach (var obj in new[] { "<< /Type /Catalog /Pages 2 0 R >>", "<< /Type /Pages /Kids [3 0 R] /Count 1 >>", "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 200] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R >>", $"<< /Length {stream.Length} >>\nstream\n{stream}endstream", "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>" })
                    {
                        offsets.Add(data.Length); data += $"{offsets.Count} 0 obj\n{obj}\nendobj\n";
                    }
                    var start = data.Length; data += "xref\n0 6\n0000000000 65535 f \n" + string.Concat(offsets.Select(n => $"{n:D10} 00000 n \n")) + $"trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n{start}\n%%EOF\n";
                    File.WriteAllText(path, data, Encoding.ASCII);
                }
                else File.WriteAllText(path, ext == "html" ? "<script>ignore</script><p>Sample</p>" : "Sample");
                Check(Import.Read(path).First().Text.Trim() == "Sample", ext);
            }
            Check(Import.Folder(dir).Count() == 6, "Folder import");
            Check(Import.Split(new Passage("test", new string('a', 7500))).Count() == 3, "Long input");
            var w = new MainWindow { target = "Test" };
            Check(!w.Start.IsEnabled && w.NoDecks.Visibility == System.Windows.Visibility.Visible && !w.StudyTab.IsEnabled, "Empty state");
            w.Notes.Text = "Input"; w.Deck.Text = "Test"; Check(w.Start.IsEnabled, "Ready to generate");
            for (int i = 0; i < 4; i++) w.drafts.Add(new($"Q{i}", $"A{i}", "", "Synthetic") { Selected = i % 2 == 0 });
            w.Save(false); Check(Library.Load().Count == 2 && w.drafts.Count == 2, "Selected");
            w.Save(true);
            Check(w.Tabs.SelectedIndex == 3 && w.Cards.Items.Count == 4 && !w.Start.IsEnabled, "Open saved deck");
            w.Search.Text = "Q1"; Check(w.Cards.Items.Count == 1, "Search"); w.Search.Clear();
            var reopened = new MainWindow();
            reopened.BeginSession(reopened.library, true);
            reopened.ShowCard(true);
            Check(reopened.study.Distinct().Count() == 4 && reopened.Answer.Text.Length > 0, "Shuffle and reveal");
            reopened.ToggleCurrent(null!, null!);
            Check(Library.Load().Count(x => x.Card.Marked) == 1 && reopened.Revision().Count() == 1, "Revision");
            reopened.ToggleCurrent(null!, null!);
            Check(!Library.Load().Any(x => x.Card.Marked), "Unmark");
            reopened.index = 3; reopened.Next(null!, null!); Check(reopened.study.Count == 0 && reopened.Tabs.SelectedIndex == 0, "Finish session");
            reopened.target = "More"; reopened.drafts.Add(new(new string('z', 1200), "answer", "", "Synthetic")); reopened.Save(true);
            reopened.Decks.SelectAll(); reopened.MixDeck(null!, null!); Check(reopened.study.Count == 5, "Multi-deck study");
            using var json = System.Text.Json.JsonDocument.Parse("""{"tag_name":"v1.2.0","draft":false,"prerelease":false,"assets":[{"name":"DFlashCards-Setup.exe","state":"uploaded"}]}""");
            Check(ParseRelease(json.RootElement) == new Version(1, 2, 0, 0), "Release parsing");
            Console.WriteLine("Passed");
        }
        catch (Exception e) { Console.Error.WriteLine(e); Environment.ExitCode = 1; }
    }
}
