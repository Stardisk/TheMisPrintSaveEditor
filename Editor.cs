using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("TheMisPrintSaveEditor")]
[assembly: AssemblyVersion("1.1.0.0")]

internal sealed class Book
{
    internal static Assembly Core;
    internal static void LoadGame(string dll)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
            if (!e.Name.StartsWith("netstandard, Version=2.1.0.0,")) return null;
            return Assembly.Load("netstandard, Version=2.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51");
        };
        Core = Assembly.Load(File.ReadAllBytes(dll));
    }
    internal readonly string PathName, Word;
    internal readonly int Page;
    readonly byte[] original;
    readonly string json;
    readonly Match index;
    readonly int target;
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

    internal static string Codec(string method, string value)
    {
        return (string)Core.GetType("Egg.Core.SaveFile", true).GetMethod(method)
            .Invoke(null, new object[] { value });
    }

    internal Book(string path)
    {
        PathName = path;
        if (new FileInfo(path).Length > 32000000) throw new InvalidDataException("File too large.");
        original = File.ReadAllBytes(path);
        string raw = Utf8.GetString(original).TrimStart('\uFEFF');
        if (!raw.StartsWith("MISPRINT1:", StringComparison.Ordinal))
            throw new InvalidDataException("Expected a MISPRINT1 save.");
        json = Codec("Unscramble", raw);
        // Keep the original text, including formatting and fields unknown to this editor.
        MatchCollection matches = Regex.Matches(json, @"""oddIndex""\s*:\s*(\d+)\s*(?=[,}])");
        if (matches.Count != 1) throw new InvalidDataException("Missing or ambiguous word index.");
        index = matches[0];
        var serializer = new JavaScriptSerializer { MaxJsonLength = 32000000 };
        var data = serializer.Deserialize<System.Collections.Generic.Dictionary<string,object>>(json);
        int odd = (int)data["oddIndex"];
        int pages = (int)data["pages"];
        Word = (string)data["oddWord"];
        int count = (int)Core.GetType("Egg.Core.EggBook", true).GetField("WordsPerPage").GetValue(null);
        if (count != 100 || pages < 1 || pages > 1000000 || odd < 0 || odd >= pages * count ||
            odd != int.Parse(index.Groups[1].Value) || string.IsNullOrWhiteSpace(Word) || Word.Length > 32)
            throw new InvalidDataException("Unsupported book format.");
        Page = odd / count + 1;
        target = -1;
        if (Page == 1 || (bool)data["found"]) return;
        if ((int)data["saveVersion"] < 1 || (int)data["saveVersion"] > 3) return;
        if (Regex.IsMatch((string)data["cleared"] ?? "", @"(^|,)\s*0(-|,|$)")) return;
        // Prefer the second word, avoiding any existing strikes on page one.
        byte[] bits = new byte[16];
        foreach (System.Collections.Generic.Dictionary<string,object> row in (System.Collections.IEnumerable)data["touched"])
            if ((int)row["page"] == 0) bits = Convert.FromBase64String((string)row["bits"]);
        for (int n = 1; n < count; n++)
        {
            if ((bits[n / 8] & (1 << (n % 8))) != 0) continue;
            target = n;
            break;
        }
    }

    internal bool CanMove { get { return target >= 0; } }
    internal static bool Running()
    {
#if SYNTHETIC_TEST
        return false;
#else
        return Process.GetProcessesByName("The Misprint").Length != 0;
#endif
    }

    internal string Move()
    {
        if (!CanMove) throw new InvalidOperationException("No available target.");
        Group digits = index.Groups[1];
        string changed = json.Remove(digits.Index, digits.Length).Insert(digits.Index, target.ToString());
        string encoded = Codec("Scramble", changed);
        string tmp = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        string backup = PathName + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".bak";
        try
        {
            File.WriteAllText(tmp, encoded, Utf8);
            Book test = new Book(tmp);
            if (test.Page != 1 || test.json != changed || test.Word != Word)
                throw new InvalidDataException("Verification failed. Save untouched.");
            if (Running()) throw new IOException("Close The Misprint first.");
            if (!File.ReadAllBytes(PathName).SequenceEqual(original))
                throw new IOException("Save changed. Reopen it and try again.");
            File.Replace(tmp, PathName, backup);
            return backup;
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}

internal sealed class Editor : Form
{
    const string Game = @"The Misprint One in a Million Words";
    const string Library = @"The Misprint_Data\Managed\Egg.Core.dll";
    static readonly string Saves = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        @"AppData\LocalLow\NaltGames\The Misprint");
    readonly TextBox path = new TextBox { ReadOnly = true, Bounds = new Rectangle(22,22,281,28) };
    readonly Button reload = new Button { Text = "Reload", Enabled = false,
        Bounds = new Rectangle(360,20,78,29), AccessibleDescription = "Reload selected save (F5)" };
    readonly Label info = new Label { Text = "Select a save file", TextAlign = ContentAlignment.MiddleCenter,
        Bounds = new Rectangle(10,59,440,57), Font = new Font("Segoe UI",16,FontStyle.Bold) };
    readonly Button move = new Button { Text = "Move misprint to page 1", Enabled = false,
        Bounds = new Rectangle(22,130,416,42), BackColor = Color.FromArgb(28,93,169),
        ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
    Book current;

    static string FindCore()
    {
        string steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        if (string.IsNullOrEmpty(steam)) return null;
        string vdf = Path.Combine(steam,@"steamapps\libraryfolders.vdf");
        var roots = new System.Collections.Generic.List<string> { steam };
        if (File.Exists(vdf))
            foreach (Match m in Regex.Matches(File.ReadAllText(vdf), @"""path""\s+""([^""]+)"""))
                roots.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
        foreach (string root in roots)
        {
            string dll = Path.Combine(root, "steamapps", "common", Game, Library);
            if (File.Exists(dll)) return dll;
        }
        return null;
    }

    Editor()
    {
        Text = "TheMisPrintSaveEditor";
        Font = new Font("Segoe UI",10);
        AutoScaleDimensions = new SizeF(96,96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(460,194);
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        var browse = new Button { Text = "...", Bounds = new Rectangle(310,20,43,29), AccessibleName="Browse" };
        Controls.AddRange(new Control[]{path,browse,reload,info,move});
        reload.Click += delegate { ReadSave(path.Text); };
        KeyPreview = true;
        KeyDown += delegate(object sender, KeyEventArgs e) {
            if (e.KeyData == Keys.F5 && reload.Enabled) {
                e.SuppressKeyPress = true;
                reload.PerformClick();
            }
        };
        browse.Click += delegate {
            using (var dlg = new OpenFileDialog { InitialDirectory = Saves, Filter="Game save (*.json)|*.json" })
                if (dlg.ShowDialog(this)==DialogResult.OK) ReadSave(dlg.FileName);
        };
        Shown += delegate {
            try {
                if (!Directory.Exists(Saves)) return;
                var files = Directory.GetFiles(Saves,"meow_book_*.json");
                if (files.Length==1) ReadSave(files[0]);
            } catch (Exception ex) { Error(ex); }
        };
        move.Click += delegate {
            try {
                if (Book.Running()) throw new IOException("Close The Misprint first.");
                string backup = current.Move();
                ReadSave(current.PathName);
                MessageBox.Show(this,"Moved to page 1.\nBackup saved next to the original file:\n"+
                    Path.GetFileName(backup),Text);
            } catch (Exception ex) { Error(ex); }
        };
    }

    void Error(Exception ex)
    {
        MessageBox.Show(this,ex.GetBaseException().Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }

    void ReadSave(string file)
    {
        move.Enabled = false;
        current = null;
        path.Text = file;
        reload.Enabled = true;
        path.SelectionStart = file.Length;
        path.ScrollToCaret();
        info.Text = "Select a save file";
        try {
            if (Book.Core == null)
            {
                string dll = FindCore();
                if (dll == null)
                {
                    using (var dlg = new OpenFileDialog { Title = "Select The Misprint.exe from your trusted Steam installation",
                        Filter = "The Misprint.exe|The Misprint.exe" })
                    {
                        if (dlg.ShowDialog(this)!=DialogResult.OK) return;
                        dll = Path.Combine(Path.GetDirectoryName(dlg.FileName),Library);
                    }
                }
                Book.LoadGame(dll);
            }
            current = new Book(file);
            info.Text = string.Format("Page {0:N0}     ·     {1}",current.Page,current.Word);
            move.Enabled = current.CanMove;
        } catch (Exception ex) { Error(ex); }
    }

    [STAThread] static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Editor());
    }
}
