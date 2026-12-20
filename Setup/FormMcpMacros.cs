using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Crystallography.Mcp.Setup;

/// <summary>261220Cl 追加: 保存したマクロのうち、AI から実行してよいものを利用者が選ぶ窓 (登録の窓の「マクロ…」から開く)。
/// 「# mcp:」の行があるマクロだけを並べ、選ぶと本文を見せる。印を付けると、その名前と本文に許可が付く (<see cref="MacroApprovals"/>)。変えるたびにすぐ保存する</summary>
public partial class FormMcpMacros : Form
{
    private McpRegistration app;
    private List<McpMacro> macros = [];
    private bool loading;

    /// <summary>引数なし (デザイナー・画面の撮影)。中身は RefreshMacros で入れる</summary>
    public FormMcpMacros() => InitializeComponent();

    public void RefreshMacros(McpRegistration registration)
    {
        app = registration;
        // var approvals = MacroApprovals.Load(app.MacroApprovalFile);
        macros = app.Macros();
        // 261220Ch: 一覧の保存でロックを待っている間に別の画面で変更された許可も反映する。
        var approvals = MacroApprovals.Load(app.MacroApprovalFile, toChange: true);
        loading = true;
        enable.Checked = approvals.Enabled;
        list.Items.Clear();
        foreach (var m in macros)
            list.Items.Add(m.Header.Description == null ? m.Name : $"{m.Name} — {m.Header.Description}", m.Error == null && approvals.Contains(m.Name, m.Sha256));
        loading = false;
        notice.Text = "";
        if (macros.Count > 0) list.SelectedIndex = 0;
        else
            body.Text = Localization.Loc(
                en: "No saved macro can be allowed yet. In the macro window, write a line that begins with “# mcp:” at the top of a macro to tell the AI what it does, enter a name, and press Add (Replace for a macro that is already in the list). Try the macro there, then open this window again. Example:",
                ja: "実行を許可できるマクロがありません。マクロエディタで、マクロの先頭に「# mcp:」で始まる説明を書き、名前を付けて Add (登録済みのマクロを変更するときは Replace) を押してください。マクロエディタで動作を確認してから、このウィンドウを開き直してください。例:",
                // 261220Ch: 訳文を更新。
                de: "Derzeit lässt sich kein gespeichertes Makro freigeben. Beginnen Sie im Makrofenster die erste Zeile mit „# mcp:“ und beschreiben Sie kurz für die KI, was das Makro tut. Geben Sie einen Namen ein und klicken Sie auf „Add“, bei einem vorhandenen Makro auf „Replace“. Testen Sie das Makro dort und öffnen Sie dieses Fenster erneut. Hier ein Beispiel.",
                fr: "Aucune macro enregistrée ne peut encore être autorisée. Dans l’éditeur de macros, commencez la première ligne par « # mcp: » et décrivez-y le rôle de la macro pour l’IA. Nommez-la, puis cliquez sur « Add » ou sur « Replace » si elle figure déjà dans la liste. Testez-la dans l’éditeur, puis rouvrez cette fenêtre. Exemple",
                es: "Aún no hay macros guardadas que pueda autorizar. En el editor de macros, empiece la primera línea con «# mcp:» y explique a la IA qué hace la macro. Escriba un nombre y pulse «Add» («Replace» si la macro ya figura en la lista). Pruébela en el editor y vuelva a abrir esta ventana. Ejemplo:",
                pt: "Ainda não há macros salvas cuja execução possa ser autorizada. No editor de macros, comece a primeira linha com “# mcp:” e explique à IA o que a macro faz. Digite um nome e clique em “Add” ou, se a macro já estiver na lista, em “Replace”. Teste a macro no editor e reabra esta janela. Exemplo:",
                it: "Non ci sono ancora macro salvate da autorizzare. Nella finestra delle macro, scrivi «# mcp:» all’inizio della macro e aggiungi sulla stessa riga una breve descrizione per l’IA. Dai un nome alla macro e premi «Add» («Replace» se è già in elenco). Provala lì, poi riapri questa finestra. Ecco un esempio.",
                ru: "Пока нет сохранённых макросов, запуск которых можно разрешить ИИ. В начале макроса добавьте строку с префиксом «# mcp:» и описанием для ИИ. Введите имя и нажмите Add или, если макрос уже есть в списке, Replace. Проверьте макрос в редакторе и снова откройте это окно. Ниже приведён пример.",
                zhHans: "暂无可授权 AI 运行的已保存宏。请打开宏窗口，在宏首行写上“# mcp:”，后接宏的用途说明，供 AI 参考。输入名称后单击“Add”，已有的宏请单击“Replace”。试运行后，再打开本窗口。例如：",
                zhHant: "目前沒有已儲存的巨集可授權 AI 執行。請在巨集視窗中編輯巨集，在開頭加一行，以「# mcp:」起頭並簡述用途，供 AI 參考。輸入名稱後按 Add。若巨集已在清單中，請按 Replace。試執行後，再重新開啟此視窗。例如：",
                ko: "아직 실행을 허용할 수 있는 매크로가 없습니다. 매크로 창에서 코드 맨 위에 “# mcp:”로 시작하는 설명을 써서 AI에 매크로의 기능을 알려 주세요. 이름을 입력한 뒤 Add(이미 등록한 매크로는 Replace)를 누르세요. 매크로를 실행해 본 뒤 이 창을 다시 여세요. 예:")
                + "\r\n\r\n# mcp: Says hello\r\n# mcp-return: output\r\nprint(\"Hello from my macro\")";
    }

    private void List_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (list.SelectedIndex < 0) return;
        var m = macros[list.SelectedIndex];
        body.Text = m.Body.ReplaceLineEndings("\r\n");
        notice.Text = m.Error != null
            // 261220Ch: 訳文を更新。
            ? Localization.Loc(en: "Cannot be allowed: ", ja: "このマクロの実行は許可できません: ", de: "Freigabe nicht möglich – ", fr: "Autorisation impossible : ", es: "No se puede autorizar esta macro: ", pt: "Não é possível autorizar esta macro: ",
                it: "Impossibile autorizzare la macro: ", ru: "Нельзя разрешить запуск макроса — ", zhHans: "无法授权 AI 运行此宏：", zhHant: "無法授權此巨集：", ko: "실행 허용 불가: ") + m.Error
            : m.Header.ReturnsOutput ? Localization.Loc(
                en: "Allowing this macro also allows what it prints to be sent to the AI (unless return_policy is strict).", ja: "このマクロを許可すると、print() の出力も AI アシスタントに渡るようになります (return_policy が strict のときを除く)。",
                de: "Mit der Freigabe dieses Makros erlauben Sie auch, die Ausgabe von print() an die KI zu senden, außer wenn return_policy auf strict steht.", fr: "Si vous autorisez cette macro, la sortie de print() pourra être transmise à l’IA, sauf si return_policy vaut strict.",
                es: "Si autoriza esta macro, la IA también podrá recibir la salida de print(), salvo si return_policy tiene el valor strict.", pt: "Autorizar esta macro também permite enviar a saída de print() à IA, exceto se return_policy for strict.",
                it: "Se autorizzi questa macro, anche l’output di print() può essere inviato all’IA, tranne quando return_policy è impostato su strict.", ru: "Разрешая запуск этого макроса, вы также разрешаете передавать ИИ вывод print(). При return_policy = strict вывод не передаётся.",
                zhHans: "允许 AI 运行此宏，也就允许将宏的 print() 输出发送给 AI（return_policy 为 strict 时除外）。", zhHant: "允許 AI 執行此巨集，也表示允許將 print() 的輸出傳給 AI（return_policy 為 strict 時除外）。", ko: "이 매크로의 실행을 허용하면 print() 출력도 AI에 보낼 수 있습니다. 단, return_policy가 strict이면 전송되지 않습니다.")
            : Localization.Loc(
                en: "What this macro prints stays on this computer. With the line “# mcp-return: output” it can be sent to the AI (unless return_policy is strict).", ja: "print() の出力は PC に保存されるだけで、AI アシスタントには渡りません。渡すときは、マクロの先頭に「# mcp-return: output」の行を追加してください (return_policy が strict のときは渡りません)。",
                de: "Die Ausgabe von print() bleibt auf diesem Computer. Mit der Zeile „# mcp-return: output“ kann sie an die KI gesendet werden, außer wenn return_policy auf strict steht.", fr: "La sortie de print() reste sur cet ordinateur. La ligne « # mcp-return: output » permet de la transmettre à l’IA, sauf si return_policy vaut strict.",
                es: "La salida de print() se queda en este equipo. La línea «# mcp-return: output» permite enviarla a la IA, salvo si return_policy tiene el valor strict.", pt: "A saída de print() desta macro fica neste computador. A linha “# mcp-return: output” permite enviá-la à IA, exceto se return_policy for strict.",
                it: "L’output di print() resta su questo computer. La riga «# mcp-return: output» ne consente l’invio all’IA, tranne quando return_policy è impostato su strict.", ru: "Вывод print() остаётся на компьютере. Для передачи ИИ добавьте в начало макроса строку «# mcp-return: output». При return_policy = strict вывод не передаётся.",
                zhHans: "此宏的 print() 输出仅保留在本机。在宏开头加上“# mcp-return: output”一行后，可将输出发送给 AI（return_policy 为 strict 时除外）。", zhHant: "此巨集的 print() 輸出只留在本機。若要傳給 AI，請在巨集開頭加入一行「# mcp-return: output」並重新授權。return_policy 為 strict 時不會傳送。",
                ko: "print() 출력은 이 PC에만 남습니다. 매크로 맨 위에 “# mcp-return: output”을 추가하면 AI에 보낼 수 있습니다. 단, return_policy가 strict이면 전송되지 않습니다.");
    }

    private void List_ItemCheck(object sender, ItemCheckEventArgs e)
    {
        if (loading) return;
        if (e.NewValue == CheckState.Checked && macros[e.Index].Error != null // 理由は notice に出ている
            || !Change(null, (macros[e.Index], e.NewValue == CheckState.Checked), e.Index))
            e.NewValue = e.CurrentValue;
    }

    private void Enable_CheckedChanged(object sender, EventArgs e)
    {
        if (loading || Change(enable.Checked)) return;
        loading = true;
        enable.Checked = !enable.Checked;
        loading = false;
    }

    /// <summary>変えたものだけを保存し、ほかの窓での変更を画面にも映す。書けなければ知らせて false</summary>
    /// <param name="changing">いま印を変えている途中の行 (ItemCheck の中では、その行の印は呼び出し元が決める)</param>
    private bool Change(bool? enabled, (McpMacro Macro, bool Allow)? change = null, int changing = -1)
    {
        try
        {
            var now = MacroApprovals.Change(app.MacroApprovalFile, enabled, change is { } c ? [c] : []);
            loading = true;
            enable.Checked = now.Enabled;
            for (int i = 0; i < macros.Count; i++)
                if (i != changing) list.SetItemChecked(i, macros[i].Error == null && now.Contains(macros[i].Name, macros[i].Sha256));
            loading = false;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) // InvalidDataException: 許可の記録が壊れている (上書きしない)
        {
            notice.Text = Localization.Loc(
                en: "Could not save this choice.", ja: "マクロの許可の設定を保存できませんでした。", de: "Die Auswahl konnte nicht gespeichert werden.", fr: "Impossible d’enregistrer ce choix.",
                // 261220Ch: 訳文を更新。
                es: "No se pudo guardar esta selección.", pt: "Não foi possível salvar esta escolha.", it: "Impossibile salvare questa scelta.", ru: "Не удалось сохранить разрешения на запуск макросов.",
                zhHans: "无法保存本次授权设置。", zhHant: "無法儲存此選擇。", ko: "이 선택을 저장하지 못했습니다.");
            if (e is InvalidDataException) // 261220Cl 追加: 記録が壊れているときは、直し方も伝える (知らせの欄には入らない長さ)
                MessageBox.Show(this, Localization.Loc(
                    en: "The record of the allowed macros is broken, so this choice was not saved. Delete the following file to start over with no macro allowed.", ja: "許可の記録が壊れているため、保存できませんでした。次のファイルを削除すると、何も許可していない状態からやり直せます。",
                    de: "Die Liste der freigegebenen Makros ist beschädigt. Ihre Auswahl wurde nicht gespeichert. Löschen Sie die folgende Datei, um alle Freigaben zurückzusetzen.", fr: "Le fichier des macros autorisées est endommagé. Votre choix n’a pas été enregistré. Supprimez le fichier suivant pour repartir avec une liste d’autorisations vide.",
                    es: "El registro de las macros permitidas está dañado y la selección no se guardó. Elimine el siguiente archivo para empezar de nuevo sin macros permitidas.", pt: "O registro das macros permitidas está danificado e a escolha não foi salva. Exclua o arquivo a seguir para recomeçar sem macros permitidas.",
                    it: "Il registro delle autorizzazioni è danneggiato. La scelta non è stata salvata. Elimina il file seguente per ripartire senza macro autorizzate.", ru: "Список разрешённых макросов повреждён, выбор не сохранён. Удалите указанный файл, чтобы начать заново без разрешённых макросов.",
                    zhHans: "宏授权记录已损坏，本次设置未保存。删除以下文件即可重置授权。重置后，AI 无权运行任何宏。", zhHant: "巨集授權紀錄已損毀，無法儲存這次的選擇。刪除下列檔案後，即可清除所有巨集授權並重新設定。",
                    ko: "매크로 실행 허용 기록이 손상되어 설정을 저장하지 못했습니다. 다음 파일을 삭제하면 허용된 매크로가 없는 상태에서 다시 시작할 수 있습니다.") + "\r\n\r\n" + app.MacroApprovalFile, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private void Help_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(app?.HelpUrl)) return;
        try { Process.Start(new ProcessStartInfo(app.HelpUrl) { UseShellExecute = true }); }
        catch (Win32Exception) { MessageBox.Show(this, app.HelpUrl, Text); }
    }

    private void Close_Click(object sender, EventArgs e) => Close();
}
