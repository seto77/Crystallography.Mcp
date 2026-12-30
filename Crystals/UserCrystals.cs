// 261218Cl 移動: ReciPro/Mcp/UserCrystals.cs から (本文は不変。名前空間を Crystallography.Mcp に、ReciPro に残る道具から使う型とメンバーを public に、アプリ固有の値を McpApplication に)
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Crystallography.Mcp;

/// <summary>261211Cl 追加 (機能 6 使い勝手): 利用者の結晶を接続をまたいで覚える。
/// import_input が読んだデータブロックの写し (&lt;id&gt;.cif) と要約 (&lt;id&gt;.json) を RECIPRO_MCP_HOME\crystals\ に残し、
/// 次の接続で知らない user: の ID が来たら、そこから同じ検査 (InputImport.ParseBlock) を通して読み直す。
/// 写しはこのコンピューターの中だけに置く (返す量は return_policy に従う)。forget_imported_crystal で消せる</summary>
public static class UserCrystals
{
    static string Dir => Path.Combine(ResultStore.Home, "crystals");
    static readonly Regex rxId = new(@"^user:([0-9a-f]{16})$", RegexOptions.CultureInvariant);
    static readonly Regex rxSha = new(@"^[0-9a-f]{64}$", RegexOptions.CultureInvariant);
    // static readonly object gate = new(); // 261220Cl 変更前: 同じプロセスの中だけ
    /// <summary>261220Cl 追加: 保存・読み直し・構造の書き出し・削除を、結晶 (ID) ごとに 1 つずつ行う (別の接続のプロセスとも)</summary>
    internal static T Locked<T>(string crystalId, Func<T> action) => ResultStore.Locked(Path.GetFullPath(Dir) + "|" + crystalId, action);
    /// <summary>このプロセスで、写しがあると分かっている ID (保存した・写しから読み直した)。別の接続が忘れたかを Get のたびに確かめる対象</summary>
    static readonly ConcurrentDictionary<string, byte> kept = new();

    static string Stem(Match m) => Path.Combine(Dir, m.Groups[1].Value);

    static string Str(JsonNode n) => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    /// <summary>import_input の後で呼ぶ。保存できなければ false (読み込みは失敗にしない。この接続では使える)。
    /// 写しが先・要約が後 (要約があれば写しもある)。要約を書けなかったら、今回書いた写しは消す</summary>
    // public static bool Save(ResolvedCrystal r, Crystal crystal, string block, int blockNumber) // 261218Cl 変更前
    internal static bool Save(ResolvedCrystal r, Crystal crystal, string block, int blockNumber) // 261218Cl 変更 (PDI 着手前、codex2 a5 §5)
    {
        if (rxId.Match(r.CrystalId) is not { Success: true } m) return false;
        var stem = Stem(m);
        try
        {
            const double deg = 180 / Math.PI;
            var (missing, total, aniso) = CrystalCatalog.AdpStats(crystal);
            var cif = Encoding.UTF8.GetBytes(block);
            var now = DateTime.UtcNow.ToString("O");
            // lock (gate) // 261220Cl 変更前
            if (!Locked(r.CrystalId, () => // 261220Cl 変更
            {
                Directory.CreateDirectory(Dir);
                var hadSummary = File.Exists(stem + ".json");
                string first = null;
                try { first = Str(JsonNode.Parse(File.ReadAllText(stem + ".json"))?["imported_utc"]); } catch (Exception) { } // 初めてなら無い
                var meta = new JsonObject
                {
                    ["schema_version"] = 1,
                    ["crystal_id"] = r.CrystalId,
                    ["file_sha256"] = r.SourceSha256, ["block_number"] = blockNumber,
                    ["block_sha256"] = Convert.ToHexStringLower(SHA256.HashData(cif)),
                    ["content_sha256"] = r.ContentSha256,
                    ["source"] = r.Source,
                    ["imported_utc"] = first ?? now, ["last_imported_utc"] = now,
                    ["name"] = r.Record.name?.Trim() is { Length: > 0 } n ? n : null,
                    ["formula"] = string.IsNullOrWhiteSpace(crystal.ChemicalFormulaSum) ? null : crystal.ChemicalFormulaSum,
                    ["space_group"] = CrystalCatalog.PlainHM(crystal.Symmetry.SpaceGroupHMStr),
                    ["space_group_number"] = crystal.Symmetry.SpaceGroupNumber,
                    ["cell_angstrom_degree"] = new JsonArray([.. new[] { crystal.A * 10, crystal.B * 10, crystal.C * 10, crystal.Alpha * deg, crystal.Beta * deg, crystal.Gamma * deg }.Select(x => (JsonNode)Math.Round(x, 8))]),
                    ["atom_sites"] = total,
                    ["adp"] = missing == total ? "none" : aniso ? "anisotropic" : "isotropic",
                };
                // 261220Ch: ResultStore と同じ排他作成・失敗時の後始末を使用。
                ResultStore.Replace(stem + ".cif", cif, retry: false);
                try { ResultStore.Replace(stem + ".json", Encoding.UTF8.GetBytes(meta.ToJsonString()), retry: false); }
                catch (Exception) { if (!hadSummary) try { File.Delete(stem + ".cif"); } catch (Exception) { } throw; }
                if (!File.Exists(stem + ".cif")) // 写しと要約の間に別の接続が forget した。要約だけを残さない
                {
                    try { File.Delete(stem + ".json"); } catch (Exception) { }
                    return false;
                }
                return true;
            })) return false;
            kept[r.CrystalId] = 0;
            return true;
        }
        catch (Exception e) { Console.Error.WriteLine($"{McpApplication.LogTag} could not keep the imported crystal ({e.GetType().Name})."); return false; }
    }

    /// <summary>このプロセスで知らない user: の ID を、残した写しから読み直す。写しが無い・壊れている・ID が合わないときは null。
    /// 登録する前に、要約の型・ID の作り方 (ファイルの SHA-256 とブロックの番号から)・写しの SHA-256 を確かめる</summary>
    // public static ResolvedCrystal Restore(string crystalId, string field = "/crystal_id") // 261218Cl 変更前
    // internal static ResolvedCrystal Restore(string crystalId, string field = "/crystal_id")
    internal static ResolvedCrystal Restore(string crystalId, string field = "/crystal_id", ResolvedCrystal cached = null) // 261220Ch
    {
        // ワーカーに直接渡した結晶と保存できなかった結晶は、このプロセスのものを使う。
        if (cached != null && !kept.ContainsKey(crystalId)) return cached;
        if (rxId.Match(crystalId) is not { Success: true } m) return null;
        var stem = Stem(m);
        JsonNode meta;
        byte[] cif;
        // lock (gate) // 261220Cl 変更前
        try { (meta, cif) = Locked(crystalId, () => (JsonNode.Parse(File.ReadAllText(stem + ".json")), File.ReadAllBytes(stem + ".cif"))); } // 261220Cl 変更
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { return null; }
        if (meta is not JsonObject o || !Valid(o))
        {
            Console.Error.WriteLine(McpApplication.LogTag + " a kept crystal has a broken record; it is ignored.");
            return null;
        }
        var fileSha = Str(o["file_sha256"]);
        var block = o["block_number"] is JsonValue bv && bv.TryGetValue<int>(out var b) && b >= 1 ? b : 0;
        if (Str(o["crystal_id"]) != crystalId || fileSha == null || !rxSha.IsMatch(fileSha) || block == 0
            || CrystalCatalog.UserId(fileSha, block) != crystalId
            || Str(o["block_sha256"]) != Convert.ToHexStringLower(SHA256.HashData(cif)))
        {
            Console.Error.WriteLine(McpApplication.LogTag + " a kept crystal does not match its record; it is ignored.");
            return null;
        }
        var notes = new List<McpNote>();
        Crystal2 c2;
        Crystal crystal;
        try { (c2, crystal) = InputImport.ParseBlock(Encoding.UTF8.GetString(cif), notes); }
        catch (McpToolException e) // この版の検査を通らない (版が上がって厳しくなった等)。ファイルの中身は文に出さない
        {
            // throw new McpToolException(new McpError("CRYSTAL_RESTORE_FAILED", $"The copy kept for '{crystalId}' cannot be read by this version of ReciPro ({e.Error.Code}).", field, // 261218Cl 変更前
            throw new McpToolException(new McpError("CRYSTAL_RESTORE_FAILED", $"The copy kept for '{crystalId}' cannot be read by this version of {McpApplication.Current.Title} ({e.Error.Code}).", field, // 261218Cl 変更 (PDI 着手前、codex2 a5 §5)
                Suggestion: "Call import_input with the file again.", Retryable: false));
        }
        if (!File.Exists(stem + ".json")) return null; // 読んでいる間に別の接続が forget した
        // var r = CrystalCatalog.RegisterUser(c2, crystal, Str(o["source"]), fileSha, block, notes); // 261212Ch 変更前
        var r = CrystalCatalog.RegisterUser(c2, crystal, Str(o["source"]), fileSha, block, notes, Encoding.UTF8.GetString(cif)); // 261212Ch
        kept[crystalId] = 0;
        return r;
    }

    /// <summary>要約の型 (読み直しと一覧で共通)。文字列の欄・数の欄・格子の 6 個の数。null を許す欄は null か正しい型</summary>
    static bool Valid(JsonObject o)
    {
        static bool str(JsonNode n, bool required = false) => n is null ? !required : n is JsonValue v && v.TryGetValue<string>(out _);
        static bool integer(JsonNode n) => n is null || (n is JsonValue v && v.TryGetValue<int>(out _));
        return str(o["crystal_id"], true) && rxId.IsMatch(Str(o["crystal_id"])!) && str(o["last_imported_utc"], true) && str(o["imported_utc"])
            && str(o["file_sha256"]) && str(o["block_sha256"]) && str(o["source"]) && str(o["name"]) && str(o["formula"]) && str(o["space_group"]) && str(o["adp"])
            && integer(o["block_number"]) && integer(o["space_group_number"]) && integer(o["atom_sites"])
            && (o["cell_angstrom_degree"] is null || (o["cell_angstrom_degree"] is JsonArray a && a.Count == 6 && a.All(x => x is JsonValue v && v.TryGetValue<double>(out _))));
    }

    /// <summary>残した結晶の要約 (新しく読んだ順)。型の合わない要約・写しの無い要約は飛ばす</summary>
    static List<JsonObject> Entries()
    {
        var list = new List<JsonObject>();
        // lock (gate) // 261220Cl 変更前: 要約は書き終えてから正式の名になるので、読むだけなら排他は要らない
        if (!Directory.Exists(Dir)) return list;
        foreach (var f in Directory.EnumerateFiles(Dir, "*.json"))
            try
            {
                if (JsonNode.Parse(File.ReadAllText(f)) is JsonObject o && Valid(o) && Path.GetFileNameWithoutExtension(f) == Str(o["crystal_id"])![5..]
                    && File.Exists(Path.ChangeExtension(f, ".cif")))
                    list.Add(o);
            }
            catch (Exception) { } // 読めない要約は飛ばす
        return [.. list.OrderByDescending(o => Str(o["last_imported_utc"]), StringComparer.Ordinal)];
    }

    public static readonly McpToolEntry ListTool = new(
        McpTools.MakeTool("list_imported_crystals", "List imported crystals",
            "List the crystals imported from the user's files with import_input, in this or earlier sessions (newest first). " +
            "Their crystal_ids work in every tool without importing the file again. What is returned for each follows the user's privacy setting: " +
            "the id, import time and counts only, or also the formula, space group and cell, or everything including the name and the file path.",
            """
            {
              "type": "object",
              "properties": {
                "limit": { "type": "integer", "minimum": 1, "maximum": 200, "default": 50, "description": "How many to list." }
              },
              "additionalProperties": false
            }
            """, readOnly: true, idempotent: true),
        (args, ct) => ValueTask.FromResult(List(args.Int("limit", 1, 200, 50))),
        ["limit"]);

    static ModelContextProtocol.Protocol.CallToolResult List(int limit)
    {
        var policy = ResultStore.ReturnPolicy;
        var all = Entries();
        var items = new JsonArray();
        var lines = new StringBuilder();
        foreach (var e in all.Take(limit))
        {
            var o = new JsonObject
            {
                ["crystal_id"] = e["crystal_id"]?.DeepClone(), ["imported_utc"] = e["imported_utc"]?.DeepClone(), ["last_imported_utc"] = e["last_imported_utc"]?.DeepClone(),
                ["atom_sites"] = e["atom_sites"]?.DeepClone(),
                ["adp"] = policy == "strict" ? (Str(e["adp"]) == "none" ? "none" : "present") : e["adp"]?.DeepClone(),
            };
            if (policy != "strict")
                foreach (var k in new[] { "formula", "space_group", "space_group_number", "cell_angstrom_degree" }) o[k] = e[k]?.DeepClone();
            if (policy == "all")
                foreach (var k in new[] { "name", "source" }) o[k] = e[k]?.DeepClone();
            items.Add(o);
            lines.Append($"\n- {Str(o["crystal_id"])}" + (policy == "strict" ? "" : $": {Str(o["formula"]) ?? "?"} ({Str(o["space_group"])})")
                + (policy == "all" && Str(o["name"]) is { } nm ? $", {nm}" : "") + $", imported {Str(o["last_imported_utc"])}");
        }
        var text = all.Count == 0 ? "No crystals have been imported from the user's files yet (import_input)."
            : $"{all.Count} imported crystal(s){(all.Count > limit ? $", the newest {limit} listed" : "")}:{lines}";
        return McpTools.Ok(new JsonObject { ["total"] = all.Count, ["disclosure"] = policy switch { "all" => "full", "strict" => "minimal", _ => "basic" }, ["crystals"] = items }, text);
    }

    public static readonly McpToolEntry ForgetTool = new(
        McpTools.MakeTool("forget_imported_crystal", "Forget an imported crystal",
            // "Delete the copy of an imported crystal that ReciPro keeps on this computer for later sessions, and stop accepting its crystal_id. " + // 261218Cl 変更前
            "Delete the copy of an imported crystal that this server keeps on this computer for later sessions, and stop accepting its crystal_id. " + // 261218Cl 変更 (PDI 着手前、codex2 a5 §5)
            "The structure files written by crystal_structure are deleted too, except those edited since. Results already computed from it (job folders, including the files written by show_result) are not deleted. Other sessions stop accepting the id at their next use. Use it when the user asks to remove a structure.",
            """
            {
              "type": "object",
              "properties": {
                "crystal_id": { "type": "string", "minLength": 21, "maxLength": 21, "description": "A user: id from import_input or list_imported_crystals." }
              },
              "required": ["crystal_id"],
              "additionalProperties": false
            }
            """, readOnly: false, idempotent: true, destructive: true), // 261220Cl 変更: destructive
        // (args, ct) => ValueTask.FromResult(Forget(args.String("crystal_id", 21, 21, required: true))), 変更前
        (args, ct) => ValueTask.FromResult(Forget(args.String("crystal_id", 21, 21, required: true), ct)), // 261220Ch
        ["crystal_id"]);

    // static ModelContextProtocol.Protocol.CallToolResult Forget(string crystalId) 変更前
    static ModelContextProtocol.Protocol.CallToolResult Forget(string crystalId, System.Threading.CancellationToken ct = default) // 261220Ch
    {
        ct.ThrowIfCancellationRequested(); // 261220Ch
        if (rxId.Match(crystalId) is not { Success: true } m)
            throw new McpToolException(new McpError("INVALID_ARGUMENT", "Only crystals imported from the user's files (user: ids) can be forgotten.", "/crystal_id",
                Expected: "user: followed by 16 hexadecimal digits"));
        var stem = Path.Combine(Dir, m.Groups[1].Value);
        // 261220Cl 変更 (codex2 a32 §2-4・a34 §B-6): crystal_structure が書いた構造のファイルも消す。書いたときから変わったもの (利用者が編集した) と、ほかのファイルは残す
        // var structure = StructureFolder(crystalId); // 261230Cl 変更前
        var structure = Path.Combine(ResultStore.Home, "structures", "user_" + crystalId["user:".Length..]); // 261230Cl 変更
        var left = new List<string>();
        // 261220Ch: 利用者独自の一時ファイル名を返さない。旧版の連番、新版の GUID は生成した書式だけを通す。
        int unverified = 0;
        const string suffix = @"(?:\.(?:[0-9]{1,10}|[a-f0-9]{32}))?\.partial\z";
        var existed = Locked(crystalId, () =>
        {
            ct.ThrowIfCancellationRequested(); // 261220Ch: ロック待ちの間の取り消し
            var any = File.Exists(stem + ".json") || File.Exists(stem + ".cif");
            if (any) File.Delete(stem + ".json"); // 要約を先に消す (写しだけ残っても一覧・読み直しの対象にならない)
            if (any) File.Delete(stem + ".cif");
            // 261220Ch: 写しや出所の情報が残ったときも名前を返す。
            if (Directory.Exists(Dir))
                foreach (var file in Directory.EnumerateFiles(Dir, m.Groups[1].Value + ".*.partial"))
                {
                    var name = Path.GetFileName(file);
                    if (Regex.IsMatch(name, @"\A" + m.Groups[1].Value + @"\.(?:json|cif)" + suffix)) left.Add(@"crystals\" + name);
                    else unverified++;
                }
            if (!Directory.Exists(structure)) return any;
            foreach (var name in StructureFiles)
            {
                var f = Path.Combine(structure, name);
                if (!File.Exists(f)) continue;
                try
                {
                    if (Str(Written(structure)?[name]) == Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(f)))) { File.Delete(f); any = true; }
                    else left.Add(name);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { left.Add(name); } // ほかのアプリが開いている
            }
            // 261220Ch: 旧版や中断時の一時ファイルは帰属を確認できないので名前を報告する。
            foreach (var file in Directory.EnumerateFiles(structure, "*.partial"))
            {
                var name = Path.GetFileName(file);
                if (Regex.IsMatch(name, @"\A(?:structure\.cif|atoms\.csv|written\.json)" + suffix)) left.Add(name);
                else unverified++;
            }
            if (left.Count == 0 && unverified == 0) File.Delete(Path.Combine(structure, WrittenFile));
            if (!Directory.EnumerateFileSystemEntries(structure).Any()) Directory.Delete(structure);
            return any;
        });
        kept.TryRemove(crystalId, out _);
        var known = CrystalCatalog.ForgetUser(crystalId);
        return McpTools.Ok(new JsonObject { ["crystal_id"] = crystalId, ["forgotten"] = existed || known, ["unverified_partial_count"] = unverified, ["files_left"] = new JsonArray([.. left.Select(x => (JsonNode)x)]) },
            (existed || known ? $"Forgot {crystalId}: the files kept for it were deleted and the id is no longer accepted. Results already computed from it were kept."
                : $"{crystalId} was not kept on this computer; nothing to forget.")
            + (unverified > 0 ? $" Unrecognized temporary files left on this computer: {unverified}." : "") // 261220Ch
            + (left.Count > 0 ? $" Files left (changed, in use or unverified temporary files): {string.Join(", ", left)}. Names without a folder are in structures\\{Path.GetFileName(structure)}." : ""));
    }

    #region crystal_structure が書いたファイル (261220Cl 追加)
    static readonly string[] StructureFiles = ["structure.cif", "atoms.csv"];
    /// <summary>書いたファイルの SHA-256 の記録 (消すときに、利用者が編集したかを見分ける)</summary>
    const string WrittenFile = "written.json";
    // internal static string StructureFolder(string crystalId) => Path.Combine(ResultStore.Home, "structures", "user_" + crystalId["user:".Length..]); // 261230Cl 変更前 (Forget に展開)
    static JsonObject Written(string folder)
    {
        try { return JsonNode.Parse(File.ReadAllText(Path.Combine(folder, WrittenFile))) as JsonObject; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { return null; }
    }
    /// <summary>書いたファイルを記録する (<see cref="Locked"/> の中で呼ぶ)</summary>
    internal static void RecordWritten(string folder, IEnumerable<McpArtifact> files)
    {
        var o = Written(folder) ?? [];
        foreach (var f in files) o[f.RelativePath] = f.Sha256;
        ResultStore.Replace(Path.Combine(folder, WrittenFile), Encoding.UTF8.GetBytes(o.ToJsonString()), retry: false);
    }
    #endregion
}
