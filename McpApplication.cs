// 261218Cl 追加: 姉妹アプリが MCP サーバーを共有するための、アプリ固有の値 (設計 .project-guidance/ReciPro/リポとフォルダの構造_MCP共有_261218.md)
using System.Reflection;

namespace Crystallography.Mcp;

/// <summary>261218Cl 追加: MCP サーバーを動かすアプリの設定。継承ではなく値と道具の表で渡す。1 つのプロセスで 1 つ (サーバーとワーカーが同じものを作る)。
/// Name = サーバーの名前 (登録の名前、ログの接頭辞、manifest の software の版の鍵)、Title = 表示名、Version = 版の文字列、
/// ApplicationAssembly = アプリの DLL (manifest の software.app)、ServerInstructions = AI への説明、Tools = 道具の表</summary>
public sealed record McpApplication(string Name, string Title, string Version, Assembly ApplicationAssembly, string ServerInstructions, IReadOnlyList<McpToolEntry> Tools)
{
    /// <summary>保存先を替える環境変数 (試験が空の一時領域を使う)。既定は NAME_MCP_HOME</summary>
    public string HomeEnvironmentVariable { get; init; } = Name.ToUpperInvariant() + "_MCP_HOME";

    /// <summary>保存先の既定 (%LOCALAPPDATA%\&lt;Title&gt;\Mcp)</summary>
    public string DefaultHome { get; init; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Title, "Mcp");

    /// <summary>同梱の AMCSD (resolve_crystal・search_crystals)。既定は exe の隣</summary>
    public string DatabasePath { get; init; } = Path.Combine(AppContext.BaseDirectory, "AMCSD.cdb4");

    /// <summary>by_origin でも文面をそのまま返してよい、アプリ固有の注記の符号 (共通の符号は Disclosure)</summary>
    public IReadOnlyCollection<string> PlainNoteCodes { get; init; } = [];

    /// <summary>by_origin で定型の文に替える、アプリ固有の注記 (共通の符号は Disclosure)</summary>
    public IReadOnlyDictionary<string, (string En, string Ja)> GenericNotes { get; init; } = new Dictionary<string, (string En, string Ja)>();

    /// <summary>道具の名前 → 道具 (tools/call)</summary>
    internal Dictionary<string, McpToolEntry> ToolsByName => toolsByName ??= Tools.ToDictionary(e => e.Tool.Name);
    Dictionary<string, McpToolEntry> toolsByName;

    static McpApplication current;

    /// <summary>初期化したアプリ。まだなら例外 (設定の前に道具や保存先を使わない)</summary>
    public static McpApplication Current => Volatile.Read(ref current) ?? throw new InvalidOperationException("The MCP application is not initialized (call McpApplication.Initialize first).");

    /// <summary>1 回だけ。2 回目は同じものなら何もしない、違えば例外 (途中で設定を差し替えない)</summary>
    public static void Initialize(McpApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var old = Interlocked.CompareExchange(ref current, app, null);
        if (old != null && !ReferenceEquals(old, app)) throw new InvalidOperationException("The MCP application is already initialized.");
    }

    /// <summary>stderr のログの接頭辞 (例 [recipro-mcp])。初期化の前は [mcp]</summary>
    internal static string LogTag => Volatile.Read(ref current) is { } a ? $"[{a.Name}-mcp]" : "[mcp]";
}

/// <summary>261218Cl 追加: 登録の窓 (Claude・Codex の設定ファイルへの登録) の設定。MCP の道具の表は作らない。
/// Name = 登録の名前 (mcp_servers の鍵)、Title = 表示名、ExeFileName = 登録する exe の名前、RequiredFiles = exe の隣に要る同梱のファイル、
/// IsPortable = ポータブル版か (移動したら登録を更新する案内)、HelpUrl = 説明のページ</summary>
public sealed record McpRegistration(string Name, string Title, string ExeFileName, string[] RequiredFiles, bool IsPortable = false, string HelpUrl = null);
