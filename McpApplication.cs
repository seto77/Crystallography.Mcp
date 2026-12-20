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

    /// <summary>261220Cl 追加: strict でも符号を返してよい、アプリ固有の注記 (共通の符号は Disclosure.strictNoteCodes)</summary>
    public IReadOnlyCollection<string> StrictNoteCodes { get; init; } = [];

    /// <summary>by_origin で定型の文に替える、アプリ固有の注記 (共通の符号は Disclosure)</summary>
    public IReadOnlyDictionary<string, (string En, string Ja)> GenericNotes { get; init; } = new Dictionary<string, (string En, string Ja)>();

    /// <summary>Initialize で写した道具の表 (tools/list)。後から元の配列を変えても、一覧と呼び出しが食い違わない</summary>
    internal IReadOnlyList<McpToolEntry> ToolList { get; private set; }

    /// <summary>道具の名前 → 道具 (tools/call)。Initialize で作る</summary>
    internal IReadOnlyDictionary<string, McpToolEntry> ToolsByName { get; private set; }

    static McpApplication current;

    /// <summary>初期化したアプリ。まだなら例外 (設定の前に道具や保存先を使わない)</summary>
    public static McpApplication Current => Volatile.Read(ref current) ?? throw new InvalidOperationException("The MCP application is not initialized (call McpApplication.Initialize first).");

    /// <summary>1 回だけ。2 回目は同じものなら何もしない、違えば例外 (途中で設定を差し替えない)。
    /// 公開する前に道具の表を写し、道具の名前の重なりと、開示の規則の重なり (共通とアプリ、原文と定型の文) を弾く。
    /// ⚠ 道具の static 初期化子から Current を読まない (表を作るのは Initialize の前。McpHost は stdout を守った後に表を作る)</summary>
    public static void Initialize(McpApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var cur = Volatile.Read(ref current);
        if (ReferenceEquals(cur, app)) return;
        var list = app.Tools.ToArray();
        var byName = new Dictionary<string, McpToolEntry>(StringComparer.Ordinal);
        foreach (var e in list)
            if (!byName.TryAdd(e.Tool.Name, e)) throw new InvalidOperationException($"The MCP tool '{e.Tool.Name}' is listed twice.");
        string[] overlap = [.. app.PlainNoteCodes.Where(c => app.GenericNotes.ContainsKey(c) || Disclosure.plainNoteCodes.Contains(c) || Disclosure.genericNotes.ContainsKey(c))
            .Concat(app.GenericNotes.Keys.Where(c => Disclosure.plainNoteCodes.Contains(c) || Disclosure.genericNotes.ContainsKey(c))).Distinct()];
        if (overlap.Length > 0) throw new InvalidOperationException($"The note codes {string.Join(", ", overlap)} have more than one disclosure rule.");
        if (cur != null) throw new InvalidOperationException("The MCP application is already initialized.");
        (app.ToolList, app.ToolsByName) = (list, byName);
        var old = Interlocked.CompareExchange(ref current, app, null);
        if (old != null && !ReferenceEquals(old, app)) throw new InvalidOperationException("The MCP application is already initialized.");
    }

    /// <summary>stderr のログの接頭辞 (例 [recipro-mcp])。初期化の前は [mcp]</summary>
    internal static string LogTag => Volatile.Read(ref current) is { } a ? $"[{a.Name}-mcp]" : "[mcp]";
}

/// <summary>261218Cl 追加: 登録ウィンドウ (Claude Desktop/Code・ChatGPT/Codex・Antigravity の設定ファイルへの登録) の設定。MCP の道具の表は作らない。
/// Name = 登録の名前 (mcp_servers の鍵)、Title = 表示名、ExeFileName = 登録する exe の名前、RequiredFiles = exe の隣に要る同梱のファイル、
/// IsPortable = ポータブル版か (移動したら登録を更新する案内)、HelpUrl = 説明のページ</summary>
public sealed record McpRegistration(string Name, string Title, string ExeFileName, string[] RequiredFiles, bool IsPortable = false, string HelpUrl = null)
{
    /// <summary>試験で設定ファイルの探し場所を替える環境変数 (実際の利用者の設定を探さない)。既定は NAME_MCP_SETUP_HOME (ReciPro は RECIPRO_MCP_SETUP_HOME)</summary>
    public string SetupHomeEnvironmentVariable { get; init; } = Name.ToUpperInvariant() + "_MCP_SETUP_HOME";

    /// <summary>261220Cl 追加: 保存したマクロのうち AI に見せる候補 (「# mcp:」の行があるもの) を読む関数。null なら、登録の窓に「マクロ」のボタンを出さない</summary>
    public Func<List<McpMacro>> Macros { get; init; }
    /// <summary>261220Cl 追加: 許可の記録 (<see cref="MacroApprovals"/>) のファイル</summary>
    public string MacroApprovalFile { get; init; }
}
