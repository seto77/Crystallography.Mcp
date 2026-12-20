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
        loading = true;
        macros = app.Macros();
        var approvals = MacroApprovals.Load(app.MacroApprovalFile);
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
                de: "Noch kann kein gespeichertes Makro erlaubt werden. Schreiben Sie im Makrofenster an den Anfang eines Makros eine Zeile mit „# mcp:“, die der KI sagt, was es tut, geben Sie einen Namen ein und klicken Sie auf Add (bei einem Makro, das schon in der Liste steht, auf Replace). Probieren Sie es dort aus und öffnen Sie dann dieses Fenster erneut. Beispiel:",
                fr: "Aucune macro enregistrée ne peut encore être autorisée. Dans la fenêtre des macros, écrivez en tête d’une macro une ligne commençant par « # mcp: » qui dit à l’IA ce qu’elle fait, saisissez un nom et cliquez sur Add (Replace pour une macro déjà dans la liste). Essayez-la dans cette fenêtre, puis rouvrez celle-ci. Exemple :",
                es: "Todavía no hay ninguna macro guardada que se pueda permitir. En la ventana de macros, escriba al principio de una macro una línea que empiece por «# mcp:» y diga a la IA qué hace, introduzca un nombre y pulse Add (Replace si la macro ya está en la lista). Pruébela allí y vuelva a abrir esta ventana. Ejemplo:",
                pt: "Ainda não há nenhuma macro salva que possa ser permitida. Na janela de macros, escreva no início de uma macro uma linha começando com “# mcp:” que diga à IA o que ela faz, digite um nome e clique em Add (Replace para uma macro que já está na lista). Teste-a lá e abra esta janela novamente. Exemplo:",
                it: "Non c’è ancora nessuna macro salvata che si possa consentire. Nella finestra delle macro, scrivi all’inizio di una macro una riga che cominci con «# mcp:» e dica all’IA che cosa fa, inserisci un nome e premi Add (Replace per una macro già nell’elenco). Provala lì, poi riapri questa finestra. Esempio:",
                ru: "Пока нет сохранённых макросов, которые можно разрешить. В окне макросов добавьте в начало макроса строку, начинающуюся с «# mcp:», которая сообщает ИИ, что он делает, введите имя и нажмите Add (Replace для макроса, который уже есть в списке). Проверьте макрос там, а затем снова откройте это окно. Пример:",
                zhHans: "还没有可以允许的已保存的宏。请在宏窗口中，在宏的开头写一行以“# mcp:”开始的说明（告诉 AI 该宏的作用），输入名称，然后按 Add（列表中已有的宏按 Replace）。先在那里试运行，再重新打开此窗口。例如：",
                zhHant: "還沒有可以允許的已儲存的巨集。請在巨集視窗中，在巨集的開頭寫一行以「# mcp:」開始的說明（告訴 AI 該巨集的作用），輸入名稱，然後按 Add（清單中已有的巨集按 Replace）。先在那裡試執行，再重新開啟此視窗。例如：",
                ko: "허용할 수 있는 저장된 매크로가 아직 없습니다. 매크로 창에서 매크로가 하는 일을 AI에 알려 주는 “# mcp:”로 시작하는 줄을 맨 위에 쓰고, 이름을 입력한 다음 Add(목록에 이미 있는 매크로는 Replace)를 누르세요. 그곳에서 동작을 확인한 뒤 이 창을 다시 여세요. 예:")
                + "\r\n\r\n# mcp: Says hello\r\n# mcp-return: output\r\nprint(\"Hello from my macro\")";
    }

    private void List_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (list.SelectedIndex < 0) return;
        var m = macros[list.SelectedIndex];
        body.Text = m.Body.ReplaceLineEndings("\r\n");
        notice.Text = m.Error != null
            ? Localization.Loc(en: "Cannot be allowed: ", ja: "このマクロの実行は許可できません: ", de: "Kann nicht erlaubt werden: ", fr: "Autorisation impossible : ", es: "No se puede permitir: ", pt: "Não pode ser permitida: ",
                it: "Non può essere consentita: ", ru: "Нельзя разрешить: ", zhHans: "无法允许：", zhHant: "無法允許：", ko: "허용할 수 없음: ") + m.Error
            : m.Header.ReturnsOutput ? Localization.Loc(
                en: "Allowing this macro also allows what it prints to be sent to the AI (unless return_policy is strict).", ja: "このマクロを許可すると、print() の出力も AI アシスタントに渡るようになります (return_policy が strict のときを除く)。",
                de: "Wenn Sie dieses Makro erlauben, darf auch seine Ausgabe (print) an die KI gesendet werden.", fr: "Autoriser cette macro autorise aussi l’envoi à l’IA de ce qu’elle affiche (print).",
                es: "Al permitir esta macro, también permite enviar a la IA lo que imprime (print).", pt: "Ao permitir esta macro, você também permite enviar à IA o que ela imprime (print).",
                it: "Consentendo questa macro, consenti anche di inviare all’IA ciò che stampa (print).", ru: "Разрешая этот макрос, вы разрешаете и отправку его вывода (print) ИИ.",
                zhHans: "允许此宏即同时允许把它用 print 输出的内容发送给 AI。", zhHant: "允許此巨集即同時允許把它用 print 輸出的內容傳送給 AI。", ko: "이 매크로를 허용하면 print로 출력한 내용을 AI로 보내는 것도 허용하게 됩니다.")
            : Localization.Loc(
                en: "What this macro prints stays on this computer. With the line “# mcp-return: output” it can be sent to the AI (unless return_policy is strict).", ja: "print() の出力は PC に保存されるだけで、AI アシスタントには渡りません。渡すときは、マクロの先頭に「# mcp-return: output」の行を追加してください (return_policy が strict のときは渡りません)。",
                de: "Die Ausgabe (print) dieses Makros bleibt auf diesem Computer. Mit der Zeile „# mcp-return: output“ kann sie an die KI gesendet werden (außer bei return_policy strict).", fr: "Ce que cette macro affiche (print) reste sur cet ordinateur. La ligne « # mcp-return: output » permet de l’envoyer à l’IA (sauf si return_policy vaut strict).",
                es: "Lo que imprime esta macro (print) se queda en este equipo. La línea «# mcp-return: output» permite enviarlo a la IA (salvo si return_policy es strict).", pt: "O que esta macro imprime (print) fica neste computador. A linha “# mcp-return: output” permite enviá-lo à IA (exceto se return_policy for strict).",
                it: "Ciò che questa macro stampa (print) resta su questo computer. La riga «# mcp-return: output» consente di inviarlo all’IA (tranne se return_policy è strict).", ru: "Вывод этого макроса (print) остаётся на этом компьютере. Строка «# mcp-return: output» позволяет отправлять его ИИ (кроме случая, когда return_policy равен strict).",
                zhHans: "此宏用 print 输出的内容保留在本机。写上“# mcp-return: output”行后可以发送给 AI（return_policy 为 strict 时除外）。", zhHant: "此巨集用 print 輸出的內容保留在本機。寫上「# mcp-return: output」行後可以傳送給 AI（return_policy 為 strict 時除外）。",
                ko: "이 매크로가 print로 출력한 내용은 이 컴퓨터에 남습니다. “# mcp-return: output” 줄을 쓰면 AI로 보낼 수 있습니다 (return_policy가 strict이면 제외).");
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
                es: "No se pudo guardar esta selección.", pt: "Não foi possível salvar esta escolha.", it: "Impossibile salvare questa scelta.", ru: "Не удалось сохранить этот выбор.",
                zhHans: "无法保存此选择。", zhHant: "無法儲存此選擇。", ko: "이 선택을 저장하지 못했습니다.");
            if (e is InvalidDataException) // 261220Cl 追加: 記録が壊れているときは、直し方も伝える (知らせの欄には入らない長さ)
                MessageBox.Show(this, Localization.Loc(
                    en: "The record of the allowed macros is broken, so this choice was not saved. Delete the following file to start over with no macro allowed.", ja: "許可の記録が壊れているため、保存できませんでした。次のファイルを削除すると、何も許可していない状態からやり直せます。",
                    de: "Die Liste der erlaubten Makros ist beschädigt; die Auswahl wurde nicht gespeichert. Löschen Sie die folgende Datei, um ohne erlaubte Makros neu zu beginnen.", fr: "Le fichier des macros autorisées est endommagé ; ce choix n’a pas été enregistré. Supprimez le fichier suivant pour repartir sans macro autorisée.",
                    es: "El registro de las macros permitidas está dañado y la selección no se guardó. Elimine el siguiente archivo para empezar de nuevo sin macros permitidas.", pt: "O registro das macros permitidas está danificado e a escolha não foi salva. Exclua o arquivo a seguir para recomeçar sem macros permitidas.",
                    it: "Il registro delle macro consentite è danneggiato e la scelta non è stata salvata. Eliminare il file seguente per ricominciare senza macro consentite.", ru: "Список разрешённых макросов повреждён, выбор не сохранён. Удалите указанный файл, чтобы начать заново без разрешённых макросов.",
                    zhHans: "允许的宏的记录已损坏，此选择未保存。删除以下文件后，可从未允许任何宏的状态重新开始。", zhHant: "允許的巨集的記錄已損毀，此選擇未儲存。刪除以下檔案後，可從未允許任何巨集的狀態重新開始。",
                    ko: "허용된 매크로의 기록이 손상되어 이 선택을 저장하지 못했습니다. 다음 파일을 삭제하면 허용된 매크로가 없는 상태에서 다시 시작할 수 있습니다.") + "\r\n\r\n" + app.MacroApprovalFile, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
