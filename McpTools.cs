// 261218Cl 移動: ReciPro/Mcp/McpToolCatalog.cs (共通の型と呼び出し。道具の表と説明文は ReciPro の ReciProMcp.cs に残した) から (本文は不変。名前空間を Crystallography.Mcp に、ReciPro に残る道具から使う型とメンバーを public に、アプリ固有の値を McpApplication に)
using ModelContextProtocol.Protocol;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Crystallography.Mcp;

/// <summary>261211Cl 追加: 利用者が直せる入力・計算のエラー。MCP の isError:true と {error:{code,message,field,expected,suggestion,retryable}} で返す。
/// field は JSON Pointer (例 "/zone")</summary>
public sealed record McpError(string Code, string Message, string Field = null, string Expected = null, string Suggestion = null, bool Retryable = false);

/// <summary>261211Cl 追加: 道具の中で投げると <see cref="McpError"/> の結果になる</summary>
public sealed class McpToolException(McpError error) : Exception(error.Message)
{
    public McpError Error { get; } = error;
}

/// <summary>261211Cl 追加: 補った条件・選んだ出典など、利用者に伝える定型の文 (作者の決定 12-11 §9.8 の 4)。
/// 中身の数値・像を含まないので、由来が user の結果でも返してよい</summary>
public sealed record McpNote(string Code, string Message, string MessageJa = null, string Field = null)
{
    public JsonObject ToJson()
    {
        var o = new JsonObject { ["code"] = Code, ["message"] = Message };
        if (MessageJa != null) o["message_ja"] = MessageJa;
        if (Field != null) o["field"] = Field;
        return o;
    }
}

/// <summary>261211Cl 追加: 道具の 1 項目 (名前・説明・入力の Schema・実行先)</summary>
public sealed record McpToolEntry(Tool Tool, Func<McpArgs, CancellationToken, ValueTask<CallToolResult>> Run, string[] Allowed);

/// <summary>261211Cl 追加: MCP の道具の呼び出し (手書きの表。属性走査は使わない)。tools/list と tools/call は同じ表 (<see cref="McpApplication.Tools"/>) を引く。
/// 261218Cl 変更: 旧 ReciPro の McpToolCatalog から、道具の表と説明文 (ReciPro に残る ReciProMcp) を除いた共通の部分</summary>
public static class McpTools
{
    /// <summary>261218Cl 変更: 表はアプリの設定から (旧 static readonly の byName)</summary>
    static IReadOnlyDictionary<string, McpToolEntry> byName => McpApplication.Current.ToolsByName;

    public static IList<Tool> Tools => [.. McpApplication.Current.ToolList.Select(e => e.Tool)];

    /// <summary>261211Cl 追加: Schema の JSON 文字列から道具を作る。入力は additionalProperties:false (未知の引数は拒む)</summary>
    // public static Tool MakeTool(string name, string title, string description, string inputSchemaJson, bool readOnly, bool idempotent) => new() // 261220Cl 変更前
    /// <remarks>261220Cl 変更: destructive (消す・書き換えることがある)・openWorld (このコンピューターの外や、決まっていない相手に及ぶことがある) を足した。既定は従来どおり false (利用者のマクロの実行だけが true)</remarks>
    public static Tool MakeTool(string name, string title, string description, string inputSchemaJson, bool readOnly, bool idempotent, bool destructive = false, bool openWorld = false) => new()
    {
        Name = name,
        Title = title,
        Description = description,
        InputSchema = JsonDocument.Parse(inputSchemaJson).RootElement.Clone(),
        Annotations = new ToolAnnotations { Title = title, ReadOnlyHint = readOnly, DestructiveHint = destructive, IdempotentHint = idempotent, OpenWorldHint = openWorld }, // 261220Cl 変更: 旧 DestructiveHint・OpenWorldHint はいつも false
    };

    public static async ValueTask<CallToolResult> CallAsync(CallToolRequestParams p, CancellationToken ct)
    {
        if (p?.Name == null || !byName.TryGetValue(p.Name, out var entry))
            // return Error(new McpError("UNKNOWN_TOOL", $"Unknown tool '{Short(p?.Name)}'.", Suggestion: $"Use one of: {string.Join(", ", byName.Keys)}.")); 変更前
            throw new ModelContextProtocol.McpProtocolException($"Unknown tool '{Short(p?.Name)}'.", ModelContextProtocol.McpErrorCode.InvalidParams); // 261220Ch
        try
        {
            var args = new McpArgs(p.Arguments, entry.Allowed);
            return await entry.Run(args, ct).ConfigureAwait(false);
        }
        catch (McpToolException e) { return Error(e.Error); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception e)
        {
            // 予期しない例外: 型名と短い文だけ返す (スタックやパスは stderr へ)
            // Console.Error.WriteLine($"{McpApplication.LogTag} {p.Name}: {e}"); // 261220Cl 変更前: 例外の文には、利用者の結晶の中身やファイルの場所が入りうる (ログは AI アシスタントの側に残る)
            Console.Error.WriteLine($"{McpApplication.LogTag} {p.Name}: {e.GetType().Name}\n{e.StackTrace}"); // 261220Cl 変更
            // return Error(new McpError("INTERNAL_ERROR", $"{e.GetType().Name}: {e.Message}", Retryable: false)); // 261211Cl 変更前 (codex 査読 r_usability: ファイルの例外の文はパスを含む)
            // return Error(new McpError("INTERNAL_ERROR", e is System.IO.IOException or UnauthorizedAccessException ? $"{e.GetType().Name} (a file could not be read or written; details are in the server log)." : $"{e.GetType().Name}: {e.Message}", Retryable: false)); // 261211Cl 変更 // 261220Cl 変更前: 例外の文には利用者の結晶の中身が入りうる
            return Error(new McpError("INTERNAL_ERROR", $"{e.GetType().Name}{(e is System.IO.IOException or UnauthorizedAccessException ? " (a file could not be read or written)" : "")}; details are in the server log on this computer.", Retryable: false)); // 261220Cl 変更 (codex2 a32 §2-5)
        }
    }

    /// <summary>261211Cl 追加: 成功の結果。structured は structuredContent、text は短い文 (notes の文を後ろに付ける)。
    /// 261220Cl 変更: Claude Code などは structuredContent があると text を AI に渡さない (試用で、要約しか返らない理由と次にすることが伝わらなかった)。text は message として構造化の応答にも入れる。
    /// 同じ内容が構造化の応答に既にあるとき (表の写しなど) だけ message = false</summary>
    // public static CallToolResult Ok(JsonObject structured, string text, IEnumerable<McpNote> notes = null, IEnumerable<ContentBlock> extra = null) // 261220Cl 変更前
    public static CallToolResult Ok(JsonObject structured, string text, IEnumerable<McpNote> notes = null, IEnumerable<ContentBlock> extra = null, bool message = true)
    {
        if (message) structured["message"] = text; // 261220Cl 追加
        var noteList = notes?.ToList() ?? [];
        if (noteList.Count > 0)
        {
            structured["notes"] = new JsonArray([.. noteList.Select(n => (JsonNode)n.ToJson())]);
            text += "\nNotes for the user:\n" + string.Join("\n", noteList.Select(n => "- " + n.Message));
        }
        var content = new List<ContentBlock> { new TextContentBlock { Text = text } };
        if (extra != null) content.AddRange(extra);
        return new CallToolResult { Content = content, StructuredContent = JsonSerializer.SerializeToElement(structured), IsError = false };
    }

    /// <summary>261220Cl 追加: 誤りの文に写す、受け取った名前 (長いものは切る)</summary>
    public static string Short(string s) => s?.Length > 80 ? s[..80] + "..." : s;

    public static CallToolResult Error(McpError e)
    {
        var err = new JsonObject { ["code"] = e.Code, ["message"] = e.Message, ["retryable"] = e.Retryable };
        if (e.Field != null) err["field"] = e.Field;
        if (e.Expected != null) err["expected"] = e.Expected;
        if (e.Suggestion != null) err["suggestion"] = e.Suggestion;
        // var text = $"{e.Code}: {e.Message}" + (e.Suggestion != null ? " " + e.Suggestion : ""); // 261220Cl 変更前
        var text = $"{e.Code}: {e.Message}" + (e.Field != null ? $" Argument: {e.Field}." : "") + (e.Expected != null ? $" Expected: {e.Expected}." : "") + (e.Suggestion != null ? " " + e.Suggestion : ""); // 261220Cl 変更 (codex2 a32 §3-1): 文だけを読むクライアントにも、直し方が伝わるように
        return new CallToolResult
        {
            Content = [new TextContentBlock { Text = text }],
            StructuredContent = JsonSerializer.SerializeToElement(new JsonObject { ["error"] = err }),
            IsError = true,
        };
    }
}

/// <summary>261211Cl 追加: 道具の引数。未知の名前を拒み、型・範囲を検査する (クライアントが Schema を守るとは限らないので、サーバーでも確かめる)</summary>
public sealed class McpArgs
{
    readonly IDictionary<string, JsonElement> a;

    public McpArgs(IDictionary<string, JsonElement> args, string[] allowed)
    {
        a = args ?? new Dictionary<string, JsonElement>();
        foreach (var key in a.Keys)
            if (!allowed.Contains(key))
                throw new McpToolException(new McpError("UNKNOWN_ARGUMENT", $"Unknown argument '{McpTools.Short(key)}'.", "/" + McpTools.Short(key),
                    Expected: "one of: " + string.Join(", ", allowed)));
    }

    /// <summary>受け取った引数の写し (manifest の requested に残す)</summary>
    public JsonObject ToJson() => new([.. a.Select(kv => KeyValuePair.Create(kv.Key, JsonNode.Parse(kv.Value.GetRawText())))]);

    public bool Has(string name) => a.TryGetValue(name, out var v) && v.ValueKind != JsonValueKind.Null;

    public JsonElement Raw(string name) => a[name];

    static McpToolException Bad(string name, string expected, string message = null) =>
        new(new McpError("INVALID_ARGUMENT", message ?? $"Argument '{name}' is invalid.", "/" + name, Expected: expected));

    public string String(string name, int minLength, int maxLength, string def = null, bool required = false)
    {
        if (!Has(name))
            return required ? throw new McpToolException(new McpError("MISSING_ARGUMENT", $"Argument '{name}' is required.", "/" + name)) : def;
        var v = a[name];
        if (v.ValueKind != JsonValueKind.String) throw Bad(name, "string");
        var s = v.GetString();
        if (s.Length < minLength || s.Length > maxLength) throw Bad(name, $"string of length {minLength}..{maxLength}");
        return s;
    }

    public int Int(string name, int min, int max, int def)
    {
        if (!Has(name)) return def;
        var v = a[name];
        if (v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out var i)) throw Bad(name, "integer");
        if (i < min || i > max) throw Bad(name, $"integer in {min}..{max}");
        return i;
    }

    /// <summary>有限の数。minExclusive なら min を含まない</summary>
    public double Number(string name, double min, double max, double def, bool minExclusive = false) =>
        Has(name) ? NumberOf(a[name], name, min, max, minExclusive) : def;

    // public static double NumberOf(JsonElement v, string pointerName, double min, double max, bool minExclusive = false) // 261220Cl 変更前
    /// <param name="expected">261220Cl 追加: 数でないときの案内。数のほかの形も受ける引数で使う</param>
    public static double NumberOf(JsonElement v, string pointerName, double min, double max, bool minExclusive = false, string expected = "finite number")
    {
        if (v.ValueKind != JsonValueKind.Number || !v.TryGetDouble(out var d) || !double.IsFinite(d)) throw Bad(pointerName, expected);
        if ((minExclusive ? d <= min : d < min) || d > max) throw Bad(pointerName, $"number in {(minExclusive ? "(" : "[")}{min}, {max}]");
        return d;
    }

    /// <summary>整数の配列 (長さは lengths のどれか、各値は min..max)</summary>
    public int[] IntArray(string name, int[] lengths, int min, int max, int[] def = null)
    {
        if (!Has(name)) return def;
        var v = a[name];
        var expected = $"array of {string.Join(" or ", lengths)} integers in {min}..{max}";
        // if (v.ValueKind != JsonValueKind.Array) throw Bad(name, expected); // 261220Cl 変更前 (3 行): 長い配列も全部読んでから断っていた
        // var arr = v.EnumerateArray().ToArray();
        // if (!lengths.Contains(arr.Length)) throw Bad(name, expected);
        if (v.ValueKind != JsonValueKind.Array || !lengths.Contains(v.GetArrayLength())) throw Bad(name, expected); // 261220Cl 変更
        var arr = v.EnumerateArray().ToArray();
        var r = new int[arr.Length];
        for (int i = 0; i < arr.Length; i++)
        {
            if (arr[i].ValueKind != JsonValueKind.Number || !arr[i].TryGetInt32(out r[i]) || r[i] < min || r[i] > max)
                throw Bad($"{name}/{i}", expected);
        }
        return r;
    }
}
