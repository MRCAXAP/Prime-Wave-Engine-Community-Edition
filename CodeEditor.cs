using System.Runtime.InteropServices;
namespace PrimeWave;

// ═════════ Script editor: syntax highlighting, line numbers, error line, own undo ═════════
// A RichTextBox does the editing; the colours come from CodeSyntax. Only lines that changed are coloured again.
// RichTextBox would put every colour change into its undo list, so undo / redo / cut / copy / paste are done here (plain text only).
public class CodeEditor : Panel
{
    readonly RichTextBox rtb; readonly Gutter gutter; readonly Label status; readonly System.Windows.Forms.Timer tick = new() { Interval = 140 }, check = new() { Interval = 450 };
    List<string> colored = new(); HashSet<string> lastFns; bool busy, dirty, started;
    readonly List<(string text, int sel)> undo = new(), redo = new(); string snap = ""; int snapSel;
    int errorLine; string errorText = "";
    /// <summary>returns the error text of a script or null; the editor shows it under the code and marks the line number</summary>
    public Func<string, string> Checker;

    public static readonly Color PlainCol = Color.FromArgb(236, 236, 245);
    static Color ColorOf(Tk k) => k switch
    {
        Tk.Keyword => Color.FromArgb(197, 134, 192), Tk.Builtin => Color.FromArgb(97, 175, 239), Tk.UserFn => Color.FromArgb(220, 220, 170), Tk.FuncDef => Color.FromArgb(78, 201, 176),
        Tk.Number => Color.FromArgb(181, 206, 168), Tk.String => Color.FromArgb(206, 145, 120), Tk.Comment => Color.FromArgb(106, 153, 85), Tk.Operator => Color.FromArgb(154, 160, 173), Tk.Constant => Color.FromArgb(79, 193, 255), _ => PlainCol
    };

    public CodeEditor()
    {
        BackColor = Color.FromArgb(22, 22, 28); DoubleBuffered = true;
        rtb = new RichTextBox
        {
            Dock = DockStyle.Fill, Font = new Font("Consolas", 12.5f), BackColor = BackColor, ForeColor = PlainCol, BorderStyle = BorderStyle.None, WordWrap = false, AcceptsTab = true, DetectUrls = false, ShowSelectionMargin = false,
            ScrollBars = RichTextBoxScrollBars.Both, HideSelection = false, EnableAutoDragDrop = false, ShortcutsEnabled = false, Multiline = true, AutoWordSelection = false
        };
        gutter = new Gutter(rtb) { Dock = DockStyle.Left };
        status = new Label { Dock = DockStyle.Bottom, Height = 0, ForeColor = Color.FromArgb(255, 120, 110), BackColor = Color.FromArgb(40, 24, 28), Font = new Font("Segoe UI", 9.5f), Padding = new Padding(10, 5, 8, 0), AutoEllipsis = true, Visible = false };
        Controls.Add(rtb); Controls.Add(gutter); Controls.Add(status);
        var menu = new LMenu();
        menu.Items.Add(Loc.T("Undo"), null, (s, e) => Undo()); menu.Items.Add(Loc.T("Redo"), null, (s, e) => Redo()); menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Loc.T("Cut"), null, (s, e) => CutText()); menu.Items.Add(Loc.T("Copy"), null, (s, e) => CopyText()); menu.Items.Add(Loc.T("Paste"), null, (s, e) => PasteText()); menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Loc.T("Select all"), null, (s, e) => rtb.SelectAll()); rtb.ContextMenuStrip = menu;
        rtb.TextChanged += (s, e) => { if (busy) return; dirty = true; tick.Stop(); tick.Start(); check.Stop(); check.Start(); gutter.Relayout(); OnTextChanged(EventArgs.Empty); };
        rtb.SelectionChanged += (s, e) => { if (!busy) gutter.Invalidate(); };
        rtb.VScroll += (s, e) => gutter.Invalidate(); rtb.FontChanged += (s, e) => gutter.Relayout(); rtb.Resize += (s, e) => gutter.Invalidate();
        rtb.KeyDown += OnKey;
        tick.Tick += (s, e) => { tick.Stop(); Recolor(); Checkpoint(); };
        check.Tick += (s, e) => { check.Stop(); RunCheck(); };
        HandleDestroyed += (s, e) => { tick.Stop(); check.Stop(); };
    }

    // ───── text ─────
    /// <summary>text with \r\n like a TextBox (so the code that used a TextBox keeps working)</summary>
    public override string Text
    {
        get => rtb == null ? "" : rtb.Text.Replace("\r", "").Replace("\n", "\r\n");
        set
        {
            if (rtb == null) return; var v = (value ?? "").Replace("\r", ""); if (v == rtb.Text.Replace("\r", "")) { if (!started) { started = true; snap = v; } return; }
            if (started) { Checkpoint(); undo.Add((snap, snapSel)); redo.Clear(); } SetRaw(v); started = true; snap = v; snapSel = 0; RunCheck();
        }
    }
    public int SelectionStart { get => rtb.SelectionStart; set { rtb.SelectionStart = Math.Min(Math.Max(0, value), rtb.TextLength); rtb.ScrollToCaret(); } }
    public new bool Focus() => rtb.Focus();
    public int LineCount => rtb.Text.Split('\n').Length;
    public int ErrorLine => errorLine;
    void SetRaw(string v) { busy = true; try { rtb.Text = v; colored = new(); lastFns = null; } finally { busy = false; } Recolor(); gutter.Relayout(); OnTextChanged(EventArgs.Empty); }

    // ───── colouring ─────
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, ref Point l);
    const int WM_SETREDRAW = 0x0B, EM_SETEVENTMASK = 0x0431, EM_GETEVENTMASK = 0x043B, EM_GETSCROLLPOS = 0x04DD, EM_SETSCROLLPOS = 0x04DE;
    void Recolor()
    {
        var lines = rtb.Text.Replace("\r", "").Split('\n').ToList(); var fns = CodeSyntax.DefinedFunctions(lines);
        int p = 0; while (p < lines.Count && p < colored.Count && lines[p] == colored[p]) p++;
        int sx = 0; while (sx < lines.Count - p && sx < colored.Count - p && lines[lines.Count - 1 - sx] == colored[colored.Count - 1 - sx]) sx++;
        if (lastFns == null || !fns.SetEquals(lastFns)) { p = 0; sx = 0; }   // a new function name changes the colour of its calls everywhere
        if (p == lines.Count && p == colored.Count) { colored = lines; return; }
        int to = lines.Count - sx; if (to <= p) { colored = lines; lastFns = fns; return; }
        long off = 0; for (int i = 0; i < p; i++) off += lines[i].Length + 1;
        int selS = rtb.SelectionStart, selL = rtb.SelectionLength; var scroll = new Point(); IntPtr h = rtb.Handle;
        busy = true; SendMessage(h, EM_GETSCROLLPOS, IntPtr.Zero, ref scroll); var mask = SendMessage(h, EM_GETEVENTMASK, IntPtr.Zero, IntPtr.Zero); SendMessage(h, EM_SETEVENTMASK, IntPtr.Zero, IntPtr.Zero); SendMessage(h, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
        try
        {
            long end = off; for (int i = p; i < to; i++) end += lines[i].Length + 1; end = Math.Min(end, rtb.TextLength);
            rtb.Select((int)off, (int)(end - off)); rtb.SelectionColor = PlainCol;
            long lo = off;
            for (int i = p; i < to; i++) { foreach (var sp in CodeSyntax.Tokenize(lines[i], fns)) { if (sp.Kind == Tk.Plain) continue; rtb.Select((int)lo + sp.Start, sp.Length); rtb.SelectionColor = ColorOf(sp.Kind); } lo += lines[i].Length + 1; }
        }
        finally
        {
            rtb.Select(selS, selL); SendMessage(h, EM_SETSCROLLPOS, IntPtr.Zero, ref scroll); SendMessage(h, EM_SETEVENTMASK, IntPtr.Zero, mask); SendMessage(h, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero); busy = false; rtb.Invalidate(); gutter.Invalidate();
        }
        colored = lines; lastFns = fns;
    }

    // ───── errors ─────
    void RunCheck()
    {
        string msg = null; try { msg = Checker?.Invoke(Text.Replace("\r", "")); } catch { }
        errorText = msg ?? ""; errorLine = CodeSyntax.ErrorLine(msg);
        status.Visible = msg != null; status.Height = msg != null ? 28 : 0; status.Text = msg == null ? "" : "⚠  " + msg; gutter.Invalidate();
    }

    // ───── own undo / clipboard ─────
    void Checkpoint()
    {
        var t = rtb.Text.Replace("\r", ""); if (!dirty && t == snap) return; dirty = false; if (t == snap) return;
        undo.Add((snap, snapSel)); if (undo.Count > 300) undo.RemoveAt(0); redo.Clear(); snap = t; snapSel = rtb.SelectionStart;
    }
    void Undo() { Checkpoint(); if (undo.Count == 0) return; redo.Add((snap, rtb.SelectionStart)); var (t, s) = undo[^1]; undo.RemoveAt(undo.Count - 1); Restore(t, s); }
    void Redo() { Checkpoint(); if (redo.Count == 0) return; undo.Add((snap, rtb.SelectionStart)); var (t, s) = redo[^1]; redo.RemoveAt(redo.Count - 1); Restore(t, s); }
    void Restore(string t, int sel) { SetRaw(t); snap = t; snapSel = sel; dirty = false; rtb.SelectionStart = Math.Min(sel, rtb.TextLength); rtb.ScrollToCaret(); RunCheck(); }
    void CopyText() { if (rtb.SelectionLength > 0) try { Clipboard.SetText(rtb.SelectedText.Replace("\n", "\r\n")); } catch { } }
    void CutText() { if (rtb.SelectionLength > 0) { CopyText(); Checkpoint(); rtb.SelectedText = ""; } }
    void PasteText() { try { if (!Clipboard.ContainsText()) return; Checkpoint(); rtb.SelectedText = Clipboard.GetText().Replace("\r\n", "\n").Replace("\r", "\n").Replace("\t", "    "); } catch { } }
    int LineStart() => rtb.GetFirstCharIndexFromLine(rtb.GetLineFromCharIndex(rtb.SelectionStart));
    void OnKey(object s, KeyEventArgs e)
    {
        if (e.Control && !e.Alt)
        {
            switch (e.KeyCode)
            {
                case Keys.Z: e.SuppressKeyPress = e.Handled = true; if (e.Shift) Redo(); else Undo(); return;
                case Keys.Y: e.SuppressKeyPress = e.Handled = true; Redo(); return;
                case Keys.C: e.SuppressKeyPress = e.Handled = true; CopyText(); return;
                case Keys.X: e.SuppressKeyPress = e.Handled = true; CutText(); return;
                case Keys.V: e.SuppressKeyPress = e.Handled = true; PasteText(); return;
                case Keys.A: e.SuppressKeyPress = e.Handled = true; rtb.SelectAll(); return;
            }
            return;
        }
        if (e.KeyCode == Keys.Tab && !e.Control)
        {
            e.SuppressKeyPress = e.Handled = true;
            if (e.Shift) { int ls = LineStart(); int n = 0; while (n < 4 && ls + n < rtb.TextLength && rtb.Text[ls + n] == ' ') n++; if (n > 0) { int caret = rtb.SelectionStart; rtb.Select(ls, n); rtb.SelectedText = ""; rtb.SelectionStart = Math.Max(ls, caret - n); } }
            else rtb.SelectedText = "    ";
            return;
        }
        if (e.KeyCode == Keys.Enter && !e.Shift)   // the next line starts with the same indent (+4 after a line that ends with ":")
        {
            e.SuppressKeyPress = e.Handled = true; int ls = LineStart(), caret = rtb.SelectionStart; var before = rtb.Text.Substring(ls, Math.Max(0, caret - ls)); int ind = before.Length - before.TrimStart(' ').Length;
            var code = before; int hash = code.IndexOf('#'); if (hash >= 0 && code.Substring(0, hash).Count(c => c == '"') % 2 == 0 && code.Substring(0, hash).Count(c => c == '\'') % 2 == 0) code = code.Substring(0, hash);
            if (code.TrimEnd().EndsWith(":")) ind += 4;
            rtb.SelectedText = "\n" + new string(' ', ind);
        }
    }

    // ───── line numbers ─────
    class Gutter : Control
    {
        readonly RichTextBox rtb; static readonly Color Dim = Color.FromArgb(110, 110, 130), Cur = Color.FromArgb(215, 215, 230), Bad = Color.FromArgb(255, 110, 100);
        public Gutter(RichTextBox rtb) { this.rtb = rtb; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); BackColor = Color.FromArgb(26, 26, 33); Width = 52; }
        CodeEditor Owner => (CodeEditor)Parent;
        public void Relayout()
        {
            int digits = Math.Max(2, Math.Max(1, rtb.Lines.Length).ToString().Length); int cw = TextRenderer.MeasureText(new string('9', digits), rtb.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
            int w = cw + 26; if (w != Width) Width = w; Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(BackColor); using (var pen = new Pen(Color.FromArgb(45, 255, 255, 255))) g.DrawLine(pen, Width - 1, 0, Width - 1, Height);
            if (rtb.TextLength == 0) { TextRenderer.DrawText(g, "1", rtb.Font, new Rectangle(0, 2, Width - 12, 24), Dim, TextFormatFlags.Right | TextFormatFlags.NoPadding); return; }
            int curLine = rtb.GetLineFromCharIndex(rtb.SelectionStart), first = rtb.GetLineFromCharIndex(rtb.GetCharIndexFromPosition(new Point(0, 0))), errLine = Owner?.errorLine ?? 0;
            for (int line = Math.Max(0, first); ; line++)
            {
                int ci = rtb.GetFirstCharIndexFromLine(line); if (ci < 0) break; var pt = rtb.GetPositionFromCharIndex(ci); if (pt.Y > Height) break;
                bool bad = line + 1 == errLine; var col = bad ? Bad : line == curLine ? Cur : Dim;
                if (bad) { using var br = new SolidBrush(Color.FromArgb(60, 255, 90, 80)); g.FillRectangle(br, 0, pt.Y, Width - 1, rtb.Font.Height); }
                TextRenderer.DrawText(g, (line + 1).ToString(), rtb.Font, new Rectangle(0, pt.Y, Width - 12, rtb.Font.Height + 2), col, TextFormatFlags.Right | TextFormatFlags.NoPadding);
            }
        }
    }
}
