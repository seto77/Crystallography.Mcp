// 261218Cl 移動: ReciPro/Mcp/McpHost.cs から (本文は不変。名前空間を Crystallography.Mcp に、ReciPro に残る道具から使う型とメンバーを public に、アプリ固有の値を McpApplication に)
using Microsoft.Win32.SafeHandles;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Crystallography.Mcp;

/// <summary>261211Cl 追加: ReciPro.exe --mcp (261218Cl: 姉妹アプリと共有。アプリの値は McpApplication で受ける)。画面を出さずに stdio の MCP サーバーとして動き、核を直接呼ぶ (作者の決定 12-11)。
/// stdout は MCP の通信だけに使う。起動直後に親から継いだ stdout のハンドルを複製して SDK 専用にし、
/// それ以外の 3 つの経路 (.NET の Console.Out・Win32 の標準出力・C ランタイムの fd 1) はすべて stderr へ向ける。</summary>
public static partial class McpHost
{
    /// <summary>261211Cl 追加: 試験用。この環境変数が 1 なら、起動の後に 3 つの経路から 1 行ずつ雑音を出す (stdout に混ざらないことを確かめる)</summary>
    // internal const string TestNoiseEnv = "RECIPRO_MCP_TEST_NOISE"; // 261218Cl 変更前
    static string TestNoiseEnv => McpApplication.Current.Name.ToUpperInvariant() + "_MCP_TEST_NOISE"; // 261218Cl 変更: アプリの名前から (ReciPro は従来と同じ)

    /// <summary>261211Cl 追加: 入口。終了コード 0 = 正常 (stdin の終わり)、2 = 標準入出力が無い</summary>
    // public static int Run(string[] args) // 261218Cl 変更前
    /// <param name="create">261218Cl 追加: アプリの設定を作る関数。道具の表を作るので、stdout を守った後に呼ぶ (codex2 a4 §2.3)</param>
    public static int Run(Func<McpApplication> create)
    {
        if (!TryOpenProtocolStreams(out var input, out var output, out var why))
        {
            try { Console.Error.WriteLine($"{Path.GetFileNameWithoutExtension(Environment.ProcessPath)} --mcp: {why}. Start it from an MCP client (stdio)."); } catch { } // 261218Cl 変更: 旧 "ReciPro --mcp"
            return 2;
        }
        MathNetProviderManager.Initialize(); // 通常の起動と同じ provider の条件 (Program.Main を参照)
        // 計算は利用者の作業の邪魔をしない優先度で (設計 §4)。Idle だと混んだ機械で job_status の応答まで止まりうるので BelowNormal
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception e) { Console.Error.WriteLine($"[mcp] priority: {e.Message}"); }
        var app = create(); // 261218Cl 追加
        McpApplication.Initialize(app); // 261218Cl 追加

        if (Environment.GetEnvironmentVariable(TestNoiseEnv) == "1")
            EmitTestNoise();

        var options = new McpServerOptions
        {
            ServerInfo = new Implementation { Name = app.Name, Title = app.Title, Version = app.Version }, // 261218Cl 変更: 旧 "recipro"・"ReciPro"・Version.VersionAndDate
            Capabilities = new ServerCapabilities { Tools = new ToolsCapability() },
            ServerInstructions = app.ServerInstructions, // 261218Cl 変更
            Handlers = new McpServerHandlers
            {
                ListToolsHandler = (request, ct) => ValueTask.FromResult(new ListToolsResult { Tools = McpTools.Tools }), // 261218Cl 変更
                CallToolHandler = (request, ct) => McpTools.CallAsync(request.Params, ct), // 261218Cl 変更
            },
        };
        using var cts = new CancellationTokenSource();
        // var transport = new StreamServerTransport(input, output, app.Name); // 261218Cl 変更: 旧 "recipro" // 261220Cl 変更前
        var transport = new StreamServerTransport(new EndWatchStream(input), output, app.Name); // 261220Cl 変更: 入力の終わりを InputEnded で知らせる
        var server = McpServer.Create(transport, options);
        // try { server.RunAsync(cts.Token).GetAwaiter().GetResult(); } // 261212Ch 変更前
        server.RunAsync(cts.Token).GetAwaiter().GetResult(); // 261212Ch
        // finally { McpJobs.CancelAll(); } // 261212Ch 接続終了後もワーカーは計算を続ける。
        return 0;
    }

    /// <summary>261220Cl 追加: 接続が切れた (stdin の終わりに達した)。SDK は実行中の呼び出しが終わるのを待ってから終わるので、待つだけの呼び出し (job_status) はこれを見て切り上げる。
    /// 呼び出しの取消にはしない (要求をまとめて流し込んで stdin を閉じる使い方でも、受け取った要求には答える)</summary>
    public static bool InputEnded => inputEnded;
    static volatile bool inputEnded;

    /// <summary>261220Cl 追加: 読むだけのストリーム。終わりに達したら <see cref="InputEnded"/> を立てる</summary>
    sealed class EndWatchStream(Stream inner) : Stream
    {
        int Seen(int n, int wanted) { if (n == 0 && wanted > 0) inputEnded = true; return n; }
        public override int Read(byte[] buffer, int offset, int count) => Seen(inner.Read(buffer, offset, count), count);
        public override int Read(Span<byte> buffer) => Seen(inner.Read(buffer), buffer.Length);
        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => Seen(await inner.ReadAsync(buffer.AsMemory(offset, count), ct).ConfigureAwait(false), count);
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) => Seen(await inner.ReadAsync(buffer, ct).ConfigureAwait(false), buffer.Length);
        protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); base.Dispose(disposing); }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    #region 標準入出力
    const int StdInput = -10, StdOutput = -11, StdError = -12;
    const uint DuplicateSameAccess = 2;

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint GetStdHandle(int nStdHandle);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetStdHandle(int nStdHandle, nint hHandle);

    [LibraryImport("kernel32.dll")]
    private static partial nint GetCurrentProcess();

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DuplicateHandle(nint hSourceProcessHandle, nint hSourceHandle, nint hTargetProcessHandle,
        out nint lpTargetHandle, uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, uint dwOptions);

    // C ランタイム (ucrtbase)。.NET の実行時と、動的に CRT を結ぶ native DLL が共有する
    [LibraryImport("ucrtbase.dll")]
    private static partial int _dup2(int fd1, int fd2);

    [LibraryImport("ucrtbase.dll", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int _open(string filename, int oflag);

    [LibraryImport("ucrtbase.dll", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int puts(string s);

    [LibraryImport("ucrtbase.dll")]
    private static partial int fflush(nint stream);

    /// <summary>stderr が無いときの行き先 (NUL)。プロセスの終わりまで閉じない</summary>
    static SafeFileHandle nulHandle;

    /// <summary>261211Cl 追加: 親から継いだ stdout を複製して MCP 専用の出力にし、ほかの経路をすべて stderr (無ければ NUL) へ向ける。
    /// native の DLL を読み込む前に呼ぶこと (静的に CRT を結んだ DLL は、読み込まれたときの Win32 の標準出力を使う)。</summary>
    static bool TryOpenProtocolStreams(out Stream input, out Stream output, out string why)
    {
        (input, output, why) = (null, null, null);
        var hOut = GetStdHandle(StdOutput);
        var hIn = GetStdHandle(StdInput);
        if (hOut is 0 or -1 || hIn is 0 or -1) { why = "no standard input/output handles"; return false; }

        // 1. MCP 専用の出力 = stdout の複製 (この後で fd 1 が元のハンドルを閉じても生きている)
        var proc = GetCurrentProcess();
        if (!DuplicateHandle(proc, hOut, proc, out var hProto, 0, false, DuplicateSameAccess))
        { why = $"DuplicateHandle failed ({Marshal.GetLastPInvokeError()})"; return false; }

        // 2. Win32 の標準出力 → stderr (無ければ NUL)
        var hErr = GetStdHandle(StdError);
        if (hErr is 0 or -1)
        {
            nulHandle = File.OpenHandle("NUL", FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
            hErr = nulHandle.DangerousGetHandle();
        }
        SetStdHandle(StdOutput, hErr);

        // 3. C ランタイムの fd 1 → fd 2 (fd 2 が開いていなければ NUL)
        try
        {
            if (_dup2(2, 1) != 0)
            {
                var fd = _open("NUL", 1 /* _O_WRONLY */);
                if (fd >= 0) _dup2(fd, 1);
            }
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }

        // 4. .NET の Console.Out と、Console へ書く Trace の聞き手 → stderr
        Console.SetOut(Console.Error);
        foreach (var l in Trace.Listeners.OfType<ConsoleTraceListener>().ToArray())
            Trace.Listeners.Remove(l);

        input = new FileStream(new SafeFileHandle(hIn, false), FileAccess.Read, 1);
        output = new FileStream(new SafeFileHandle(hProto, true), FileAccess.Write, 1);
        return true;
    }

    /// <summary>261211Cl 追加: 試験用の雑音。どれも stdout に出てはいけない</summary>
    static void EmitTestNoise()
    {
        Console.WriteLine("recipro-mcp-test-noise: managed Console.Out"); // 試験 (ReciPro.Tests) が探す文字列なので変えない
        using (var fs = new FileStream(new SafeFileHandle(GetStdHandle(StdOutput), false), FileAccess.Write, 1))
            fs.Write("recipro-mcp-test-noise: Win32 STD_OUTPUT_HANDLE\n"u8);
        try { puts("recipro-mcp-test-noise: CRT stdout"); fflush(0); }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
    }
    #endregion
}
