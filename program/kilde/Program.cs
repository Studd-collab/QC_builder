// QC Chart Builder som Windows-program.
// Viser appen (index.html, lagt ind i exe-filen af byg.ps1) i et eget vindue og står for det,
// en webside ikke selv kan: datafilen på disken, sikkerhedskopier og Gem/Åbn-vinduerne.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("QC Chart Builder")]
[assembly: AssemblyProduct("QC Chart Builder")]
[assembly: AssemblyDescription("Intern kvalitetskontrol til laboratoriet")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

static class Program
{
    public const string Name = "QC Chart Builder";

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // --data <mappe> bruger en anden datamappe, fx til afprøvning
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Name);
        bool custom = false;
        for (int i = 0; i + 1 < args.Length; i++)
            if (args[i] == "--data") { dir = Path.GetFullPath(args[i + 1]); custom = true; }

        string key = Hash(dir.TrimEnd('\\').ToLowerInvariant());
        bool first;
        using (var mutex = new Mutex(true, "Local\\QCChartBuilder_" + key, out first))
        using (var wake = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\QCChartBuilderVis_" + key))
        {
            // to vinduer på samme datafil ville overskrive hinanden, så vis det, der allerede er åbent
            if (!first) { wake.Set(); return; }
            try
            {
                var store = new Store(dir);
                if (!store.Load()) return;
                Application.Run(new MainForm(store, wake, custom, key));
            }
            catch (Exception ex)
            {
                Msg("Programmet kunne ikke starte.\n\n" + ex.Message, MessageBoxIcon.Error);
            }
            GC.KeepAlive(mutex);
        }
    }

    static string Hash(string s)
    {
        using (var h = SHA256.Create())
            return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(s)), 0, 6).Replace("-", "");
    }

    public static void Msg(string text, MessageBoxIcon icon)
    {
        MessageBox.Show(text, Name, MessageBoxButtons.OK, icon);
    }
}

/// <summary>Datafilen og dens sikkerhedskopier.</summary>
class Store
{
    public readonly string Dir, FilePath, BackupDir;
    public string Json; // indholdet af datafilen; null = ingen data endnu
    const int KeepDaily = 60;

    public Store(string dir)
    {
        Dir = dir;
        FilePath = Path.Combine(dir, "qc-data.json");
        BackupDir = Path.Combine(dir, "Sikkerhedskopier");
    }

    /// <summary>Læser datafilen. Mangler den eller er den ødelagt, tilbydes nyeste sikkerhedskopi. false = luk programmet.</summary>
    public bool Load()
    {
        Directory.CreateDirectory(BackupDir);
        bool exists = File.Exists(FilePath);
        if (exists)
        {
            string text = File.ReadAllText(FilePath, Encoding.UTF8); // kan filen ikke læses, stopper programmet uden at røre den
            if (Counts(text) != null) { Json = text; return true; }
        }
        string bak = new DirectoryInfo(BackupDir).GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc)
            .Select(f => f.FullName).FirstOrDefault(IsValidFile);
        if (!exists && bak == null) return true; // første start

        string problem = exists ? "Datafilen er beskadiget og kan ikke læses:\n" : "Datafilen mangler:\n";
        string q = problem + FilePath + "\n\n" + (bak != null
            ? "Vil du hente den nyeste sikkerhedskopi fra " + File.GetLastWriteTime(bak).ToString("dd-MM-yyyy HH:mm") + "?\n\nJa: hent sikkerhedskopien\nNej: start uden data\nAnnullér: luk programmet"
            : "Der er ingen sikkerhedskopi. Vil du starte uden data?\n\nJa: start uden data\nNej: luk programmet");
        if (exists) q += "\n\nDen beskadigede fil slettes ikke, men får et andet navn.";
        var a = MessageBox.Show(q, Program.Name, bak != null ? MessageBoxButtons.YesNoCancel : MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (a == DialogResult.Cancel || (bak == null && a == DialogResult.No)) return false;
        if (exists) File.Move(FilePath, Path.Combine(Dir, "qc-data_beskadiget_" + Stamp() + ".json"));
        if (bak != null && a == DialogResult.Yes)
        {
            string text = File.ReadAllText(bak, Encoding.UTF8);
            WriteSafely(FilePath, Encoding.UTF8.GetBytes(text), null, 5);
            Json = text;
        }
        return true;
    }

    static bool IsValidFile(string path)
    {
        try { return Counts(File.ReadAllText(path, Encoding.UTF8)) != null; } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
    }

    /// <summary>Antal mapper, opsætninger, kørsler og logposter, eller null hvis teksten ikke er QC-data.</summary>
    public static int[] Counts(string json)
    {
        try
        {
            var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            var d = ser.DeserializeObject(json) as Dictionary<string, object>;
            if (d == null || !d.ContainsKey("analytes") || !d.ContainsKey("runs")) return null;
            var n = new List<int>();
            foreach (var c in new[] { "groups", "analytes", "runs", "log", "settings" })
            {
                object v;
                if (!d.TryGetValue(c, out v)) { n.Add(0); continue; }
                var col = v as Dictionary<string, object>;
                if (col == null || col.Values.Any(x => !(x is Dictionary<string, object>))) return null;
                n.Add(col.Count);
            }
            return n.ToArray();
        }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    public void Save(string json)
    {
        if (Counts(json) == null) throw new InvalidDataException("Data fra vinduet var ufuldstændige.");
        Directory.CreateDirectory(BackupDir);
        if (File.Exists(FilePath))
        {
            // dagens første gemning: gem filen, som den så ud før i dag
            string daily = Path.Combine(BackupDir, "qc-data_" + DateTime.Now.ToString("yyyy-MM-dd") + ".json");
            if (!File.Exists(daily)) { Copy(daily); Prune(); }
            // forsvinder over halvdelen af indholdet på én gang (fx Slet alle data), gemmes en ekstra kopi
            else if (Json != null && Json.Length > 2000 && json.Length < Json.Length / 2) Backup("før-sletning");
        }
        WriteSafely(FilePath, Encoding.UTF8.GetBytes(json), Path.Combine(BackupDir, "qc-data_forrige.json"), 5);
        Json = json;
    }

    public void Backup(string why)
    {
        if (File.Exists(FilePath)) Copy(Path.Combine(BackupDir, "qc-data_" + why + "_" + Stamp() + ".json"));
    }

    void Copy(string target)
    {
        string tmp = target + ".tmp";
        File.Copy(FilePath, tmp, true);
        File.Delete(target);
        File.Move(tmp, target);
    }

    void Prune()
    {
        foreach (var f in new DirectoryInfo(BackupDir).GetFiles("qc-data_????-??-??.json").OrderByDescending(f => f.Name).Skip(KeepDaily))
            try { f.Delete(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    static string Stamp() { return DateTime.Now.ToString("yyyy-MM-dd_HHmmss"); }

    /// <summary>Skriver først en hel ny fil og bytter den så ind i ét trin, så en afbrudt gemning aldrig ødelægger den gamle.</summary>
    public static void WriteSafely(string path, byte[] data, string previous, int tries)
    {
        string tmp = path + ".tmp";
        try
        {
            using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                f.Write(data, 0, data.Length);
                f.Flush(true);
            }
            for (int i = 1; ; i++)
            {
                try
                {
                    if (File.Exists(path)) File.Replace(tmp, path, previous, true); else File.Move(tmp, path);
                    return;
                }
                catch (Exception ex)
                {
                    // antivirus o.l. kan holde filen et øjeblik
                    if (i >= tries || !(ex is IOException || ex is UnauthorizedAccessException)) throw;
                    Thread.Sleep(120);
                }
            }
        }
        catch
        {
            try { File.Delete(tmp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }
}

class MainForm : Form
{
    const string Origin = "https://qc-chart-builder.invalid/"; // findes ikke på nettet; alt besvares af programmet selv
    readonly Store store;
    readonly string profile;
    readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill };
    readonly RegisteredWaitHandle wakeWait;
    readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    bool pageReady, mayClose, closing;
    TaskCompletionSource<bool> flushed;

    public MainForm(Store store, EventWaitHandle wake, bool custom, string key)
    {
        this.store = store;
        profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Program.Name, "Vindue-" + key);
        Text = Program.Name + (custom ? " – " + store.Dir : "");
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        var area = Screen.PrimaryScreen.WorkingArea;
        MinimumSize = new Size(480, 400);
        Size = new Size(Math.Min(area.Width, area.Width * 9 / 10), Math.Min(area.Height, area.Height * 9 / 10));
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(web);
        wakeWait = ThreadPool.RegisterWaitForSingleObject(wake, (s, t) =>
        {
            try { BeginInvoke((Action)ComeForward); } catch (InvalidOperationException) { }
        }, null, -1, false);
        Shown += async (s, e) => await StartWeb();
        FormClosing += OnClosingForm;
        FormClosed += (s, e) => wakeWait.Unregister(null);
    }

    void ComeForward()
    {
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    async Task StartWeb()
    {
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, profile);
            await web.EnsureCoreWebView2Async(env);
            var c = web.CoreWebView2;
            c.Settings.AreDevToolsEnabled = false;
            c.Settings.AreBrowserAcceleratorKeysEnabled = false; // F5 ville rydde tal, der er tastet men ikke gemt
            c.Settings.IsStatusBarEnabled = false;
            c.Settings.IsGeneralAutofillEnabled = false;
            c.Settings.IsPasswordAutosaveEnabled = false;
            c.Settings.IsReputationCheckingRequired = false; // der åbnes aldrig sider fra nettet
            c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            c.WebResourceRequested += OnRequest;
            c.NavigationStarting += (s, e) => { if (!e.Uri.StartsWith(Origin, StringComparison.Ordinal)) e.Cancel = true; };
            c.NewWindowRequested += (s, e) => e.Handled = true;
            c.DownloadStarting += (s, e) => e.Cancel = true;
            c.ContextMenuRequested += OnContextMenu;
            c.WebMessageReceived += OnMessage;
            c.ProcessFailed += (s, e) =>
            {
                if (e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessExited && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.BrowserProcessExited) return;
                pageReady = false;
                Program.Msg("Vinduet holdt op med at svare. Data, der er gemt, er i behold.\n\nLuk programmet, og åbn det igen.", MessageBoxIcon.Error);
            };
            await c.AddScriptToExecuteOnDocumentCreatedAsync(Resource("bro.js"));
            c.Navigate(Origin);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            Program.Msg("Programmet bruger Microsoft Edge WebView2 til at vise sit vindue, og den findes ikke på denne pc.\n\nDen følger normalt med Windows 11. Bed IT-afdelingen om at installere \"Microsoft Edge WebView2 Runtime\".", MessageBoxIcon.Error);
            mayClose = true; Close();
        }
        catch (Exception ex)
        {
            Program.Msg("Vinduet kunne ikke åbnes.\n\n" + ex.Message, MessageBoxIcon.Error);
            mayClose = true; Close();
        }
    }

    static string Resource(string name)
    {
        using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name), Encoding.UTF8)) return r.ReadToEnd();
    }

    // kun klip/kopiér/sæt ind, ikke browserens egne punkter
    static void OnContextMenu(object s, CoreWebView2ContextMenuRequestedEventArgs e)
    {
        var keep = new[] { "undo", "redo", "cut", "copy", "paste", "selectAll" };
        for (int i = e.MenuItems.Count - 1; i >= 0; i--)
            if (!keep.Contains(e.MenuItems[i].Name)) e.MenuItems.RemoveAt(i);
        if (e.MenuItems.Count == 0) e.Handled = true;
    }

    /* ---------- lukning: vent på, at det sidste er gemt ---------- */

    void OnMessage(object s, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string m = e.TryGetWebMessageAsString();
        if (m == "ready") pageReady = true;
        else if (m.StartsWith("flushed:") && flushed != null) flushed.TrySetResult(m == "flushed:ok");
    }

    async void OnClosingForm(object s, FormClosingEventArgs e)
    {
        if (mayClose || !pageReady || e.CloseReason == CloseReason.WindowsShutDown) return;
        e.Cancel = true;
        if (closing) return;
        closing = true;
        try
        {
            flushed = new TaskCompletionSource<bool>();
            web.CoreWebView2.PostWebMessageAsString("flush");
            bool ok = await Task.WhenAny(flushed.Task, Task.Delay(8000)) == flushed.Task && flushed.Task.Result;
            if (!ok && MessageBox.Show(this, "De seneste ændringer er ikke gemt i datafilen:\n" + store.FilePath + "\n\nVil du lukke alligevel og miste dem?", Program.Name,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            mayClose = true;
        }
        finally { closing = false; }
        Close();
    }

    /* ---------- forespørgsler fra siden ---------- */

    void OnRequest(object s, CoreWebView2WebResourceRequestedEventArgs e)
    {
        string uri = e.Request.Uri;
        if (uri.StartsWith("data:") || uri.StartsWith("blob:")) return;
        if (!uri.StartsWith(Origin, StringComparison.Ordinal)) { e.Response = Reply(403, "", "text/plain"); return; }
        string path = uri.Substring(Origin.Length), query = "";
        int q = path.IndexOf('?');
        if (q >= 0) { query = path.Substring(q + 1); path = path.Substring(0, q); }
        if (path == "" && e.Request.Method == "GET") { e.Response = Reply(200, Resource("app.html"), "text/html; charset=utf-8"); return; }
        if (!path.StartsWith("api/")) { e.Response = Reply(404, "", "text/plain"); return; }

        byte[] body = new byte[0];
        if (e.Request.Content != null)
            using (var m = new MemoryStream()) { e.Request.Content.CopyTo(m); body = m.ToArray(); }
        // svaret gives bagefter, så Gem/Åbn-vinduerne ikke vises inde i selve hændelsen
        var wait = e.GetDeferral();
        BeginInvoke((Action)(() =>
        {
            try { e.Response = Reply(200, Answer(path.Substring(4), query, body), "application/json; charset=utf-8"); }
            catch (Exception ex) { e.Response = Reply(500, js.Serialize(new { message = ex.Message }), "application/json; charset=utf-8"); }
            finally { wait.Complete(); }
        }));
    }

    CoreWebView2WebResourceResponse Reply(int code, string text, string type)
    {
        string head = "Content-Type: " + type + "\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\n"
            + "Content-Security-Policy: default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src 'self' data: blob:; connect-src 'self'; form-action 'none'; base-uri 'none'";
        return web.CoreWebView2.Environment.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(text)), code, code == 200 ? "OK" : "Fejl", head);
    }

    string Answer(string api, string query, byte[] body)
    {
        switch (api)
        {
            case "data":
                return "{\"file\":" + js.Serialize(store.FilePath) + ",\"build\":" + js.Serialize(Resource("version.txt").Trim()) + ",\"data\":" + (store.Json ?? "null") + "}";
            case "save":
                store.Save(Encoding.UTF8.GetString(body));
                return Status("ok");
            case "export":
                return Export(Uri.UnescapeDataString(query), body);
            case "backup":
                if (store.Json == null) { Program.Msg("Der er ingen data at gemme endnu.", MessageBoxIcon.Information); return Status("declined"); }
                return SaveAs("qc-data_" + DateTime.Now.ToString("yyyy-MM-dd") + ".json", Encoding.UTF8.GetBytes(store.Json));
            case "import":
                return Import();
            case "folder":
                Process.Start("explorer.exe", File.Exists(store.FilePath) ? "/select,\"" + store.FilePath + "\"" : "\"" + store.Dir + "\"").Dispose();
                return Status("ok");
        }
        throw new InvalidOperationException("Ukendt kald: " + api);
    }

    string Status(string s) { return js.Serialize(new { status = s }); }

    // Appen pakker .xlsm i en .zip, fordi den ikke må hentes direkte fra claude.ai. Her gemmes selve .xlsm-filen.
    string Export(string name, byte[] data)
    {
        if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            using (var z = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read))
            {
                var x = z.Entries.SingleOrDefault(n => n.Name.EndsWith(".xlsm", StringComparison.OrdinalIgnoreCase));
                if (x != null)
                    using (var from = x.Open())
                    using (var to = new MemoryStream()) { from.CopyTo(to); data = to.ToArray(); name = x.Name; }
            }
        return SaveAs(name, data);
    }

    string SaveAs(string name, byte[] data)
    {
        string ext = Path.GetExtension(name).ToLowerInvariant();
        string kind = ext == ".xlsm" ? "Excel-projektmappe med makroer" : ext == ".xlsx" ? "Excel-projektmappe" : ext == ".csv" ? "CSV-fil" : ext == ".json" ? "QC-data (sikkerhedskopi)" : "Fil";
        using (var d = new SaveFileDialog { FileName = name, DefaultExt = ext.TrimStart('.'), Filter = kind + " (*" + ext + ")|*" + ext, AddExtension = true, OverwritePrompt = true })
            while (true)
            {
                if (d.ShowDialog(this) != DialogResult.OK) return Status("declined");
                if (string.Equals(Path.GetFullPath(d.FileName), store.FilePath, StringComparison.OrdinalIgnoreCase))
                {
                    Program.Msg("Det er programmets egen datafil. Vælg et andet navn eller en anden mappe.", MessageBoxIcon.Warning);
                    continue;
                }
                try { Store.WriteSafely(d.FileName, data, null, 2); return Status("ok"); }
                catch (Exception ex)
                {
                    if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                    Program.Msg("Filen kunne ikke gemmes:\n" + d.FileName + "\n\nEr den åben i Excel, så luk den og prøv igen, eller vælg et andet navn.\n\n(" + ex.Message + ")", MessageBoxIcon.Warning);
                }
            }
    }

    string Import()
    {
        using (var d = new OpenFileDialog { Filter = "QC-data (*.json)|*.json", Title = "Indlæs QC-data fra fil" })
        {
            if (d.ShowDialog(this) != DialogResult.OK) return Status("declined");
            string text = File.ReadAllText(d.FileName, Encoding.UTF8);
            int[] n = Store.Counts(text), old = store.Json == null ? null : Store.Counts(store.Json);
            if (n == null) { Program.Msg("Filen indeholder ikke QC-data fra QC Chart Builder. Intet er ændret.", MessageBoxIcon.Warning); return Status("declined"); }
            Func<int[], string> tell = c => c[0] + " mapper, " + c[1] + " opsætninger, " + c[2] + " kørsler og " + c[3] + " logposter";
            string q = "Filen indeholder " + tell(n) + ".\n\n";
            if (old != null) q += "Den erstatter det, der er i programmet nu: " + tell(old) + ". Det nuværende gemmes først som en sikkerhedskopi.\n\n";
            if (MessageBox.Show(this, q + "Vil du indlæse filen?", Program.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return Status("declined");
            store.Backup("før-indlæsning");
            store.Save(text);
            return Status("ok");
        }
    }
}
