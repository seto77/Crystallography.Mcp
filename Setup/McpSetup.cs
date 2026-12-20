// 261218Cl 移動: ReciPro/Mcp/Setup/McpSetup.cs から (本文は不変。名前空間を Crystallography.Mcp に、ReciPro に残る道具から使う型とメンバーを public に、アプリ固有の値を McpApplication に)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;

namespace Crystallography.Mcp.Setup;

// 261213Ch 追加
// internal enum Client { ClaudeCode, Codex, Desktop } // 261220Cl 変更前
// internal enum SetupState { Missing, Multiple, Invalid, Conflict, Add, Update, Registered } // 261220Cl 変更前
internal enum Client { ClaudeCode, Codex, Desktop, Antigravity } // 261220Cl 変更: Antigravity (Google。アプリ・IDE・CLI が同じ mcp_config.json を読む) を追加
internal enum SetupState { Missing, Multiple, Invalid, Conflict, Add, Update, Registered, Partial } // 261220Cl 変更: Partial = 1 行にまとめたアプリのうち一部だけ登録済み (行の状態だけに使う)

// 261213Ch 追加。元のバイト列は確認から書き込みまでだけ保持。例外に内容を含めない。
// internal sealed record SetupPlan(Client Client, SetupState State, string FileName = null, string Current = null, // 261218Cl 変更前
//     string Exe = null, byte[] Original = null, byte[] Proposed = null, bool CanRegister = false, bool CanRemove = false);
// 261218Cl 変更: App = 登録するアプリ (名前・exe の名前・同梱の必須ファイル)。Apply が同じ値で書き込みを検証する
internal sealed record SetupPlan(Client Client, SetupState State, string FileName = null, string Current = null,
    // string Exe = null, byte[] Original = null, byte[] Proposed = null, bool CanRegister = false, bool CanRemove = false, McpRegistration App = null); // 261220Cl 変更前
    string Exe = null, byte[] Original = null, byte[] Proposed = null, bool CanRegister = false, bool CanRemove = false, McpRegistration App = null,
    bool Create = false); // 261220Cl 追加: Create = 設定ファイルがまだ無いので作る

// 261213Ch 追加
internal static class McpSetup
{
    // 261213Ch 追加。試験用のルートを指定した場合は実環境を探索しない。
    // private static string Find(Client client, string home) // 261218Cl 変更前
    private static string Find(McpRegistration app, Client client, string home)
    {
        // home ??= Environment.GetEnvironmentVariable("RECIPRO_MCP_SETUP_HOME"); // 261218Cl 変更前
        home ??= Environment.GetEnvironmentVariable(app.SetupHomeEnvironmentVariable); // 261218Cl 変更 (codex2 査読 a5): 環境変数の名前はアプリから
        if (home != null && !Path.IsPathFullyQualified(home)) throw new InvalidDataException();
        string profile = home ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (client == Client.ClaudeCode)
            return Path.Combine(home ?? Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") ?? profile, ".claude.json");
        if (client == Client.Codex)
            return Path.Combine(home == null && Environment.GetEnvironmentVariable("CODEX_HOME") is string dir
                ? dir : Path.Combine(profile, ".codex"), "config.toml");

        // 261220Cl 追加: Google Antigravity のアプリ・IDE・CLI が共有する設定 (https://antigravity.google/docs/mcp/)
        if (client == Client.Antigravity)
            return Path.Combine(profile, ".gemini", "config", "mcp_config.json");

        string roaming = home != null ? Path.Combine(home, "AppData", "Roaming") :
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string local = home != null ? Path.Combine(home, "AppData", "Local") :
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        const string name = "claude_desktop_config.json";
        var candidates = new List<string> { Path.Combine(roaming, "Claude", name) };
        foreach (var folder in new[] { "Packages", "Claude-Data" })
        {
            var root = Path.Combine(local, folder);
            if (!SafePath(root, true)) continue;
            foreach (var sub in Directory.EnumerateDirectories(root))
            {
                var family = Path.GetFileName(sub);
                if (!family.StartsWith("Claude_", StringComparison.OrdinalIgnoreCase) &&
                    !family.StartsWith("AnthropicPBC.Claude_", StringComparison.OrdinalIgnoreCase)) continue;
                candidates.Add(folder == "Packages" ? Path.Combine(sub, "LocalCache", "Roaming", "Claude", name) : Path.Combine(sub, name));
            }
        }
        var found = candidates.Where(p => SafePath(p)).ToArray();
        if (found.Length == 0) found = candidates.Where(p => SafePath(Path.GetDirectoryName(p), true)).ToArray(); // 261220Cl 追加: 設定ファイルがまだ無いときは、アプリのフォルダーのある所に作る
        return found.Length > 1 ? "" : found.FirstOrDefault();
    }

    /// <summary>261220Cl 追加: 設定ファイルがまだ無いとき、新しく作ってよいか (そのアプリのフォルダーがある = 入っている)。
    /// Claude Code の .claude.json は初回の起動で必ず作られ、登録のほかの状態も持つので、こちらからは作らない。</summary>
    private static bool CanCreate(Client client, string path)
    {
        string folder = Path.GetDirectoryName(path);
        return client switch
        {
            Client.Codex or Client.Desktop => SafePath(folder, true),
            // 共有の設定のフォルダー (config) か、Antigravity 自身のデータのフォルダー (antigravity・antigravity-cli など) があるとき
            Client.Antigravity => SafePath(folder, true) || (SafePath(Path.GetDirectoryName(folder), true) &&
                Directory.EnumerateDirectories(Path.GetDirectoryName(folder), "antigravity*").Any(d => SafePath(d, true))),
            _ => false
        };
    }

    // 261213Ch 追加。先祖から順に調べる。存在しない場合とアクセス拒否を区別する。
    private static bool SafePath(string path, bool directory = false)
    {
        if (!Path.IsPathFullyQualified(path) || !char.IsAsciiLetter(path[0]) || path[1] != ':' ||
            new DriveInfo(path[..3]).DriveType == DriveType.Network)
            throw new InvalidDataException();
        string part = path[..3];
        try
        {
            foreach (var segment in Path.GetFullPath(path)[3..].Split(Path.DirectorySeparatorChar))
            {
                part = Path.Combine(part, segment);
                if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException();
            }
            if (Directory.Exists(part) != directory) throw new InvalidDataException();
            return true;
        }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }

    // 261213Ch 追加。ZIP ビューアからの一時展開やデータ欠落時も古い登録は解除できる。
    // 261217Cl 変更: exe のパスのリンク (OneDrive で同期したデスクトップ・ドキュメントなど) は拒まない。
    // 書き換えるのは設定ファイルだけで、exe のパスは文字として書くだけのため。リンクの検査 (SafePath) は設定ファイルの側に残す。
    // 以前は SafePath(exe) が例外を投げ、Plan で 3 つのクライアントすべてが Invalid (安全に編集できません) になっていた。
    // 一時フォルダー・ネットワークの除外は、元のパスとリンクを解いた実体のパスの両方で見る (リンクの先が一時フォルダーや共有なら拒む)。
    // internal static bool CanRegister(string exe) // 261218Cl 変更前 (3 行)
    // {
    //     if (string.IsNullOrEmpty(exe) || !string.Equals(Path.GetFileName(exe), "ReciPro.exe", StringComparison.OrdinalIgnoreCase) ||
    //         !File.Exists(exe) || !File.Exists(Path.Combine(Path.GetDirectoryName(exe), "AMCSD.cdb4"))) return false;
    // 261218Cl 変更: exe の名前と同梱の必須ファイルはアプリの設定から (ReciPro は ReciPro.exe と AMCSD.cdb4)
    internal static bool CanRegister(McpRegistration app, string exe)
    {
        if (string.IsNullOrEmpty(exe) || !string.Equals(Path.GetFileName(exe), app.ExeFileName, StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(exe) || app.RequiredFiles.Any(f => !File.Exists(Path.Combine(Path.GetDirectoryName(exe), f)))) return false;
        string temp = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) + Path.DirectorySeparatorChar;
        //return !Path.GetFullPath(exe).StartsWith(temp, StringComparison.OrdinalIgnoreCase) && SafePath(exe);
        if (!Path.IsPathFullyQualified(exe)) return false; // 261217Cl 追加
        string full = Path.GetFullPath(exe), real = FinalPath(full, false), tempReal = FinalPath(temp, true); // 261217Cl 追加
        if (real == null || tempReal == null) return false; // 一時フォルダーの実体を解けなくても登録しない
        static bool Local(string p) => p.Length > 2 && char.IsAsciiLetter(p[0]) && p[1] == ':' && new DriveInfo(p[..3]).DriveType != DriveType.Network;
        static bool Under(string p, string dir) => dir != null &&
            p.StartsWith(Path.TrimEndingDirectorySeparator(dir) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        return Local(full) && Local(real) && !Under(full, temp) && !Under(real, temp) && !Under(full, tempReal) && !Under(real, tempReal);
    }

    // 261217Cl 追加。リンクを解いた実体のパス (先頭の \\?\ を除く。共有は \\server\share\… の形)。開けなければ null。
    private static string FinalPath(string path, bool directory)
    {
        using var handle = CreateFileW(path, 0, FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero, FileMode.Open,
            directory ? 0x02000000u : 0u, IntPtr.Zero); // FILE_FLAG_BACKUP_SEMANTICS はフォルダーを開くのに要る
        if (handle.IsInvalid) return null;
        var buffer = new char[32768];
        uint n = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Length, 0);
        if (n == 0 || n >= buffer.Length) return null;
        var s = new string(buffer, 0, (int)n);
        return s.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase) ? @"\\" + s[8..] : s.StartsWith(@"\\?\") ? s[4..] : s;
    }

    // 261217Cl 追加
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string name, uint access, FileShare share, IntPtr security,
        FileMode mode, uint flags, IntPtr template);

    // 261217Cl 追加
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(Microsoft.Win32.SafeHandles.SafeFileHandle file, [System.Runtime.InteropServices.Out] char[] buffer, uint length, uint flags);

    // 261213Ch 追加。状態表示と適用のプレビューを同じ規則で作る。
    // internal static SetupPlan Plan(Client client, string exe, bool remove = false, string home = null) // 261218Cl 変更前
    internal static SetupPlan Plan(McpRegistration app, Client client, string exe, bool remove = false, string home = null)
    {
        try
        {
            string path = Find(app, client, home); // 261218Cl 変更: app
            if (path == "") return new(client, SetupState.Multiple);
            // if (path == null || !SafePath(path)) return new(client, SetupState.Missing); // 261220Cl 変更前 (2 行)
            // var original = File.ReadAllBytes(path);
            bool create = path != null && !SafePath(path); // 261220Cl 追加: 設定ファイルがまだ無い
            if (path == null || (create && !CanCreate(client, path))) return new(client, SetupState.Missing);
            byte[] original = create ? [] : File.ReadAllBytes(path);
            bool allowed = !remove && CanRegister(app, exe); // 261218Cl 変更: app
            // var proposed = Registration.Edit(app, original, client == Client.Codex, allowed ? exe : null, out var registration, remove); // 261218Cl 変更: app。261220Cl 変更前
            // 261220Cl 変更: 無い・空の JSON の設定は {} から始める (Antigravity は空のファイルを置くことがある)
            bool blank = client != Client.Codex && System.Text.Encoding.UTF8.GetString(original).Trim('\uFEFF', ' ', '\t', '\r', '\n').Length == 0;
            byte[] basis = blank ? "{}"u8.ToArray() : original;
            var proposed = Registration.Edit(app, basis, client == Client.Codex, allowed ? exe : null, out var registration, remove);
            if (proposed == basis) proposed = original;
            var old = registration.Command;
            var state = old == null ? SetupState.Add :
                string.Equals(old, exe, StringComparison.OrdinalIgnoreCase) ? SetupState.Registered : SetupState.Update;
            return new(client, state, path, old, remove ? null : exe, original, proposed, allowed, registration.CanRemove, app, create); // 261218Cl 変更: app。261220Cl 変更: create
        }
        catch (RegistrationConflict) { return new(client, SetupState.Conflict); }
        catch (Exception) { return new(client, SetupState.Invalid); }
    }

    /// <summary>261220Cl 追加: 1 行にまとめて見せるアプリ (Claude Desktop と Claude Code) の状態。入っていないアプリは数えない。
    /// 問題のあるものを先に、次に「一部だけ登録済み」を示す (どのアプリがどうなのかは窓の欄に並べる)。</summary>
    internal static SetupState Combine(IEnumerable<SetupPlan> plans)
    {
        var states = plans.Select(p => p.State).Where(s => s != SetupState.Missing).ToHashSet();
        if (states.Count == 0) return SetupState.Missing;
        foreach (var problem in new[] { SetupState.Invalid, SetupState.Multiple, SetupState.Conflict, SetupState.Update })
            if (states.Contains(problem)) return problem;
        return states.Count == 2 ? SetupState.Partial : states.Single(); // 残るのは Add と Registered
    }

    // 261213Ch 追加。控え付きの置換のみ。外部の変更を上書きするリトライや自動復旧はしない。
    internal static bool Apply(SetupPlan plan, out string backup, string home = null)
    {
        backup = null;
        string path = plan.FileName;
        if (plan.Original == null || plan.Proposed == null || path == null || plan.App == null) return false; // 261218Cl 変更: App も
        // 261213Ch 追加設定のある登録は、変更なしの解除成功としても扱わない。
        if (plan.Exe == null && plan.Current != null && !plan.CanRemove) return false;
        if (plan.Original == plan.Proposed) return plan.State == SetupState.Registered || plan.Exe == null;
        string temp = path + "." + plan.App.Name + "-" + Guid.NewGuid().ToString("N") + ".tmp"; // 261218Cl 変更: 旧 ".recipro-"
        bool created = false;
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            // using var gate = new Mutex(false, @"Global\ReciPro.McpSetup." + identity.User.Value); // 261220Cl 変更前
            using var gate = new Mutex(false, @"Global\Crystallography.McpSetup." + identity.User.Value); // アプリをまたいで共通 (同じ設定ファイルを書く)。261220Cl 変更: アプリに依らない名前 (前の名前の版は公開していない)
            try { if (!gate.WaitOne(0)) return false; }
            catch (AbandonedMutexException) { }
            try
            {
                // if (Find(plan.App, plan.Client, home) != path || !SafePath(path) || (plan.Exe != null && !CanRegister(plan.App, plan.Exe))) return false; // 261218Cl 変更: App。261220Cl 変更前
                if (Find(plan.App, plan.Client, home) != path || SafePath(path) == plan.Create || (plan.Exe != null && !CanRegister(plan.App, plan.Exe))) return false; // 261220Cl 変更: 作るときは、まだ無いこと
                if (plan.Create) // 261220Cl 追加: 新しいファイルを作る (控えは無い。権限はフォルダーから受け継ぐ。先に誰かが作っていたら上書きしない)
                {
                    if (!CanCreate(plan.Client, path)) return false;
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        created = true;
                        file.Write(plan.Proposed);
                        file.Flush(true);
                    }
                    File.Move(temp, path, false);
                    created = false;
                    var made = File.ReadAllBytes(path);
                    Registration.Edit(plan.App, made, plan.Client == Client.Codex, null, out var entry);
                    return made.AsSpan().SequenceEqual(plan.Proposed) && entry.Command == plan.Exe;
                }
                var acl = new FileSecurity();
                acl.SetAccessRuleProtection(true, false);
                acl.AddAccessRule(new FileSystemAccessRule(identity.User, FileSystemRights.FullControl, AccessControlType.Allow));
                using (var file = new FileInfo(temp).Create(FileMode.CreateNew, FileSystemRights.FullControl,
                    FileShare.None, 4096, FileOptions.None, acl))
                {
                    created = true;
                    file.Write(plan.Proposed);
                    file.Flush(true);
                }
                if (!File.ReadAllBytes(temp).AsSpan().SequenceEqual(plan.Proposed)) return false;
                string copy = path + "." + plan.App.Name + "-backup-" + // 261218Cl 変更: 旧 ".recipro-backup-"
                     DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
                if (SafePath(copy) || !SafePath(path) || !SafePath(temp)) return false;
                // プレビューの全バイトを照合した直後に置換。控えも確認して最後の瞬間の競合を検出する。
                if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(plan.Original)) return false;
                backup = copy;
                File.Replace(temp, path, copy);
                created = false;
                var saved = File.ReadAllBytes(path);
                if (!saved.AsSpan().SequenceEqual(plan.Proposed) || !File.ReadAllBytes(copy).AsSpan().SequenceEqual(plan.Original))
                    return false;
                Registration.Edit(plan.App, saved, plan.Client == Client.Codex, null, out var actual); // 261218Cl 変更: App
                return actual.Command == plan.Exe;
            }
            finally { gate.ReleaseMutex(); }
        }
        catch (Exception)
        {
            if (backup != null && !File.Exists(backup)) backup = null;
            return false;
        }
        finally
        {
            if (created)
                try { if (SafePath(temp)) File.Delete(temp); }
                catch (Exception) { }
        }
    }
}
