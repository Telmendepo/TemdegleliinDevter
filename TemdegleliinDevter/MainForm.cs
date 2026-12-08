using System.Drawing.Printing;
using System.Text;
using System.Text.Json;

namespace TemdegleliinDevter;

public partial class MainForm : Form
{
    private int nextNumber = 1;
    private string studentName = "Нэрээ оруулна уу", studentCode = "Кодоо оруулна уу";
    private readonly string profilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TemdegleliinDevter", "profile.json");
    private bool wrap = true;
    private Font editorFont = new Font("Consolas", 12);
    private readonly Dictionary<TabPage, Note> notes = new();
    private sealed class Note
    {
        public string? Path;
        public string Title = "";
        public bool Dirty;
        public RichTextBox Editor = null!;
    }
    private Note? Current => tabs.SelectedTab is TabPage p && notes.TryGetValue(p, out var n) ? n : null;
    private RichTextBox? Editor => Current?.Editor;

    public MainForm()
    {
        InitializeComponent();
        if (System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime) return;
        LoadProfile();
        ConfigureMenus();
        NewNote();
        FormClosing += (_, e) => { foreach (var n in notes.Values.ToArray()) if (!ConfirmSave(n)) { e.Cancel = true; return; } };
    }

    private void ConfigureMenus()
    {
        ToolStripMenuItem Item(string text, Action action, Keys key = Keys.None)
        {
            var item = new ToolStripMenuItem(text);
            if (key != Keys.None) item.ShortcutKeys = key;
            item.Click += (_, _) => action();
            return item;
        }
        void Add(ToolStripMenuItem parent, params ToolStripItem[] items) => parent.DropDownItems.AddRange(items);
        Add(menuFile, Item("Шинэ", () => NewNote(), Keys.Control | Keys.N), Item("Нээх...", OpenFile, Keys.Control | Keys.O), Item("Хадгалах", () => { if (Current is Note n) Save(n); }, Keys.Control | Keys.S), Item("Өөр нэрээр хадгалах...", () => { if (Current is Note n) Save(n, true); }, Keys.Control | Keys.Shift | Keys.S), new ToolStripSeparator(), Item("Хэвлэх...", PrintNote, Keys.Control | Keys.P), Item("Таб хаах", CloseNote, Keys.Control | Keys.W), Item("Гарах", Close));
        Add(menuEdit, Item("Буцаах", () => { if (Editor?.CanUndo == true) Editor.Undo(); }, Keys.Control | Keys.Z), Item("Дахин хийх", () => { if (Editor?.CanRedo == true) Editor.Redo(); }, Keys.Control | Keys.Y), new ToolStripSeparator(), Item("Таслах", () => Editor?.Cut(), Keys.Control | Keys.X), Item("Хуулах", () => Editor?.Copy(), Keys.Control | Keys.C), Item("Буулгах", PasteText, Keys.Control | Keys.V), Item("Бүгдийг сонгох", () => Editor?.SelectAll(), Keys.Control | Keys.A), new ToolStripSeparator(), Item("Хайх...", FindText, Keys.Control | Keys.F), Item("Солих...", ReplaceText, Keys.Control | Keys.H), Item("Огноо, цаг", () => { if (Editor is RichTextBox box) box.SelectedText = DateTime.Now.ToString("yyyy-MM-dd HH:mm"); }, Keys.F5));
        var wrapItem = Item("Мөр шилжүүлэх", () => { wrap = !wrap; foreach (var n in notes.Values) n.Editor.WordWrap = wrap; });
        wrapItem.CheckOnClick = true; wrapItem.Checked = true;
        var statusItem = Item("Төлөвийн мөр", () => status.Visible = !status.Visible); statusItem.CheckOnClick = true; statusItem.Checked = true;
        Add(menuView, wrapItem, Item("Үсгийн фонт...", ChangeFont), Item("Томруулах", () => Zoom(0.1f), Keys.Control | Keys.Add), Item("Жижигрүүлэх", () => Zoom(-0.1f), Keys.Control | Keys.Subtract), Item("Анхны хэмжээ", () => { if (Editor is RichTextBox box) box.ZoomFactor = 1; }), statusItem);
        Add(menuWeb, Item("Google-ээр хайх", () => OpenWeb("https://www.google.com/search?q=" + Uri.EscapeDataString(Editor?.SelectedText ?? ""))), Item("Монгол Википедиа", () => OpenWeb("https://mn.wikipedia.org/")));
        Add(menuWindow, Item("Дараагийн таб", () => { if (tabs.TabCount > 0) tabs.SelectedIndex = (tabs.SelectedIndex + 1) % tabs.TabCount; }, Keys.Control | Keys.Tab), Item("Өмнөх таб", () => { if (tabs.TabCount > 0) tabs.SelectedIndex = (tabs.SelectedIndex + tabs.TabCount - 1) % tabs.TabCount; }, Keys.Control | Keys.Shift | Keys.Tab), Item("Таб хаах", CloseNote));
        Add(menuHelp, Item("Тусламж", () => MessageBox.Show(this, "Ctrl+N — шинэ таб\nCtrl+O — файл нээх\nCtrl+S — хадгалах\nCtrl+F — хайх\nCtrl+H — солих\nCtrl+P — хэвлэх"), Keys.F1), Item("Программын тухай", ShowAbout));
        Add(menuOther, Item("Оюутны мэдээлэл засах", EditStudent), Item("Текст цэвэрлэх", () => { if (Editor is RichTextBox box && MessageBox.Show(this, "Текстийг цэвэрлэх үү?", "Цэвэрлэх", MessageBoxButtons.YesNo) == DialogResult.Yes) box.Clear(); }));
        AddToolbar("Шинэ", SystemIcons.Application.ToBitmap(), () => NewNote());
        AddToolbar("Нээх", null, OpenFile, "📂");
        AddToolbar("Хадгалах", null, () => { if (Current is Note n) Save(n); }, "💾");
        AddToolbar("Хэвлэх", null, PrintNote, "🖨");
        toolbar.Items.Add(new ToolStripSeparator());
        AddToolbar("Таслах", null, () => Editor?.Cut(), "✂");
        AddToolbar("Хуулах", null, () => Editor?.Copy(), "▣");
        AddToolbar("Буулгах", null, PasteText, "▤");
        toolbar.Items.Add(new ToolStripSeparator());
        AddToolbar("Тухай", SystemIcons.Information.ToBitmap(), ShowAbout);
        var info = new ToolStripButton("Миний мэдээлэл") { Alignment = ToolStripItemAlignment.Right, DisplayStyle = ToolStripItemDisplayStyle.Text };
        info.Click += (_, _) => EditStudent(); toolbar.Items.Add(info);
        tabs.SelectedIndexChanged += (_, _) => UpdateStatus();
    }

    private void AddToolbar(string tip, Image? image, Action action, string symbol = "")
    {
        var button = new ToolStripButton { ToolTipText = tip, Text = symbol.Length > 0 ? symbol : tip, Image = image, DisplayStyle = image == null ? ToolStripItemDisplayStyle.Text : ToolStripItemDisplayStyle.Image };
        button.Click += (_, _) => action(); toolbar.Items.Add(button);
    }
    private void NewNote(string? path = null, string text = "")
    {
        var note = new Note { Path = path, Title = path == null ? $"Тэмдэглэл{nextNumber++}" : System.IO.Path.GetFileName(path) };
        var page = new TabPage(note.Title);
        var box = new RichTextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = editorFont, WordWrap = wrap, AcceptsTab = true, DetectUrls = false, HideSelection = false, Text = text };
        note.Editor = box; notes.Add(page, note); page.Controls.Add(box); tabs.TabPages.Add(page);
        box.TextChanged += (_, _) => { note.Dirty = true; page.Text = note.Title + " *"; UpdateStatus(); };
        box.SelectionChanged += (_, _) => UpdateStatus();
        tabs.SelectedTab = page; box.Focus(); UpdateStatus();
    }
    private void OpenFile()
    {
        using var dialog = new OpenFileDialog { Filter = "Текст файл (*.txt)|*.txt|Бүх файл (*.*)|*.*", Multiselect = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        foreach (string path in dialog.FileNames)
        {
            try
            {
                var existing = notes.FirstOrDefault(pair => string.Equals(pair.Value.Path, path, StringComparison.OrdinalIgnoreCase));
                if (existing.Key != null) { tabs.SelectedTab = existing.Key; continue; }
                NewNote(path, File.ReadAllText(path));
            }
            catch (Exception ex) { ShowError(ex); }
        }
    }
    private bool Save(Note note, bool saveAs = false)
    {
        string? path = note.Path;
        if (path == null || saveAs)
        {
            using var dialog = new SaveFileDialog { Filter = "Текст файл (*.txt)|*.txt|Бүх файл (*.*)|*.*", FileName = note.Title, DefaultExt = "txt", AddExtension = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            path = dialog.FileName;
        }
        try
        {
            File.WriteAllText(path, note.Editor.Text, new UTF8Encoding(false));
            note.Path = path; note.Title = System.IO.Path.GetFileName(path); note.Dirty = false;
            if (note.Editor.Parent is TabPage page) page.Text = note.Title;
            UpdateStatus(); return true;
        }
        catch (Exception ex) { ShowError(ex); return false; }
    }
    private bool ConfirmSave(Note n)
    {
        if (!n.Dirty) return true;
        var answer = MessageBox.Show(this, $"{n.Title} файлын өөрчлөлтийг хадгалах уу?", "Хадгалах", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        return answer == DialogResult.No || (answer == DialogResult.Yes && Save(n));
    }
    private void CloseNote()
    {
        if (tabs.SelectedTab is not TabPage page || Current is not Note n || !ConfirmSave(n)) return;
        notes.Remove(page); tabs.TabPages.Remove(page); page.Dispose();
        if (tabs.TabCount == 0) NewNote(); UpdateStatus();
    }
    private void PasteText() { if (Editor is RichTextBox box && Clipboard.ContainsText()) box.SelectedText = Clipboard.GetText(); }
    private void UpdateStatus()
    {
        if (Editor is not RichTextBox box) return;
        int line = box.GetLineFromCharIndex(box.SelectionStart);
        int column = box.SelectionStart - box.GetFirstCharIndexFromLine(line) + 1;
        positionLabel.Text = $"Мөр: {line + 1}  Багана: {column}  Line: {Math.Max(1, box.Lines.Length)}";
        Text = "Тэмдэглэлийн дэвтэр" + (Current?.Path == null ? "" : " — " + Current.Title);
    }
    private void ChangeFont()
    {
        using var d = new FontDialog { Font = editorFont };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        editorFont = d.Font;
        foreach (var n in notes.Values) n.Editor.Font = editorFont;
    }
    private void Zoom(float step) { if (Editor is RichTextBox box) box.ZoomFactor = Math.Clamp(box.ZoomFactor + step, 0.3f, 5f); }
    private void OpenWeb(string url) { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception ex) { ShowError(ex); } }
    private void FindText()
    {
        if (Editor is not RichTextBox box) return;
        using var dialog = new Form { Text = "Хайх", ClientSize = new Size(350, 105), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var search = new TextBox { Location = new Point(12, 12), Width = 325, Text = box.SelectedText };
        var next = new Button { Text = "Дараагийнх", Location = new Point(125, 50), Width = 105 };
        var close = new Button { Text = "Хаах", Location = new Point(240, 50), Width = 95, DialogResult = DialogResult.Cancel };
        next.Click += (_, _) => { if (search.Text.Length == 0) return; int start = box.SelectionStart + box.SelectionLength; int found = box.Text.IndexOf(search.Text, Math.Min(start, box.TextLength), StringComparison.CurrentCultureIgnoreCase); if (found < 0) found = box.Text.IndexOf(search.Text, StringComparison.CurrentCultureIgnoreCase); if (found < 0) MessageBox.Show(dialog, "Олдсонгүй."); else { box.Select(found, search.Text.Length); box.ScrollToCaret(); } };
        dialog.Controls.AddRange(new Control[] { search, next, close }); dialog.AcceptButton = next; dialog.CancelButton = close; dialog.ShowDialog(this); box.Focus();
    }
    private void ReplaceText()
    {
        if (Editor is not RichTextBox box) return;
        using var d = new Form { Text = "Үг солих", ClientSize = new Size(375, 145), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false };
        var from = new TextBox { Location = new Point(115, 12), Width = 245, Text = box.SelectedText };
        var to = new TextBox { Location = new Point(115, 48), Width = 245 };
        var all = new Button { Text = "Бүгдийг солих", Location = new Point(115, 95), Width = 125 };
        var cancel = new Button { Text = "Хаах", Location = new Point(260, 95), Width = 100, DialogResult = DialogResult.Cancel };
        all.Click += (_, _) => { if (from.Text.Length == 0) return; string result = box.Text.Replace(from.Text, to.Text, StringComparison.CurrentCultureIgnoreCase); if (result != box.Text) box.Text = result; else MessageBox.Show(d, "Өөрчлөх текст олдсонгүй."); };
        d.Controls.AddRange(new Control[] { new Label { Text = "Хайх үг:", Location = new Point(12, 15), AutoSize = true }, from, new Label { Text = "Солих үг:", Location = new Point(12, 51), AutoSize = true }, to, all, cancel }); d.AcceptButton = all; d.CancelButton = cancel; d.ShowDialog(this);
    }
    private void PrintNote()
    {
        if (Editor is not RichTextBox box) return;
        try
        {
            using var doc = new PrintDocument();
            string remaining = box.Text;
            doc.DocumentName = Current?.Title ?? "Тэмдэглэл";
            doc.PrintPage += (_, e) =>
            {
                if (e.Graphics == null) { e.HasMorePages = false; return; }
                e.Graphics.MeasureString(remaining, editorFont, e.MarginBounds.Size, StringFormat.GenericTypographic, out int chars, out int linesFilled);
                if (remaining.Length > 0 && chars <= 0) throw new InvalidOperationException("Хэвлэх хуудасны хэмжээ хэт жижиг байна.");
                e.Graphics.DrawString(remaining[..chars], editorFont, Brushes.Black, e.MarginBounds, StringFormat.GenericTypographic);
                remaining = remaining[chars..]; e.HasMorePages = remaining.Length > 0;
            };
            using var dialog = new PrintDialog { Document = doc, UseEXDialog = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) doc.Print();
        }
        catch (Exception ex) { ShowError(ex); }
    }
    private void LoadProfile()
    {
        try { if (File.Exists(profilePath)) { var data = JsonSerializer.Deserialize<string[]>(File.ReadAllText(profilePath)); if (data?.Length == 2) { studentName = data[0]; studentCode = data[1]; } } } catch (Exception ex) { ShowError(ex); }
    }
    private void EditStudent()
    {
        using var d = new Form { Text = "Миний мэдээлэл", ClientSize = new Size(375, 145), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false };
        var name = new TextBox { Location = new Point(120, 12), Width = 240, Text = studentName };
        var code = new TextBox { Location = new Point(120, 48), Width = 240, Text = studentCode };
        var save = new Button { Text = "Хадгалах", Location = new Point(160, 95), Width = 95, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Болих", Location = new Point(265, 95), Width = 95, DialogResult = DialogResult.Cancel };
        d.Controls.AddRange(new Control[] { new Label { Text = "Оюутны нэр:", AutoSize = true, Location = new Point(12, 15) }, name, new Label { Text = "Оюутны код:", AutoSize = true, Location = new Point(12, 51) }, code, save, cancel }); d.AcceptButton = save; d.CancelButton = cancel;
        if (d.ShowDialog(this) != DialogResult.OK) return;
        studentName = name.Text.Trim(); studentCode = code.Text.Trim();
        try { Directory.CreateDirectory(Path.GetDirectoryName(profilePath)!); File.WriteAllText(profilePath, JsonSerializer.Serialize(new[] { studentName, studentCode })); } catch (Exception ex) { ShowError(ex); }
    }
    private void ShowAbout()
    {
        using var d = new Form { ClientSize = new Size(445, 380), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.None, BackColor = Color.FromArgb(64, 124, 83), ForeColor = Color.WhiteSmoke, ShowInTaskbar = false, Font = new Font("Segoe UI", 12) };
        string[] lines = { "Тэмдэглэлийн дэвтэр", "Version 1.0", "Copyright : © 2026 МУБИС", "All rights reserved", "Оюутан: " + studentName, "Оюутны код: " + studentCode };
        for (int i = 0; i < lines.Length; i++) d.Controls.Add(new Label { Text = lines[i], Location = new Point(20, 28 + i * 53), Size = new Size(405, 45), ForeColor = d.ForeColor });
        var ok = new Button { Text = "OK", Location = new Point(42, 337), Size = new Size(90, 28), DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(51, 111, 126), ForeColor = Color.White };
        d.Controls.Add(ok); d.AcceptButton = ok; d.CancelButton = ok; d.ShowDialog(this);
    }
    private void ShowError(Exception ex) => MessageBox.Show(this, ex.Message, "Алдаа", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
