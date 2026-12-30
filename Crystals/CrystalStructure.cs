// 261218Cl 移動: ReciPro/Mcp/CrystalStructure.cs から (本文は不変。名前空間を Crystallography.Mcp に、ReciPro に残る道具から使う型とメンバーを public に、アプリ固有の値を McpApplication に)
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Crystallography.Mcp;

/// <summary>261211Cl 追加: crystal_structure (単位胞・空間群・原子の表・CIF)。計算は軽いので仕事にせず、その場で返す。
/// CIF と原子の表 (CSV) は結晶の内容のハッシュごとのフォルダ (RECIPRO_MCP_HOME\structures\&lt;sha16&gt;。利用者の結晶は crystal_id ごとの user_&lt;id&gt;) に保存する (261230Cl 訂正)</summary>
public static class CrystalStructure
{
    public static readonly McpToolEntry CrystalStructureTool = new(
        McpTools.MakeTool("crystal_structure", "Crystal structure",
            "Describe a crystal_id from resolve_crystal or import_input: unit cell (Å, degrees), volume, density, space group, and the atom sites " +
            "(fractional coordinates, occupancy, Wyckoff letter, multiplicity, site symmetry, displacement parameters in Å²). " +
            "Writes a CIF and an atom table (CSV) in the local MCP folder. For imported crystals, their paths and the atom table are returned only with return_policy \"all\". Answers at once (no job).",
            """
            {
              "type": "object",
              "properties": {
                "crystal_id": { "type": "string", "minLength": 1, "maxLength": 160 }
              },
              "required": ["crystal_id"],
              "additionalProperties": false
            }
            """, readOnly: false, idempotent: true), // 261220Ch
        (args, ct) => ValueTask.FromResult(Describe(args, ct)), // 261220Ch
        ["crystal_id"]);

    // static ModelContextProtocol.Protocol.CallToolResult Describe(McpArgs args)
    static ModelContextProtocol.Protocol.CallToolResult Describe(McpArgs args, System.Threading.CancellationToken ct = default) // 261220Ch
    {
        var r = CrystalCatalog.Get(args.String("crystal_id", 1, 160, required: true));
        var c = r.CreateCrystal();
        var inv = CultureInfo.InvariantCulture;
        const double deg = 180 / Math.PI;
        var sym = c.Symmetry;

        // 原子の表 (Å²。内部は nm² なので 100 倍)
        var atoms = new JsonArray();
        var rows = new List<object[]>();
        foreach (var a in c.Atoms)
        {
            var d = a.Dsf;
            var aniso = d != null && !d.UseIso;
            var o = new JsonObject
            {
                ["label"] = a.Label, ["element"] = AtomStatic.AtomicName(a.AtomicNumber), ["atomic_number"] = a.AtomicNumber,
                ["x"] = a.X, ["y"] = a.Y, ["z"] = a.Z, ["occupancy"] = a.Occ,
                ["wyckoff"] = a.WyckoffLeter, ["multiplicity"] = a.Multiplicity, ["site_symmetry"] = a.SiteSymmetry,
                ["b_iso_equivalent_a2"] = d == null ? null : d.BisoEffective * 100,
            };
            if (aniso)
                o["u_aniso_a2"] = new JsonObject { ["U11"] = d.U11 * 100, ["U22"] = d.U22 * 100, ["U33"] = d.U33 * 100, ["U12"] = d.U12 * 100, ["U13"] = d.U31 * 100, ["U23"] = d.U23 * 100 };
            if (a.AdpSymmetrized) o["adp_symmetrized"] = true;
            atoms.Add(o);
            rows.Add([a.Label, AtomStatic.AtomicName(a.AtomicNumber), a.X, a.Y, a.Z, a.Occ, a.WyckoffLeter, a.Multiplicity, a.SiteSymmetry, d == null ? null : d.BisoEffective * 100,
                aniso ? d.U11 * 100 : null, aniso ? d.U22 * 100 : null, aniso ? d.U33 * 100 : null, aniso ? d.U12 * 100 : null, aniso ? d.U31 * 100 : null, aniso ? d.U23 * 100 : null]);
        }
        var table = new McpTable(
            [("label", "string", ""), ("element", "string", ""), ("x", "number", "fractional"), ("y", "number", "fractional"), ("z", "number", "fractional"),
             ("occupancy", "number", ""), ("wyckoff", "string", ""), ("multiplicity", "integer", ""), ("site_symmetry", "string", ""), ("B_iso_equivalent", "number", "Å^2"),
             ("U11", "number", "Å^2"), ("U22", "number", "Å^2"), ("U33", "number", "Å^2"), ("U12", "number", "Å^2"), ("U13", "number", "Å^2"), ("U23", "number", "Å^2")], rows);

        // ファイル (内容が同じなら同じフォルダ。既にあれば書かない)
        // var dir = Path.Combine(ResultStore.Home, "structures", r.ContentSha256[..16]); // 261211Cl 変更前 (codex2 査読 r_import: 計算の値が同じで名前・ラベルの違う公開と私有の結晶が同じフォルダーを使い、公開の応答が私有のファイルを指しえた)
        var dirName = r.Origin == "user" ? "user_" + r.CrystalId["user:".Length..] : r.ContentSha256[..16]; // 261211Cl 変更: 私有は別のフォルダー (crystal_id ごと)
        var dir = Path.Combine(ResultStore.Home, "structures", dirName);
        var cifPath = Path.Combine(dir, "structure.cif");
        var csvPath = Path.Combine(dir, "atoms.csv");
        // 261220Cl 変更前 (4 行)
        // if (!File.Exists(cifPath))
        //     ResultStore.Write(dir, "cif", "structure", "chemical/x-cif", "structure.cif", Encoding.UTF8.GetBytes(ConvertCrystalData.ConvertToCIF(c)));
        // if (!File.Exists(csvPath))
        //     ResultStore.WriteCsv(dir, "atoms", table, "atoms.csv");
        // 261220Cl 変更 (codex2 a34 §B-6): 利用者の結晶は、削除 (forget_imported_crystal) と重ならないように順番に行い、書いたファイルのハッシュを残す
        // List<McpArtifact> write() // 261220Ch 変更前
        void write() // 261220Ch: 2 ファイル目が失敗しても 1 ファイル目の照合に使えるよう、都度記録する
        {
            ct.ThrowIfCancellationRequested(); // 261220Ch: ロック待ちの間の取り消しも反映する。
            if (!File.Exists(cifPath))
            {
                var cif = ResultStore.Write(dir, "cif", "structure", "chemical/x-cif", "structure.cif", Encoding.UTF8.GetBytes(ConvertCrystalData.ConvertToCIF(c)));
                if (r.Origin == "user") UserCrystals.RecordWritten(dir, [cif]);
            }
            ct.ThrowIfCancellationRequested(); // 261220Ch
            if (!File.Exists(csvPath))
            {
                var csv = ResultStore.WriteCsv(dir, "atoms", table, "atoms.csv");
                if (r.Origin == "user") UserCrystals.RecordWritten(dir, [csv]);
            }
        }
        if (r.Origin == "user")
            UserCrystals.Locked(r.CrystalId, () =>
            {
                CrystalCatalog.Get(r.CrystalId); // 待っている間に削除されていたら、ここで断る
                // if (write() is { Count: > 0 } made) UserCrystals.RecordWritten(dir, made); 変更前
                write(); // 261220Ch
                return true;
            });
        else write();

        // 261211Cl 追加 (利用者の CIF): 私有の結晶は、全部を返す設定でなければ原子の表・ファイルの場所を返さない (ファイルはローカルに書く)
        // if (r.Origin == "user" && ResultStore.ReturnPolicy != "all") // 261211Cl 変更前 (2 行)
        //     return InputImport.Respond(r, c, $" The atom table and a CIF are saved on this computer (ReciPro MCP folder, structures\\{r.ContentSha256[..16]}).");
        if (r.Origin == "user" && ResultStore.ReturnPolicy is var policy && policy != "all") // 261211Cl 変更: 設定は 1 回だけ読む
            // return InputImport.Respond(r, c, policy, $" The atom table and a CIF are saved on this computer (ReciPro MCP folder, structures\\{dirName})."); // 261218Cl 変更前
            return InputImport.Respond(r, c, policy, $" The atom table and a CIF are saved on this computer ({McpApplication.Current.Title} MCP folder, structures\\{dirName})."); // 261218Cl 変更 (PDI 着手前、codex2 a5 §5)

        var name = r.Record.name?.Trim();
        var o2 = new JsonObject
        {
            ["crystal_id"] = r.CrystalId,
            ["name"] = name,
            ["record_key"] = r.RecordKey,
            ["citation"] = r.Citation,
            ["temperature_k"] = r.TemperatureK,
            ["pressure_gpa"] = r.PressureGpa,
            ["cell"] = new JsonObject
            {
                ["a_angstrom"] = c.A * 10, ["b_angstrom"] = c.B * 10, ["c_angstrom"] = c.C * 10,
                ["alpha_deg"] = c.Alpha * deg, ["beta_deg"] = c.Beta * deg, ["gamma_deg"] = c.Gamma * deg,
                ["volume_angstrom3"] = c.Volume * 1000,
            },
            ["density_g_cm3"] = double.IsFinite(c.Density) && c.Density > 0 ? c.Density : null,
            ["formula_sum"] = string.IsNullOrWhiteSpace(c.ChemicalFormulaSum) ? null : c.ChemicalFormulaSum,
            ["formula_units_z"] = c.ChemicalFormulaZ > 0 ? c.ChemicalFormulaZ : null,
            ["space_group"] = new JsonObject
            {
                ["hermann_mauguin"] = CrystalCatalog.PlainHM(sym.SpaceGroupHMStr), ["full"] = CrystalCatalog.PlainHM(sym.SpaceGroupHMfullStr), ["number"] = sym.SpaceGroupNumber,
                ["hall"] = sym.SpaceGroupHallStr, ["point_group"] = sym.PointGroupHMStr, ["crystal_system"] = sym.CrystalSystemStr,
            },
            ["atoms"] = atoms,
            ["files"] = new JsonObject { ["cif"] = cifPath, ["atoms_csv"] = csvPath },
        };
        var text = $"{name} ({r.RecordKey}): {CrystalCatalog.PlainHM(sym.SpaceGroupHMStr)} (No. {sym.SpaceGroupNumber}), " +
            $"a = {(c.A * 10).ToString("0.####", inv)}, b = {(c.B * 10).ToString("0.####", inv)}, c = {(c.C * 10).ToString("0.####", inv)} Å, " +
            $"α = {(c.Alpha * deg).ToString("0.###", inv)}, β = {(c.Beta * deg).ToString("0.###", inv)}, γ = {(c.Gamma * deg).ToString("0.###", inv)}°, " +
            $"{c.Atoms.Length} atom sites. CIF: {cifPath}";
        return McpTools.Ok(o2, text, r.Notes);
    }
}
