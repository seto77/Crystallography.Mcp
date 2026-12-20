using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Crystallography.Mcp;

/// <summary>261220Cl 追加: アプリに保存したマクロのうち、先頭に「# mcp:」の行があるもの (AI に見せる候補)。Error が null でないものは許可できない</summary>
public sealed record McpMacro(string Name, string Body, MacroHeader Header, string Error)
{
    /// <summary>本文の SHA-256。許可はこの値に付くので、本文 (説明・引数の宣言も) を変えると許可は失われる</summary>
    public string Sha256 { get; } = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Body)));

    /// <summary>261220Cl 追加: AI が名前で指定できる長さ (道具の引数の上限)</summary>
    public const int MaxNameLength = 200;

    /// <summary>候補だけを、保存した順に。同じ名前が 2 つ以上あるものは、どれを指すか決まらないので誤りにする</summary>
    public static List<McpMacro> Candidates(IEnumerable<KeyValuePair<string, string>> macros)
    {
        var all = macros.ToList();
        return [.. all.Select(m => (m.Key, m.Value, Header: MacroHeader.Parse(m.Value))).Where(m => m.Header.Description != null || m.Header.Error != null)
            .Select(m => new McpMacro(m.Key, m.Value, m.Header, m.Header.Error ?? (all.Count(x => x.Key == m.Key) > 1 ? "Another macro has the same name."
                : m.Key.Length is 0 or > MaxNameLength ? $"The name must have 1 to {MaxNameLength} characters." : null)))]; // 261220Cl 追加: 名前の長さ
    }
}

/// <summary>261220Cl 追加: 利用者が登録の窓で与えた、マクロを AI から実行する許可 (保存先の macros.json)。全体のスイッチ (既定は切) と、許可したマクロの名前と本文の SHA-256。
/// MCP の道具からは変えられない。読めない・壊れているときは、何も許可していないものとして扱う</summary>
public sealed class MacroApprovals
{
    public bool Enabled { get; private init; }
    readonly HashSet<(string Name, string Sha256)> allowed = [];

    /// <param name="toChange">true なら、ファイルがあるのに読めない・壊れているときは例外 (書き直すと、読めなかった許可と全体のスイッチが消えるので)</param>
    public static MacroApprovals Load(string path, bool toChange = false)
    {
        try
        {
            // if (!File.Exists(path)) return new(); // 261220Ch: アクセス拒否と未作成を区別
            var o = JsonNode.Parse(File.ReadAllText(path)).AsObject();
            var r = new MacroApprovals { Enabled = (bool)o["enabled"] };
            foreach (var m in o["macros"].AsArray()) r.allowed.Add(((string)m["name"], (string)m["sha256"]));
            return r;
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return new(); } // 261220Ch
        catch (Exception e) when (toChange && e is not (IOException or UnauthorizedAccessException)) { throw new InvalidDataException("macros.json is broken.", e); }
        catch (Exception e) when (!toChange)
        {
            Console.Error.WriteLine($"{McpApplication.LogTag} macros.json could not be read ({e.GetType().Name}); no macro is allowed.");
            return new();
        }
    }

    /// <summary>この名前と本文に許可が付いているか (全体のスイッチは見ない。窓の表示用)</summary>
    public bool Contains(string name, string sha256) => allowed.Contains((name, sha256));

    /// <summary>AI から実行してよいか</summary>
    public bool Allows(McpMacro m) => Enabled && m.Error == null && Contains(m.Name, m.Sha256);

    /// <summary>挙げたものだけを変えて書き、書いた後の記録を返す。ほかの窓 (別の ReciPro など) が変えた分は、そのとき読み直した最新の記録のまま残す
    /// (開いたままの窓が、よそで取り消された許可を書き戻さない)。許可すると、同じ名前の前の本文への許可は消える。読めない・書けないときは例外</summary>
    /// <param name="enabled">全体のスイッチ。null なら変えない</param>
    public static MacroApprovals Change(string path, bool? enabled, params IEnumerable<(McpMacro Macro, bool Allow)> changes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        return ResultStore.Locked(Path.GetFullPath(path), () =>
        {
            var now = Load(path, toChange: true);
            var r = new MacroApprovals { Enabled = enabled ?? now.Enabled };
            r.allowed.UnionWith(now.allowed);
            foreach (var (m, allow) in changes)
            {
                r.allowed.RemoveWhere(x => x.Name == m.Name);
                if (allow) r.allowed.Add((m.Name, m.Sha256));
            }
            ResultStore.Replace(path, Encoding.UTF8.GetBytes(new JsonObject
            {
                ["enabled"] = r.Enabled,
                ["macros"] = new JsonArray([.. r.allowed.OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => (JsonNode)new JsonObject { ["name"] = x.Name, ["sha256"] = x.Sha256 })]),
            }.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })));
            return r;
        });
    }
}
