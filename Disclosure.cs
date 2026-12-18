// 261218Cl 移動: ReciPro/Mcp/InputImport.cs の末尾 (開示の規則) から。共通の注記の符号はここ、アプリ固有の符号は McpApplication で足す
namespace Crystallography.Mcp;

/// <summary>261218Cl 追加: 利用者のデータ (由来 user) から得た結果の注記の開示の規則。return_policy (all・by_origin・strict) は ResultStore.ReturnPolicy</summary>
public static class Disclosure
{
    /// <summary>261211Cl 追加: by_origin でも文面をそのまま返してよい注記 (AI が渡した条件か、by_origin で返す量だけを書く)</summary>
    // static readonly HashSet<string> plainNoteCodes =
    //     ["DEFAULT_APPLIED", "ZONE_CONVERTED", "ARGUMENT_IGNORED", "ADP_MISSING", "ADP_PARTIAL", "CIF_BLOCK_CHOSEN", "CELL_ADJUSTED", "CIF_CHARGES_IGNORED", "CRYSTAL_NOT_KEPT"]; // 261218Cl 変更前
    // 261218Cl 変更 (codex2 査読 a5): ZONE_CONVERTED・ARGUMENT_IGNORED は ReciPro の SAED だけが出すので ReciProMcp へ (別のアプリが同じ名前を別の意味で使っても原文を開示しない)
    internal static readonly HashSet<string> plainNoteCodes =
        ["DEFAULT_APPLIED", "ADP_MISSING", "ADP_PARTIAL", "CIF_BLOCK_CHOSEN", "CELL_ADJUSTED", "CIF_CHARGES_IGNORED", "CRYSTAL_NOT_KEPT"]; // 261218Cl 変更: NO_SCHERZER_DEFOCUS (HRTEM) は ReciPro の ReciProMcp へ // 261211Cl CRYSTAL_NOT_KEPT (機能 6、定型の文) も。 CIF_CHARGES_IGNORED を足した (文はファイルの中身を含まない)。NO_SCHERZER_DEFOCUS (HRTEM、入力だけの文) も

    /// <summary>261211Cl 追加: by_origin で定型の文に替える注記 (席のラベル・計算で選んだ指数・基底の内訳などを書くもの)</summary>
    internal static readonly Dictionary<string, (string En, string Ja)> genericNotes = new() // 261218Cl 変更: internal (McpApplication.Initialize が重なりを調べる)
    {
        ["ADP_SYMMETRIZED"] = ("The anisotropic displacement parameters of some sites break the site symmetry in the file and were averaged over the site-symmetry operations.",
            "いくつかの席の異方性変位パラメータがファイルで席の対称性を破っているため、席の対称操作で平均しました。"),
    };

    /// <summary>私有の入力の注記。全部を返す設定でなければ、席の名前・計算で選んだ指数などを書く注記を定型の文に替える。strict では符号だけ。
    /// 261211Cl 変更 (codex2 査読 r_import): by_origin でも ADP_SYMMETRIZED (ラベル)・DISKS_OVERLAP (指数と間隔)・HOLZ_RING_UNDERCOVERED (内訳) が出ていた。
    /// 設定は呼ぶ側が応答ごとに 1 回読んで渡す。詳しい文は manifest.json (ローカル) に残る</summary>
    // internal static IEnumerable<McpNote> PrivateNotes(IEnumerable<McpNote> notes, string origin) => // 261211Cl 変更前 (3 行)
    //     origin == "user" && ResultStore.ReturnPolicy == "strict"
    //         ? notes.Select(n => new McpNote(n.Code, $"{n.Code} (details stay on this computer).", $"{n.Code} (詳細はこのコンピューターに残しています)。"))
    //         : notes;
    // 261218Cl 変更: アプリ固有の符号 (McpApplication.PlainNoteCodes・GenericNotes) も見る
    // 261218Cl 変更 (codex2 査読 a5): 全部を返すのは由来が public か設定が all のときだけ。未知の由来 (null・綴りの誤り・将来の "mixed" など) は閉じる側へ。
    //   旧: origin != "user" || policy == "all" ? notes  (今の由来は public・user の 2 つだけなので、挙動は変わらない)
    public static IEnumerable<McpNote> PrivateNotes(IEnumerable<McpNote> notes, string origin, string policy) =>
        origin == "public" || policy == "all" ? notes
        : notes.Select(n => policy == "strict" ? new McpNote(n.Code, n.Code)
            : plainNoteCodes.Contains(n.Code) || McpApplication.Current.PlainNoteCodes.Contains(n.Code) ? n
            : genericNotes.TryGetValue(n.Code, out var g) || McpApplication.Current.GenericNotes.TryGetValue(n.Code, out g) ? new McpNote(n.Code, g.En + " Details stay on this computer.", g.Ja + "詳細はこのコンピューターに残しています。")
            : new McpNote(n.Code, $"{n.Code} (details stay on this computer).", $"{n.Code} (詳細はこのコンピューターに残しています)。"));
}
