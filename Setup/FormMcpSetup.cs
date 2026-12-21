// 261218Cl 移動: ReciPro/FormMcpSetup.cs から (本文は不変。名前空間を Crystallography.Mcp に、ReciPro に残る道具から使う型とメンバーを public に、アプリ固有の値を McpApplication に)
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Crystallography.Mcp.Setup;

// 261213Ch 追加。コンストラクターでは設定を探索しない (診断・画面の撮影でも呼ばれる)。
public partial class FormMcpSetup : Form
{
    // 261220Cl 追加: 1 行 = 1 つの名前で見せるアプリの組。Claude Desktop と Claude Code は設定ファイルが別なので、両方に同時に登録する (作者の指示: 分けて見せると使う人が混乱する)
    private static readonly Client[][] Rows = [[Client.Desktop, Client.ClaudeCode], [Client.Codex], [Client.Antigravity]];
    // private SetupPlan pending; // 261220Cl 変更前
    // private SetupPlan[] pending; // 261220Cl 変更: 1 行の分をまとめて適用する。261221Cl 変更前 (「適用」のボタンをやめ、押したらすぐ保存するので、保留の計画は持たない)
    private readonly string registerText, instructions;
    // private readonly string exe = string.Equals(Path.GetFileName(Environment.ProcessPath), "dotnet.exe", StringComparison.OrdinalIgnoreCase) // 261218Cl 変更前 (2 行)
    //     ? Path.Combine(AppContext.BaseDirectory, "ReciPro.exe") : Environment.ProcessPath;
    private McpRegistration app; // 261218Cl 追加: 登録するアプリ (RefreshClients で受ける。コンストラクターは引数なしのまま: デザイナー・撮影)
    private string exe => string.Equals(Path.GetFileName(Environment.ProcessPath), "dotnet.exe", StringComparison.OrdinalIgnoreCase) // 261218Cl 変更: exe の名前はアプリの設定から
        ? Path.Combine(AppContext.BaseDirectory, app.ExeFileName) : Environment.ProcessPath;

    // 261213Ch 追加
    public FormMcpSetup()
    {
        InitializeComponent();
        registerText = add0.Text;
        // instructions = preview.Text; // 261220Cl 変更前
        instructions = preview.Text.ReplaceLineEndings("\r\n"); // 261220Cl 変更: 手順を数行に分けた (resx の改行は LF)
    }

    // 261213Ch 追加
    // internal void RefreshClients() // 261218Cl 変更前
    public void RefreshClients(McpRegistration registration = null)
    {
        app = registration ?? app ?? throw new ArgumentNullException(nameof(registration)); // 261218Cl 追加: 2 回目からは前の値 (適用・解除の後の更新)
        // pending = null; // 261221Cl 変更前 (2 行)
        // apply.Enabled = false;
        macros.Visible = app.Macros != null; // 261220Cl 追加
        help.Visible = !string.IsNullOrEmpty(app.HelpUrl); // 261220Cl 追加: 説明のページが無いアプリでは出さない
        preview.Text = instructions;
        notice.Text = "";
        Label[] states = [status0, status1, status2];
        Button[] actions = [add0, add1, add2], removals = [remove0, remove1, remove2];
        // 261220Cl 変更: 行ごとに、その行のアプリすべての計画をまとめる (旧: 1 行 = 1 アプリ)
        for (int i = 0; i < states.Length; i++)
        {
            var plans = PlanRow(i);
            states[i].Text = Status(McpSetup.Combine(plans));
            actions[i].Text = plans.Any(p => CanAdd(p) && p.State == SetupState.Update) ? UpdateText : registerText;
            actions[i].Tag = States(plans);
            actions[i].Enabled = plans.Any(CanAdd);
            removals[i].Enabled = plans.Any(p => p.CanRemove);
            if (plans.Any(p => p.State != plans[0].State)) // アプリによって状態が違うときは、それぞれを並べる
                foreach (var p in plans)
                    preview.AppendText("\r\n" + ClientName(p.Client) + " — " + Status(p.State));
            foreach (var p in plans.Where(p => p.Current != null && !p.CanRemove))
                preview.AppendText("\r\n" + ClientName(p.Client) + " — " + ExtraSettings);
            if (plans.Any(p => p.FileName != null && !p.CanRegister))
                notice.Text = Localization.Loc(
                    en: "Extract the full package to a permanent folder and reopen ReciPro.", ja: "ZIP の内容を一時フォルダー以外の場所にすべて展開し、ReciPro を起動し直してください。",
                    // 261220Ch: 訳文を更新。
                    de: "Entpacken Sie das ZIP-Archiv vollständig in einen dauerhaft verfügbaren Ordner und starten Sie ReciPro neu.", fr: "Extrayez tout le contenu de l’archive dans un dossier permanent, puis relancez ReciPro.",
                    es: "Extraiga el paquete completo en una carpeta permanente y vuelva a abrir ReciPro.", pt: "Extraia o pacote completo em uma pasta permanente e reabra o ReciPro.",
                    it: "Estrai tutti i file in una cartella permanente e riapri ReciPro.", ru: "Распакуйте весь архив в папку, где будет храниться ReciPro, и снова запустите программу.",
                    zhHans: "请将压缩包完整解压到固定位置，然后重新启动 ReciPro。", zhHant: "請將整個套件解壓縮到固定的資料夾，再重新開啟 ReciPro。",
                    ko: "임시 폴더가 아닌 곳에 압축을 모두 풀고 ReciPro를 다시 시작하세요.").Replace("ReciPro", app.Title); // 261218Cl 変更: アプリの名前に
        }
        // 261217Cl 変更前: 判定を FormMain.IsPortable に一本化し、OneDrive の案内の一文を足した
        //if (notice.Text.Length == 0 && File.Exists(Path.Combine(AppContext.BaseDirectory, "README-PORTABLE.txt")))
        //    notice.Text = Localization.Loc(
        //        en: "If you move this folder, update the registration.", ja: "このフォルダーを移動したら登録を更新してください。",
        //        de: "Nach einem Ordnerwechsel die Registrierung aktualisieren.", fr: "Si vous déplacez ce dossier, mettez à jour l’enregistrement.",
        //        es: "Si mueve esta carpeta, actualice el registro.", pt: "Se mover esta pasta, atualize o registro.",
        //        it: "Se sposti questa cartella, aggiorna la registrazione.", ru: "После перемещения папки обновите регистрацию.",
        //        zhHans: "移动此文件夹后请更新注册。", zhHant: "移動此資料夾後請更新註冊。",
        //        ko: "폴더를 옮기면 등록을 업데이트하세요.");
        // 261217Cl 変更: ポータブル版だけ、OneDrive の中に置いたときの案内も出す。オンラインのみにされた AMCSD.cdb4 は、
        // 在ることの確認は通るのに、MCP の最初の結晶の検索で取得待ち・失敗になりうるため (codex2 査読 261217 の任意 4、作者「ポータブル版にだけ」)
        if (notice.Text.Length == 0 && app.IsPortable) // 261218Cl 変更: 旧 FormMain.IsPortable
            notice.Text = Localization.Loc(
                en: "If you move this folder, update the registration.\r\nIn OneDrive, choose “Always keep on this device” for this folder.",
                ja: "このフォルダーを移動したら、登録を更新してください。\r\nOneDrive の中に置くときは、フォルダーを右クリックして「このデバイス上で常に保持する」を選んでください。",
                // 261220Ch: 訳文を更新。
                de: "Wenn Sie den Ordner verschieben, aktualisieren Sie die Registrierung.\r\nWählen Sie für den Ordner in OneDrive „Immer auf diesem Gerät beibehalten“.",
                fr: "Si vous déplacez ce dossier, mettez à jour l’enregistrement.\r\nDans OneDrive, choisissez « Toujours conserver sur cet appareil » pour ce dossier.",
                es: "Si mueve esta carpeta, actualice el registro.\r\nEn OneDrive, elija «Mantenerlo siempre en este dispositivo» para esta carpeta.",
                pt: "Se mover esta pasta, atualize o registro.\r\nNo OneDrive, escolha “Sempre manter neste dispositivo” para esta pasta.",
                it: "Se sposti questa cartella, aggiorna la registrazione.\r\nIn OneDrive, scegli «Conserva sempre su questo dispositivo» per questa cartella.",
                ru: "После перемещения папки обновите регистрацию.\r\nВ OneDrive выберите для этой папки «Всегда сохранять на этом устройстве».",
                // 261220Ch: 訳文を更新。
                zhHans: "移动此文件夹后，请更新注册信息。\r\n若放在 OneDrive 中，请将此文件夹设为“始终保留在此设备上”。",
                zhHant: "移動此資料夾後請更新註冊。\r\n若放在 OneDrive 中，請將此資料夾設為「永遠保留在此裝置上」。",
                ko: "폴더를 옮기면 등록을 업데이트하세요.\r\nOneDrive에 두는 경우 이 폴더를 '항상 이 장치에 유지'로 설정하세요.");
        preview.Select(0, 0); // 261220Cl 追加: 開いたときに欄の文が全部選ばれて見えるのを防ぐ
    }

    // 261220Cl 追加: 1 行の計画 (並びは Rows のとおり)
    private SetupPlan[] PlanRow(int row, bool remove = false) => [.. Rows[row].Select(c => McpSetup.Plan(app, c, exe, remove))];
    private static bool CanAdd(SetupPlan p) => p.CanRegister && p.State is SetupState.Add or SetupState.Update;
    private static string States(SetupPlan[] plans) => string.Join(",", plans.Select(p => p.State)); // 確認の間に状態が変わっていないかを比べる

    // 261213Ch 追加。変更前の実行パス以外の既存値を表示しない。
    // 261221Cl 変更 (作者の指示 12-21): 「登録」「解除」を押したらすぐに保存する (旧: 変更内容を見せて「適用」を待つ。「適用」を押すのは手間なだけだった)。
    // 変更内容の欄には、書き換えたファイルと実行パスを残す
    private void Preview_Click(object sender, EventArgs e)
    {
        int row = sender == add0 || sender == remove0 ? 0 : sender == add1 || sender == remove1 ? 1 : 2; // 261220Cl 変更: 旧 var client = …
        bool remove = sender == remove0 || sender == remove1 || sender == remove2;
        // 261220Cl 変更: その行のアプリのうち、書き換えるものだけを集める (旧: 1 アプリの plan)
        var all = PlanRow(row, remove);
        SetupPlan[] plans = [.. all.Where(p => p.Proposed != null && p.Proposed != p.Original && (remove || CanAdd(p)))];
        if (plans.Length == 0 || (!remove && !Equals(((Button)sender).Tag, States(all))))
        {
            RefreshClients();
            notice.Text = Failed;
            return;
        }
        // pending = plans; // 261221Cl 変更前
        string name = Names(plans);
        // 261217Cl 変更: パスと変更の行の間の空行を省く (窓を詰めたので、変更の行が欄の下で切れないように)
        //preview.Text = $"{name}    ·    recipro    ·    {((Button)sender).Text}\r\n{plan.FileName}\r\n\r\n" +
        // preview.Text = $"{name}    ·    recipro    ·    {((Button)sender).Text}\r\n{plan.FileName}\r\n" + // 261218Cl 変更前
        // preview.Text = $"{name}    ·    {app.Name}    ·    {((Button)sender).Text}\r\n{plan.FileName}\r\n" + // 261218Cl 変更 (codex2 査読 a5): 登録の名前はアプリから。261220Cl 変更前 (5 行)
        //     (plan.Current != null ? $"−   \"{plan.Current}\" --mcp\r\n" : "") +
        //     (plan.Exe != null ? $"+   \"{plan.Exe}\" --mcp" : "");
        // if (plan.Current != null && !plan.CanRemove)
        //     preview.AppendText("\r\n" + ExtraSettings);
        // preview.Text = string.Join("\r\n", // 261220Cl 変更: 書き換えるファイルをすべて並べる (新しく作るものには印)。実行するパスはどのアプリも同じなので 1 回だけ。261221Cl 変更前 (1 行)
        var summary = string.Join("\r\n", // 261221Cl 変更: 保存した後に欄へ出す (保存の後の RefreshClients が欄を手順の文へ戻すため)
            [$"{name}    ·    {app.Name}    ·    {((Button)sender).Text}",
             .. plans.Select(p => p.FileName + (p.Create ? $"   ({NewFile})" : "")),
             .. plans.Where(p => p.Current != null).Select(p => $"−   \"{p.Current}\" --mcp").Distinct(StringComparer.OrdinalIgnoreCase),
             .. plans.Where(p => p.Exe != null).Select(p => $"+   \"{p.Exe}\" --mcp").Distinct(),
             .. all.Where(p => p.Current != null && !p.CanRemove).Select(p => ClientName(p.Client) + " — " + ExtraSettings)]);
        // preview.Select(0, 0); // 261221Cl 変更前 (13 行: 変更内容を見せ、終了してから「適用」を押すよう案内していた。終了の案内は手順の文 (preview.Text) の 1 番目へ移した)
        // preview.ScrollToCaret();
        // notice.Text = string.Format(Localization.Loc(
        //     en: "Quit {0} before applying. Existing settings files will be backed up.", ja: "{0} を終了してから適用してください。既存の設定ファイルはバックアップされます。",
        //     // 261220Ch: 訳文を更新。
        //     de: "Beenden Sie {0} vor dem Anwenden. Vorhandene Einstellungsdateien werden gesichert.", fr: "Quittez {0} avant de cliquer sur « Appliquer ». Les fichiers de configuration existants seront sauvegardés.",
        //     es: "Cierre {0} antes de pulsar «Aplicar». Se hará una copia de seguridad de los archivos de configuración existentes.", pt: "Feche {0} antes de clicar em “Aplicar”. Será feito um backup dos arquivos de configuração.",
        //     it: "Chiudi {0} prima di premere «Applica». ReciPro farà un backup dei file di configurazione esistenti.", ru: "Перед применением изменений закройте {0}. Будут созданы резервные копии файлов настроек.",
        //     zhHans: "请退出 {0}，再单击“应用”。程序会备份现有的设置文件。", zhHant: "請先結束 {0} 再套用。將備份現有的設定檔。",
        //     ko: "{0} 앱을 종료한 뒤 적용하세요. 기존 설정 파일은 백업됩니다."), name);
        // apply.Enabled = true;
        ApplyPlans(plans, summary); // 261221Cl 追加
    }

    // 261213Ch 追加
    // private void Apply_Click(object sender, EventArgs e) // 261221Cl 変更前 (「適用」のボタンから呼んでいた)
    private void ApplyPlans(SetupPlan[] plans, string summary) // 261221Cl 変更: 「登録」「解除」から直接呼ぶ。summary = 変更内容の欄に残す文
    {
        // if (pending == null) return; // 261221Cl 変更前
        // 261220Cl 変更: 行のアプリすべてに順に書く。一部だけ失敗したら、どれがどうなったかを欄に並べる (旧: 1 アプリ)
        // var plans = pending; // 261221Cl 変更前
        var results = new List<(string Name, bool Saved, string Backup)>();
        foreach (var plan in plans)
        {
            bool ok = McpSetup.Apply(plan, out var copy);
            results.Add((ClientName(plan.Client), ok, copy));
        }
        RefreshClients();
        preview.Text = summary; // 261221Cl 追加: 何を書き換えたかを残す (一部だけ失敗したときは下でアプリごとの結果に置き換える)
        preview.Select(0, 0);
        string saved = Localization.Loc(
                en: "Saved. Restart {0}.", ja: "設定を保存しました。{0} を起動し直してください。",
                de: "Gespeichert. Starten Sie {0} neu.", fr: "Enregistré. Redémarrez {0}.",
                // 261220Ch: 訳文を更新。
                es: "Guardado. Reinicie {0}.", pt: "Configurações salvas. Reinicie {0}.",
                it: "Salvato. Riavvia {0}.", ru: "Сохранено. Перезапустите {0}.",
                zhHans: "已保存。请重新启动 {0}。", zhHant: "已儲存。請重新啟動 {0}。",
                ko: "저장했습니다. {0} 앱을 다시 시작하세요.");
        if (results.All(r => r.Saved)) notice.Text = string.Format(saved, Names(plans));
        else if (results.All(r => !r.Saved && r.Backup == null)) notice.Text = Failed;
        else
        {
            // 261213Ch 置換後の照合失敗では再試行を勧めず、控えの場所を明示する。
            notice.Text = "";
            string unverified = Localization.Loc( // 261220Cl 変更: 旧 preview.Text = …
                en: "Could not verify the saved settings. Check the backup at", ja: "設定が正しく保存されたか確認できませんでした。次のバックアップを確認してください。",
                // 261220Ch: 訳文を更新。
                de: "Die gespeicherten Einstellungen ließen sich nicht überprüfen. Prüfen Sie die folgende Sicherungskopie.",
                fr: "Impossible de vérifier les paramètres enregistrés. Vérifiez la sauvegarde.",
                es: "No se pudo verificar la configuración guardada. Revise esta copia de seguridad.",
                pt: "Não foi possível verificar as configurações salvas. Confira o backup.",
                it: "Impossibile verificare le impostazioni salvate. Controlla il backup.",
                ru: "Не удалось проверить сохранённые настройки. Проверьте резервную копию по указанному ниже пути.",
                zhHans: "无法确认设置是否已正确保存。请检查以下备份文件。", zhHant: "無法確認設定是否已正確儲存。請檢查下列備份檔。",
                ko: "저장한 설정을 검증하지 못했습니다. 아래 백업 파일을 확인하세요.");
            preview.Text = string.Join("\r\n", results.Select(r => r.Saved ? string.Format(saved, r.Name) : // 261220Cl 変更: アプリごとの結果
                r.Name + " — " + (r.Backup == null ? Failed : unverified + "\r\n" + r.Backup)));
        }
    }

    // 261213Ch 追加
    private void Help_Click(object sender, EventArgs e)
    {
        // string url = FormMain.HelpBaseUrl() + "20-macro/4-ai-mcp/"; // 261218Cl 変更前
        string url = app.HelpUrl; // 261218Cl 変更: アプリの設定から
        if (string.IsNullOrEmpty(url)) return; // 261218Cl 追加
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { MessageBox.Show(this, url, Text); }
    }

    /// <summary>261220Cl 追加: AI から実行してよいマクロを選ぶ窓</summary>
    private void Macros_Click(object sender, EventArgs e)
    {
        using var window = new FormMcpMacros();
        // 261220Ch: 許可が実際には有効かもしれない。未許可とは表示しない。
        try { window.RefreshMacros(app); }
        // 261220Ch: 記録が壊れた場合だけ初期化の手順を示す。排他中は削除を勧めない。
        catch (InvalidDataException)
        {
            MessageBox.Show(this, Localization.Loc(
                en: "The macro permissions file is damaged. To start again with no macros allowed, move this file to a backup folder.",
                ja: "許可の記録が壊れています。何も許可していない状態からやり直すには、次のファイルを別のフォルダーに移して保管してください。",
                de: "Die Makrofreigaben sind beschädigt. Verschieben Sie die folgende Datei zur Sicherung in einen anderen Ordner, um ohne Freigaben neu zu beginnen.",
                es: "El archivo de permisos de macros está dañado. Muévalo a una carpeta de respaldo para empezar de nuevo sin macros autorizadas.",
                fr: "Le fichier des autorisations de macros est endommagé. Déplacez-le dans un dossier de sauvegarde pour repartir sans aucune macro autorisée.",
                it: "Il file delle autorizzazioni delle macro è danneggiato. Spostarlo in una cartella di backup per ricominciare senza macro autorizzate.",
                pt: "O ficheiro de permissões de macros está danificado. Mova-o para uma pasta de cópia de segurança para recomeçar sem macros autorizadas.",
                ru: "Файл разрешений макросов повреждён. Чтобы начать заново без разрешённых макросов, переместите файл в папку резервных копий.",
                zhHans: "宏权限文件已损坏。要从未授权任何宏的状态重新开始，请将该文件移到备份文件夹。",
                zhHant: "巨集權限檔已損毀。若要從未授權任何巨集的狀態重新開始，請將此檔案移至備份資料夾。",
                ko: "매크로 권한 파일이 손상되었습니다. 허용된 매크로가 없는 상태에서 다시 시작하려면 다음 파일을 백업 폴더로 옮기세요.")
                + "\r\n\r\n" + app.MacroApprovalFile, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, Localization.Loc(
                en: "Could not read macros.json. Previous permissions may still be active.",
                ja: "macros.json を読めません。以前の許可が有効な可能性があります。",
                de: "macros.json konnte nicht gelesen werden. Frühere Berechtigungen können noch gelten.",
                fr: "Lecture de macros.json impossible. Les autorisations précédentes peuvent rester actives.",
                es: "No se pudo leer macros.json. Los permisos anteriores podrían seguir vigentes.",
                pt: "Não foi possível ler macros.json. As permissões anteriores podem continuar ativas.",
                it: "Impossibile leggere macros.json. Le autorizzazioni precedenti potrebbero essere ancora valide.",
                ru: "Не удалось прочитать macros.json. Прежние разрешения могут оставаться в силе.",
                zhHans: "无法读取 macros.json。以前的授权可能仍然有效。",
                zhHant: "無法讀取 macros.json。先前的授權可能仍然有效。",
                ko: "macros.json을 읽을 수 없습니다. 이전 권한이 여전히 유효할 수 있습니다."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        window.ShowDialog(this);
    }

    // 261213Ch 追加
    private void Close_Click(object sender, EventArgs e) => Close();

    // 261213Ch 追加
    // 261220Cl 変更: Claude の 2 つは 1 行にまとめたので、個々の名前はここに持つ (製品名なので訳さない)
    private string ClientName(Client client) => client switch
    {
        Client.ClaudeCode => "Claude Code", // 旧 client0.Text
        Client.Desktop => "Claude Desktop", // 旧 client2.Text
        Client.Codex => client1.Text,
        _ => client2.Text
    };

    // 261220Cl 追加
    private string Names(SetupPlan[] plans) => string.Join(" / ", plans.Select(p => ClientName(p.Client)));

    // 261220Cl 追加
    private static string NewFile => Localization.Loc(
        en: "new file", ja: "新規作成",
        de: "neue Datei", fr: "nouveau fichier",
        es: "archivo nuevo", pt: "novo arquivo",
        it: "nuovo file", ru: "новый файл",
        zhHans: "新建文件", zhHant: "新增檔案",
        ko: "새 파일");

    // 261213Ch 追加。無効なボタンのツールチップに頼らず変更欄に表示する。
    // 261220Ch: 移動後も残る設定を案内
    private static string ExtraSettings => Localization.Loc(
        en: "This registration has additional settings and cannot be removed here. Only the executable path is updated. After moving the app, check the working directory and whether the server is enabled.", ja: "この登録には追加の設定があるため、このウィンドウからは解除できません。 更新されるのは実行ファイルのパスだけです。移動後は作業フォルダーとサーバーが有効かどうかを確認してください。",
        de: "Wegen zusätzlicher Einstellungen können Sie diese Registrierung hier nicht entfernen. Nur der Programmpfad wird aktualisiert. Prüfen Sie nach einem Umzug das Arbeitsverzeichnis und ob der Server aktiviert ist.",
        // 261220Ch: 訳文を更新。
        fr: "Cet enregistrement comporte des paramètres supplémentaires. Vous ne pouvez pas le supprimer ici. Seul le chemin de l’exécutable est mis à jour. Après un déplacement, vérifiez le dossier de travail et l’activation du serveur.",
        es: "Este registro tiene ajustes adicionales y no se puede quitar aquí. Solo se actualiza la ruta del ejecutable. Tras mover la aplicación, compruebe el directorio de trabajo y si el servidor está habilitado.",
        pt: "Este registro tem configurações adicionais e não pode ser removido aqui. Só o caminho do executável é atualizado. Após mover o aplicativo, verifique a pasta de trabalho e se o servidor está habilitado.",
        it: "La registrazione contiene impostazioni aggiuntive e non può essere rimossa da qui. Si aggiorna solo il percorso dell’eseguibile. Dopo lo spostamento verificare la cartella di lavoro e se il server è abilitato.",
        ru: "Эту регистрацию нельзя удалить здесь из-за дополнительных настроек. Обновляется только путь к программе. После переноса проверьте рабочую папку и включён ли сервер.",
        zhHans: "此注册项包含其他设置，无法在此窗口中移除。 仅更新可执行文件的路径。移动后请检查工作目录及服务器是否已启用。", zhHant: "此註冊含有其他設定，無法在此移除。 僅更新執行檔的路徑。移動後請檢查工作目錄及伺服器是否已啟用。",
        ko: "추가 설정이 있어 여기서는 등록을 해제할 수 없습니다. 실행 파일 경로만 업데이트됩니다. 이동 후 작업 폴더와 서버 활성화 여부를 확인하세요.");

    // 261213Ch 追加
    private static string UpdateText => Localization.Loc(
        en: "Update", ja: "更新",
        de: "Aktualisieren", fr: "Mettre à jour",
        es: "Actualizar", pt: "Atualizar",
        it: "Aggiorna", ru: "Обновить",
        zhHans: "更新", zhHant: "更新",
        ko: "업데이트");

    // 261213Ch 追加
    private static string Failed => Localization.Loc(
        en: "Could not save. Review the settings and try again.", ja: "設定を保存できませんでした。設定の内容を確認して、もう一度お試しください。",
        de: "Speichern fehlgeschlagen. Einstellungen prüfen und erneut versuchen.", fr: "Échec de l’enregistrement. Vérifiez les paramètres et réessayez.",
        es: "No se pudo guardar. Revise la configuración e inténtelo de nuevo.", pt: "Falha ao salvar. Confira as configurações e tente novamente.",
        it: "Salvataggio non riuscito. Verifica le impostazioni e riprova.", ru: "Не удалось сохранить. Проверьте настройки и повторите попытку.",
        zhHans: "无法保存。请检查设置后重试。", zhHant: "無法儲存。請檢查設定後重試。",
        ko: "저장할 수 없습니다. 설정을 확인한 후 다시 시도하세요.");

    // 261213Ch 追加
    private static string Status(SetupState state) => state switch
    {
        SetupState.Missing => Localization.Loc(
            en: "Settings not found", ja: "設定未検出",
            de: "Keine Einstellungen", fr: "Paramètres introuvables",
            es: "Sin configuración", pt: "Configuração não encontrada",
            it: "Impostazioni non trovate", ru: "Настройки не найдены",
            zhHans: "未找到设置", zhHant: "找不到設定",
            ko: "설정 없음"),
        SetupState.Multiple => Localization.Loc(
            en: "Multiple settings files", ja: "設定ファイルが複数あります",
            // 261220Ch: 訳文を更新。
            de: "Mehrere Einstellungsdateien", fr: "Plusieurs fichiers de configuration",
            es: "Varios archivos de configuración", pt: "Vários arquivos de configuração",
            it: "Più file di configurazione", ru: "Несколько файлов настроек",
            zhHans: "多个设置文件", zhHant: "多個設定檔",
            ko: "설정 파일 여러 개"),
        SetupState.Conflict => Localization.Loc(
            en: "Name already in use", ja: "同名の別の登録があります",
            de: "Name bereits vergeben", fr: "Nom déjà utilisé",
            es: "Nombre en uso", pt: "Nome em uso",
            it: "Nome già in uso", ru: "Имя уже занято",
            zhHans: "名称已被占用", zhHant: "名稱已被使用",
            ko: "이미 사용 중인 이름"),
        SetupState.Add => Localization.Loc(
            en: "Not registered", ja: "未登録",
            de: "Nicht registriert", fr: "Non enregistré",
            es: "Sin registrar", pt: "Não registrado",
            it: "Non registrato", ru: "Не добавлено",
            zhHans: "未注册", zhHant: "未註冊",
            ko: "미등록"),
        SetupState.Update => Localization.Loc(
            en: "Path has changed", ja: "更新できます",
            de: "Pfad geändert", fr: "Chemin modifié",
            es: "Ruta modificada", pt: "Caminho alterado",
            it: "Percorso modificato", ru: "Путь изменился",
            zhHans: "路径已更改", zhHant: "路徑已變更",
            ko: "경로 변경됨"),
        SetupState.Registered => Localization.Loc(
            en: "Registered", ja: "登録済み",
            de: "Registriert", fr: "Enregistré",
            es: "Registrado", pt: "Registrado",
            it: "Registrato", ru: "Добавлено",
            zhHans: "已注册", zhHant: "已註冊",
            ko: "등록됨"),
        SetupState.Partial => Localization.Loc( // 261220Cl 追加
            en: "Partly registered", ja: "一部だけ登録済み",
            de: "Teilweise registriert", fr: "Partiellement enregistré",
            // 261220Ch: 訳文を更新。
            es: "Registro parcial", pt: "Parcialmente registrado",
            it: "Registrato in parte", ru: "Добавлено частично",
            zhHans: "仅部分应用已注册", zhHant: "部分已註冊",
            ko: "일부만 등록됨"),
        _ => Localization.Loc(
            en: "Cannot edit safely", ja: "安全に編集できません",
            de: "Keine sichere Änderung möglich", fr: "Impossible à modifier sans risque",
            es: "No se puede editar con seguridad", pt: "Não é seguro editar",
            it: "Modifica non sicura", ru: "Изменение небезопасно",
            zhHans: "无法安全编辑", zhHant: "無法安全編輯",
            ko: "안전하게 편집할 수 없음")
    };
}
