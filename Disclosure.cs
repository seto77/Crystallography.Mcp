// 261218Cl 移動: ReciPro/Mcp/InputImport.cs の末尾 (開示の規則) から。共通の注記の符号はここ、アプリ固有の符号は McpApplication で足す
namespace Crystallography.Mcp;

/// <summary>261218Cl 追加: 利用者のデータ (由来 user) から得た結果の注記の開示の規則。return_policy (all・by_origin・strict) は ResultStore.ReturnPolicy</summary>
public static class Disclosure
{
    /// <summary>261220Cl 追加: 利用者の結晶の結果を全部は返さないときに添える案内。試用で、AI が設定の場所を探して利用者のファイルを検索したので、誰がどこで変えるかを書く</summary>
    public static string SettingHint =>
        $" This is the user's privacy setting: only the user can change it (return_policy in {ResultStore.HomeLabel}\\settings.json, \"all\" returns everything; explained in the {McpApplication.Current.Name} manual). Do not look for the file or change it yourself.";

    /// <summary>261211Cl 追加: by_origin でも文面をそのまま返してよい注記 (AI が渡した条件か、by_origin で返す量だけを書く)</summary>
    // static readonly HashSet<string> plainNoteCodes =
    //     ["DEFAULT_APPLIED", "ZONE_CONVERTED", "ARGUMENT_IGNORED", "ADP_MISSING", "ADP_PARTIAL", "CIF_BLOCK_CHOSEN", "CELL_ADJUSTED", "CIF_CHARGES_IGNORED", "CRYSTAL_NOT_KEPT"]; // 261218Cl 変更前
    // 261218Cl 変更 (codex2 査読 a5): ZONE_CONVERTED・ARGUMENT_IGNORED は ReciPro の SAED だけが出すので ReciProMcp へ (別のアプリが同じ名前を別の意味で使っても原文を開示しない)
    internal static readonly HashSet<string> plainNoteCodes =
        ["DEFAULT_APPLIED", "ADP_MISSING", "ADP_PARTIAL", "CIF_BLOCK_CHOSEN", "CELL_ADJUSTED", "CIF_CHARGES_IGNORED", "CRYSTAL_NOT_KEPT",
            "CIF_SYMMETRY_UNCONFIRMED", "CIF_OCCUPANCY_UNKNOWN"]; // 261231Cl 追加 (2 つ、作者の決定): 個数だけを書く // 261218Cl 変更: NO_SCHERZER_DEFOCUS (HRTEM) は ReciPro の ReciProMcp へ // 261211Cl CRYSTAL_NOT_KEPT (機能 6、定型の文) も。 CIF_CHARGES_IGNORED を足した (文はファイルの中身を含まない)。NO_SCHERZER_DEFOCUS (HRTEM、入力だけの文) も

    /// <summary>261220Cl 追加 (codex2 a43 #6): strict でも符号を返してよい注記 (AI が渡した条件と、ファイルの中身に関わらない事実だけから決まるもの)。
    /// ほかの注記は、出るかどうかが結晶の性質 (原子変位の有無・対称性など) や計算の結果を表すので、まとめて NOTES_WITHHELD 1 つにする</summary>
    internal static readonly HashSet<string> strictNoteCodes = ["CRYSTAL_NOT_KEPT"]; // 261220Cl 変更 (codex2 a46 #6): DEFAULT_APPLIED は、STEM では選ばれた計算方法で出方が変わる

    /// <summary>261211Cl 追加: by_origin で定型の文に替える注記 (席のラベル・計算で選んだ指数・基底の内訳などを書くもの)</summary>
    internal static readonly Dictionary<string, (string En, string Ja)> genericNotes = new() // 261218Cl 変更: internal (McpApplication.Initialize が重なりを調べる)
    {
        ["ADP_SYMMETRIZED"] = ("The anisotropic displacement parameters of some sites break the site symmetry in the file and were averaged over the site-symmetry operations.",
            "一部の原子サイトの異方性原子変位パラメータがサイト対称性を満たしていないため、サイト対称性に従って各成分を平均しました。"),
        ["SITES_OVERLAP"] = ("In the imported structure, some atoms lie within 0.5 Å of each other although their occupancies add up to more than 1, which cannot occur in a real crystal. The scattering from these positions is too strong in every calculation.", // 261225Cl 追加 (席の名前は書かない)
            "読み込んだ結晶構造では、0.5 Å 以内に重なる原子の占有率の和が 1 を超える席があります。実際の結晶にはありえない配置です。どの計算でも、この位置の散乱が強くなりすぎます。"),
    };

    /// <summary>私有の入力の注記。全部を返す設定でなければ、席の名前・計算で選んだ指数などを書く注記を定型の文に替える。strict では、返してよいもの (strictNoteCodes) の符号だけを返し、ほかは NOTES_WITHHELD 1 つにまとめる (261230Cl 訂正)。
    /// 261211Cl 変更 (codex2 査読 r_import): by_origin でも ADP_SYMMETRIZED (ラベル)・DISKS_OVERLAP (指数と間隔)・HOLZ_RING_UNDERCOVERED (内訳) が出ていた。
    /// 設定は呼ぶ側が応答ごとに 1 回読んで渡す。詳しい文は manifest.json (ローカル) に残る</summary>
    // internal static IEnumerable<McpNote> PrivateNotes(IEnumerable<McpNote> notes, string origin) => // 261211Cl 変更前 (3 行)
    //     origin == "user" && ResultStore.ReturnPolicy == "strict"
    //         ? notes.Select(n => new McpNote(n.Code, $"{n.Code} (details stay on this computer).", $"{n.Code} (詳細はこのコンピューターに残しています)。"))
    //         : notes;
    // 261218Cl 変更: アプリ固有の符号 (McpApplication.PlainNoteCodes・GenericNotes) も見る
    // 261218Cl 変更 (codex2 査読 a5): 全部を返すのは由来が public か設定が all のときだけ。未知の由来 (null・綴りの誤り・将来の "mixed" など) は閉じる側へ。
    //   旧: origin != "user" || policy == "all" ? notes  (今の由来は public・user の 2 つだけなので、挙動は変わらない)
    // 261220Cl 変更 (codex2 a43 #6): strict の分を分けた (旧: 下の Select の最初の行が policy == "strict" ? new McpNote(n.Code, n.Code) で、符号を全部返していた)
    public static IEnumerable<McpNote> PrivateNotes(IEnumerable<McpNote> notes, string origin, string policy)
    {
        if (origin == "public" || policy == "all") return notes;
        if (policy != "strict") return byOrigin(notes);
        bool open(McpNote n) => strictNoteCodes.Contains(n.Code) || McpApplication.Current.StrictNoteCodes.Contains(n.Code);
        var all = notes.ToList();
        var shown = all.Where(open).Select(n => new McpNote(n.Code, n.Code));
        return all.All(open) ? shown : shown.Append(new McpNote("NOTES_WITHHELD", "Further notes about the crystal or the result were withheld by the user's privacy setting (strict); they stay on this computer.",
            "プライバシーの設定 (strict) により、結晶または結果に関するほかの注記は返していません。内容はこの PC に保存されています。"));
    }

    static IEnumerable<McpNote> byOrigin(IEnumerable<McpNote> notes) =>
        notes.Select(n => plainNoteCodes.Contains(n.Code) || McpApplication.Current.PlainNoteCodes.Contains(n.Code) ? n
            : genericNotes.TryGetValue(n.Code, out var g) || McpApplication.Current.GenericNotes.TryGetValue(n.Code, out g) ? new McpNote(n.Code, g.En + " Details stay on this computer.", g.Ja + "詳細はこの PC に保存されています。")
            : new McpNote(n.Code, $"{n.Code} (details stay on this computer).", $"{n.Code} (詳細はこの PC に保存されています)。"));
}
