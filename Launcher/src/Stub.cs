// AliensEradication.exe launcher stub.
// The Builder appends a payload (GZDoom engine + doom2.wad + Aliens pk3/wad) to the
// end of this exe. On first run the payload is unpacked to
// %LOCALAPPDATA%\AliensEradication\game and GZDoom is started straight into the game.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Aliens: Eradication")]
[assembly: System.Reflection.AssemblyProduct("Aliens: Eradication")]

static class Stub
{
    const string TrailerMagic = "AEPAYLD1";
    const string PakMagic = "AEPAK001";

    static string RootDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AliensEradication"); } }
    static string GameDir { get { return Path.Combine(RootDir, "game"); } }

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            string self = Application.ExecutablePath;
            long payloadOffset;
            string buildId;
            using (var fs = new FileStream(self, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                payloadOffset = FindPayload(fs);
                if (payloadOffset < 0)
                {
                    MessageBox.Show("This launcher has no game data attached.\nCreate it with Builder.exe.", "Aliens: Eradication", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
                fs.Position = payloadOffset;
                var br = new BinaryReader(fs);
                if (Encoding.ASCII.GetString(br.ReadBytes(8)) != PakMagic) throw new InvalidDataException("Corrupt game data.");
                buildId = br.ReadString();
            }

            string idFile = Path.Combine(GameDir, "build.id");
            bool upToDate = File.Exists(idFile) && File.ReadAllText(idFile).Trim() == buildId
                            && File.Exists(Path.Combine(GameDir, "gzdoom.exe"));
            if (!upToDate)
            {
                if (!ExtractWithProgress(self, payloadOffset, buildId)) return 1;
            }

            Launch(args);
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not start Aliens: Eradication:\n\n" + ex.Message, "Aliens: Eradication", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    // Trailer: [int64 payloadOffset][8 bytes "AEPAYLD1"] at the very end of the file.
    static long FindPayload(FileStream fs)
    {
        if (fs.Length < 16) return -1;
        fs.Position = fs.Length - 16;
        var br = new BinaryReader(fs);
        long off = br.ReadInt64();
        string magic = Encoding.ASCII.GetString(br.ReadBytes(8));
        if (magic != TrailerMagic || off <= 0 || off >= fs.Length) return -1;
        return off;
    }

    static bool ExtractWithProgress(string self, long payloadOffset, string buildId)
    {
        var form = new Form
        {
            Text = "Aliens: Eradication",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterScreen,
            ClientSize = new Size(420, 90),
            MaximizeBox = false,
            MinimizeBox = false,
            ControlBox = false,
            Icon = Icon.ExtractAssociatedIcon(self),
        };
        var label = new Label { Text = "Preparing game files (first run only)...", Left = 12, Top = 14, Width = 396 };
        var bar = new ProgressBar { Left = 12, Top = 44, Width = 396, Height = 22, Minimum = 0, Maximum = 1000 };
        form.Controls.Add(label);
        form.Controls.Add(bar);

        Exception error = null;
        form.Shown += delegate
        {
            var t = new Thread(() =>
            {
                try
                {
                    Extract(self, payloadOffset, buildId, (frac, name) =>
                        form.BeginInvoke((Action)(() =>
                        {
                            bar.Value = Math.Max(0, Math.Min(1000, (int)(frac * 1000)));
                            label.Text = "Preparing game files (first run only): " + name;
                        })));
                }
                catch (Exception ex) { error = ex; }
                form.BeginInvoke((Action)(() => form.Close()));
            });
            t.IsBackground = true;
            t.Start();
        };
        Application.Run(form);

        if (error != null)
        {
            MessageBox.Show("Failed to unpack game files:\n\n" + error.Message, "Aliens: Eradication", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
        return true;
    }

    // Pak: "AEPAK001", string buildId, int32 count, then per file: string relPath, int64 size, bytes.
    static void Extract(string self, long payloadOffset, string buildId, Action<double, string> progress)
    {
        if (Directory.Exists(GameDir)) Directory.Delete(GameDir, true);
        Directory.CreateDirectory(GameDir);

        using (var fs = new FileStream(self, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
        {
            fs.Position = payloadOffset;
            var br = new BinaryReader(fs);
            br.ReadBytes(8);
            br.ReadString();
            int count = br.ReadInt32();
            long total = fs.Length - payloadOffset;
            var buf = new byte[1 << 20];
            for (int i = 0; i < count; i++)
            {
                string rel = br.ReadString();
                long size = br.ReadInt64();
                if (rel.Contains("..") || Path.IsPathRooted(rel)) throw new InvalidDataException("Bad path in game data: " + rel);
                string dest = Path.Combine(GameDir, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                progress((double)(fs.Position - payloadOffset) / total, rel);
                using (var outFs = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
                {
                    long left = size;
                    while (left > 0)
                    {
                        int n = fs.Read(buf, 0, (int)Math.Min(buf.Length, left));
                        if (n <= 0) throw new EndOfStreamException("Game data is truncated.");
                        outFs.Write(buf, 0, n);
                        left -= n;
                        progress((double)(fs.Position - payloadOffset) / total, rel);
                    }
                }
            }
        }
        File.WriteAllText(Path.Combine(GameDir, "build.id"), buildId);
    }

    static string Q(string s) { return "\"" + s + "\""; }

    static void Launch(string[] extraArgs)
    {
        // launch.txt: first line = IWAD, remaining lines = files to load in order.
        var lines = new List<string>();
        foreach (var l in File.ReadAllLines(Path.Combine(GameDir, "launch.txt")))
            if (l.Trim().Length > 0) lines.Add(l.Trim());

        string saves = Path.Combine(RootDir, "saves");
        Directory.CreateDirectory(saves);

        var sb = new StringBuilder();
        sb.Append("-iwad ").Append(Q(Path.Combine(GameDir, lines[0])));
        if (lines.Count > 1)
        {
            sb.Append(" -file");
            for (int i = 1; i < lines.Count; i++) sb.Append(' ').Append(Q(Path.Combine(GameDir, lines[i])));
        }
        sb.Append(" -config ").Append(Q(Path.Combine(RootDir, "gzdoom.ini")));
        sb.Append(" -savedir ").Append(Q(saves));
        // Skip the ENDOOM "press any key" text screen so quitting from the menu closes the game.
        sb.Append(" +showendoom 0");
        foreach (var a in extraArgs) sb.Append(' ').Append(Q(a));

        var psi = new ProcessStartInfo(Path.Combine(GameDir, "gzdoom.exe"), sb.ToString())
        {
            WorkingDirectory = GameDir,
            UseShellExecute = false,
        };
        Process.Start(psi);
    }
}
