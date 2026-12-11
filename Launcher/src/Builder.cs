// Builder.exe: pick doom2.wad and the Aliens: Eradication pk3 (plus the optional
// mapset wad) and produce a single AliensEradication.exe that boots straight into the game.
// The launcher stub and the GZDoom engine are embedded in this exe as resources.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Aliens: Eradication Builder")]
[assembly: AssemblyProduct("Aliens: Eradication Builder")]

class BuilderForm : Form
{
    TextBox iwadBox, pk3Box, mapBox, outBox;
    Button buildBtn;
    ProgressBar bar;
    Label status;

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new BuilderForm());
    }

    BuilderForm()
    {
        Text = "Aliens: Eradication Builder";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 300);
        Font = new Font("Segoe UI", 9f);

        int y = 14;
        iwadBox = AddRow("Doom II IWAD (doom2.wad):", ref y, "Doom II IWAD|doom2.wad;*.wad|All files|*.*", false);
        pk3Box = AddRow("Aliens: Eradication .pk3:", ref y, "PK3 files|*.pk3|All files|*.*", false);
        mapBox = AddRow("Eradication mapset .wad (optional, for the 8-map campaign):", ref y, "WAD files|*.wad|All files|*.*", false);
        outBox = AddRow("Output exe:", ref y, "Executable|*.exe", true);

        // The created exe defaults to the folder Builder.exe lives in.
        outBox.Text = Path.Combine(Application.StartupPath, "AliensEradication.exe");
        // Pre-fill anything found in Builder.exe's folder or any subfolder of it.
        FillFrom(Application.StartupPath, true);
        pk3Box.TextChanged += delegate { AutoFill(); };

        buildBtn = new Button { Text = "Build AliensEradication.exe", Left = 12, Top = y + 4, Width = 200, Height = 30 };
        buildBtn.Click += delegate { StartBuild(); };
        Controls.Add(buildBtn);
        bar = new ProgressBar { Left = 222, Top = y + 8, Width = 326, Height = 22, Maximum = 1000 };
        Controls.Add(bar);
        status = new Label { Left = 12, Top = y + 44, Width = 536, Height = 36, Text = "Choose your files, then click Build." };
        Controls.Add(status);
    }

    TextBox AddRow(string caption, ref int y, string filter, bool save)
    {
        Controls.Add(new Label { Text = caption, Left = 12, Top = y, Width = 536, AutoSize = false });
        var tb = new TextBox { Left = 12, Top = y + 20, Width = 446 };
        var btn = new Button { Text = "Browse...", Left = 466, Top = y + 19, Width = 82, Height = 25 };
        btn.Click += delegate
        {
            FileDialog dlg = save ? (FileDialog)new SaveFileDialog { FileName = "AliensEradication.exe" } : new OpenFileDialog();
            dlg.Filter = filter;
            if (tb.Text.Length > 0)
            {
                try { dlg.InitialDirectory = Path.GetDirectoryName(tb.Text); } catch { }
            }
            if (dlg.ShowDialog(this) == DialogResult.OK) tb.Text = dlg.FileName;
        };
        Controls.Add(tb);
        Controls.Add(btn);
        y += 54;
        return tb;
    }

    // When a pk3 is picked, look next to it for doom2.wad and the mapset wad.
    void AutoFill()
    {
        string dir;
        try { if (!File.Exists(pk3Box.Text)) return; dir = Path.GetDirectoryName(pk3Box.Text); } catch { return; }
        FillFrom(dir, false);
    }

    // Fill any empty box with a matching file from dir (and its subfolders when recurse is set).
    void FillFrom(string dir, bool recurse)
    {
        try
        {
            if (iwadBox.Text.Length == 0)
            {
                string f = FindFile(dir, recurse, "doom2.wad", p => SafeIsIwad(p));
                if (f != null) iwadBox.Text = f;
            }
            if (pk3Box.Text.Length == 0)
            {
                string f = FindFile(dir, recurse, "ALIENS_ERADICATION*.pk3", null);
                if (f != null) pk3Box.Text = f;
            }
            if (mapBox.Text.Length == 0)
            {
                string f = FindFile(dir, recurse, "ERADICATION_MAPSET*.wad", null);
                if (f != null) mapBox.Text = f;
            }
        }
        catch { }
    }

    // Breadth-first search so the copy closest to the top of the folder wins.
    static string FindFile(string root, bool recurse, string pattern, Func<string, bool> accept)
    {
        var queue = new Queue<string>();
        queue.Enqueue(root);
        int visited = 0;
        while (queue.Count > 0 && visited++ < 20000)
        {
            string dir = queue.Dequeue();
            try
            {
                var hits = Directory.GetFiles(dir, pattern);
                Array.Sort(hits, StringComparer.OrdinalIgnoreCase);
                foreach (var h in hits)
                    if (accept == null || accept(h)) return h;
                if (recurse)
                {
                    var subs = Directory.GetDirectories(dir);
                    Array.Sort(subs, StringComparer.OrdinalIgnoreCase);
                    foreach (var s in subs)
                    {
                        // Skip reparse points (junctions/symlinks) to avoid loops.
                        if ((File.GetAttributes(s) & FileAttributes.ReparsePoint) == 0) queue.Enqueue(s);
                    }
                }
            }
            catch { }
        }
        return null;
    }

    static bool SafeIsIwad(string path)
    {
        try { return IsIwad(path); } catch { return false; }
    }

    static bool IsIwad(string path)
    {
        using (var fs = File.OpenRead(path))
        {
            var h = new byte[4];
            return fs.Read(h, 0, 4) == 4 && Encoding.ASCII.GetString(h) == "IWAD";
        }
    }

    void StartBuild()
    {
        string iwad = iwadBox.Text.Trim(), pk3 = pk3Box.Text.Trim(), map = mapBox.Text.Trim(), outPath = outBox.Text.Trim();
        if (!File.Exists(iwad)) { Fail("Choose your doom2.wad."); return; }
        if (!IsIwad(iwad)) { Fail("That file is not an IWAD. Choose the original doom2.wad."); return; }
        if (!File.Exists(pk3)) { Fail("Choose the Aliens: Eradication .pk3 file."); return; }
        if (map.Length > 0 && !File.Exists(map)) { Fail("The mapset .wad was not found. Clear the box to build without it."); return; }
        if (outPath.Length == 0) { Fail("Choose where to save the exe."); return; }
        if (!outPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) outPath += ".exe";

        buildBtn.Enabled = false;
        var worker = new BackgroundWorker { WorkerReportsProgress = true };
        worker.DoWork += (s, e) => Build(iwad, pk3, map, outPath, worker);
        worker.ProgressChanged += (s, e) => { bar.Value = e.ProgressPercentage; status.Text = (string)e.UserState; };
        worker.RunWorkerCompleted += (s, e) =>
        {
            buildBtn.Enabled = true;
            if (e.Error != null) { bar.Value = 0; Fail("Build failed: " + e.Error.Message); return; }
            bar.Value = 1000;
            status.ForeColor = SystemColors.ControlText;
            status.Text = "Done: " + outPath;
            MessageBox.Show(this, "Created " + outPath + "\n\nDouble-click it to play.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        worker.RunWorkerAsync();
    }

    void Fail(string msg) { status.ForeColor = Color.DarkRed; status.Text = msg; }

    class Entry { public string Name; public long Size; public Func<Stream> Open; }

    static void Build(string iwad, string pk3, string map, string outPath, BackgroundWorker worker)
    {
        var asm = Assembly.GetExecutingAssembly();
        var entries = new List<Entry>();

        using (var engineStream = asm.GetManifestResourceStream("engine.zip"))
        using (var zip = new ZipArchive(engineStream, ZipArchiveMode.Read))
        using (var stub = asm.GetManifestResourceStream("stub.exe"))
        {
            foreach (var ze in zip.Entries)
            {
                if (ze.FullName.EndsWith("/")) continue;
                var z = ze;
                entries.Add(new Entry { Name = z.FullName.Replace('/', '\\'), Size = z.Length, Open = () => z.Open() });
            }

            var launch = new StringBuilder();
            AddFile(entries, iwad, "doom2.wad");
            launch.AppendLine("doom2.wad");
            string pk3Name = "mods\\" + Path.GetFileName(pk3);
            AddFile(entries, pk3, pk3Name);
            launch.AppendLine(pk3Name);
            if (map.Length > 0)
            {
                string mapName = "mods\\" + Path.GetFileName(map);
                AddFile(entries, map, mapName);
                launch.AppendLine(mapName);
            }
            byte[] launchBytes = Encoding.UTF8.GetBytes(launch.ToString());
            entries.Add(new Entry { Name = "launch.txt", Size = launchBytes.Length, Open = () => new MemoryStream(launchBytes) });

            long total = 0;
            foreach (var en in entries) total += en.Size;

            string tmp = outPath + ".tmp";
            using (var outFs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
            {
                stub.CopyTo(outFs);
                long payloadOffset = outFs.Position;
                var bw = new BinaryWriter(outFs);
                bw.Write(Encoding.ASCII.GetBytes("AEPAK001"));
                bw.Write(Guid.NewGuid().ToString("N"));
                bw.Write(entries.Count);
                long done = 0;
                var buf = new byte[1 << 20];
                foreach (var en in entries)
                {
                    bw.Write(en.Name);
                    bw.Write(en.Size);
                    bw.Flush();
                    using (var src = en.Open())
                    {
                        long left = en.Size;
                        while (left > 0)
                        {
                            int n = src.Read(buf, 0, (int)Math.Min(buf.Length, left));
                            if (n <= 0) throw new EndOfStreamException("Unexpected end of " + en.Name);
                            outFs.Write(buf, 0, n);
                            left -= n;
                            done += n;
                            worker.ReportProgress((int)(done * 1000 / Math.Max(1, total)), "Packing " + en.Name);
                        }
                    }
                }
                bw.Write(payloadOffset);
                bw.Write(Encoding.ASCII.GetBytes("AEPAYLD1"));
                bw.Flush();
            }
            if (File.Exists(outPath)) File.Delete(outPath);
            File.Move(tmp, outPath);
        }
    }

    static void AddFile(List<Entry> entries, string path, string name)
    {
        string p = path;
        entries.Add(new Entry { Name = name, Size = new FileInfo(p).Length, Open = () => File.OpenRead(p) });
    }
}
