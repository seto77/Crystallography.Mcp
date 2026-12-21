// 261218Cl 移動: ReciPro/FormMcpSetup.Designer.cs から (本文は不変。名前空間を Crystallography.Mcp に、ReciPro に残る道具から使う型とメンバーを public に、アプリ固有の値を McpApplication に)
using System.Drawing;
using System.Windows.Forms;

namespace Crystallography.Mcp.Setup;

// 261213Ch 追加
partial class FormMcpSetup
{
    private System.ComponentModel.IContainer components;

    // 261213Ch 追加
    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    // 261213Ch 追加
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormMcpSetup));
        toolTip = new ToolTip(components);
        client0 = new Label();
        status0 = new Label();
        add0 = new Button();
        remove0 = new Button();
        client1 = new Label();
        status1 = new Label();
        add1 = new Button();
        remove1 = new Button();
        client2 = new Label();
        status2 = new Label();
        add2 = new Button();
        remove2 = new Button();
        labelChanges = new Label();
        preview = new TextBox();
        notice = new Label();
        cloud = new Label();
        help = new Button();
        macros = new Button(); // 261220Cl 追加
        // apply = new Button(); // 261221Cl 変更前 (作者の指示 12-21: 「登録」「解除」で即時に保存するので「適用」のボタンをなくした)
        close = new Button();
        SuspendLayout();
        // client0
        client0.Name = "client0";
        client0.Location = new Point(8, 6); // 261217Cl 変更 旧 (18, 14)
        client0.Size = new Size(146, 23); // 261220Cl 変更 旧 (104, 23)
        client0.TextAlign = ContentAlignment.MiddleLeft;
        resources.ApplyResources(client0, "client0");
        Controls.Add(client0);
        // status0
        status0.Name = "status0";
        status0.Location = new Point(156, 6); // 261220Cl 変更 旧 (114, 6)
        status0.Size = new Size(188, 23); // 261220Cl 変更 旧 (194, 23)
        status0.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(status0);
        // add0
        add0.Name = "add0";
        add0.Location = new Point(346, 6); // 261220Cl 変更 旧 (310, 6)
        add0.Size = new Size(86, 23); // 261217Cl 変更 旧 (138, 33)
        resources.ApplyResources(add0, "add0");
        toolTip.SetToolTip(add0, resources.GetString("add0.ToolTip"));
        add0.TabIndex = 3;
        add0.Enabled = false;
        add0.Click += Preview_Click;
        Controls.Add(add0);
        // remove0
        remove0.Name = "remove0";
        remove0.Location = new Point(436, 6); // 261220Cl 変更 旧 (400, 6)
        remove0.Size = new Size(86, 23); // 261217Cl 変更 旧 (138, 33)
        resources.ApplyResources(remove0, "remove0");
        toolTip.SetToolTip(remove0, resources.GetString("remove0.ToolTip"));
        remove0.TabIndex = 4;
        remove0.Enabled = false;
        remove0.Click += Preview_Click;
        Controls.Add(remove0);
        // client1
        client1.Name = "client1";
        client1.Location = new Point(8, 32); // 261217Cl 変更 旧 (18, 53)
        client1.Size = new Size(146, 23); // 261220Cl 変更 旧 (104, 23)
        client1.TextAlign = ContentAlignment.MiddleLeft;
        resources.ApplyResources(client1, "client1");
        Controls.Add(client1);
        // status1
        status1.Name = "status1";
        status1.Location = new Point(156, 32); // 261220Cl 変更 旧 (114, 32)
        status1.Size = new Size(188, 23); // 261220Cl 変更 旧 (194, 23)
        status1.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(status1);
        // add1
        add1.Name = "add1";
        add1.Location = new Point(346, 32); // 261220Cl 変更 旧 (310, 32)
        add1.Size = new Size(86, 23); // 261217Cl 変更 旧 (138, 33)
        resources.ApplyResources(add1, "add1");
        toolTip.SetToolTip(add1, resources.GetString("add1.ToolTip"));
        add1.TabIndex = 7;
        add1.Enabled = false;
        add1.Click += Preview_Click;
        Controls.Add(add1);
        // remove1
        remove1.Name = "remove1";
        remove1.Location = new Point(436, 32); // 261220Cl 変更 旧 (400, 32)
        remove1.Size = new Size(86, 23); // 261217Cl 変更 旧 (138, 33)
        resources.ApplyResources(remove1, "remove1");
        toolTip.SetToolTip(remove1, resources.GetString("remove1.ToolTip"));
        remove1.TabIndex = 8;
        remove1.Enabled = false;
        remove1.Click += Preview_Click;
        Controls.Add(remove1);
        // client2
        client2.Name = "client2";
        client2.Location = new Point(8, 58); // 261217Cl 変更 旧 (18, 92)
        client2.Size = new Size(146, 23); // 261220Cl 変更 旧 (104, 23)
        client2.TextAlign = ContentAlignment.MiddleLeft;
        resources.ApplyResources(client2, "client2");
        Controls.Add(client2);
        // status2
        status2.Name = "status2";
        status2.Location = new Point(156, 58); // 261220Cl 変更 旧 (114, 58)
        status2.Size = new Size(188, 23); // 261220Cl 変更 旧 (194, 23)
        status2.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(status2);
        // add2
        add2.Name = "add2";
        add2.Location = new Point(346, 58); // 261220Cl 変更 旧 (310, 58)
        add2.Size = new Size(86, 23); // 261217Cl 変更 旧 (138, 33)
        resources.ApplyResources(add2, "add2");
        toolTip.SetToolTip(add2, resources.GetString("add2.ToolTip"));
        add2.TabIndex = 11;
        add2.Enabled = false;
        add2.Click += Preview_Click;
        Controls.Add(add2);
        // remove2
        remove2.Name = "remove2";
        remove2.Location = new Point(436, 58); // 261220Cl 変更 旧 (400, 58)
        remove2.Size = new Size(86, 23); // 261217Cl 変更 旧 (138, 33)
        resources.ApplyResources(remove2, "remove2");
        toolTip.SetToolTip(remove2, resources.GetString("remove2.ToolTip"));
        remove2.TabIndex = 12;
        remove2.Enabled = false;
        remove2.Click += Preview_Click;
        Controls.Add(remove2);
        // labelChanges
        labelChanges.Name = "labelChanges";
        labelChanges.Location = new Point(8, 86); // 261217Cl 変更 旧 (18, 135)
        labelChanges.Size = new Size(514, 16); // 261220Cl 変更 旧 (478, 16)
        labelChanges.TextAlign = ContentAlignment.MiddleLeft;
        resources.ApplyResources(labelChanges, "labelChanges");
        Controls.Add(labelChanges);
        // preview
        preview.Name = "preview";
        preview.Location = new Point(8, 103); // 261217Cl 変更 旧 (20, 164)
        preview.Size = new Size(514, 106); // 261220Cl 変更 旧 (478, 88)
        toolTip.SetToolTip(preview, resources.GetString("preview.ToolTip"));
        preview.TabIndex = 14;
        preview.Multiline = true;
        preview.ReadOnly = true;
        preview.ScrollBars = ScrollBars.Vertical;
        resources.ApplyResources(preview, "preview");
        Controls.Add(preview);
        // notice
        notice.Name = "notice";
        notice.Location = new Point(8, 212); // 261220Cl 変更 旧 (8, 194)
        notice.Size = new Size(514, 38); // 261220Cl 変更 旧 (478, 38)
        notice.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(notice);
        // cloud
        cloud.Name = "cloud";
        cloud.Location = new Point(8, 250); // 261220Cl 変更 旧 (8, 232)
        cloud.Size = new Size(514, 16); // 261220Cl 変更 旧 (478, 16)
        cloud.TextAlign = ContentAlignment.MiddleLeft;
        resources.ApplyResources(cloud, "cloud");
        Controls.Add(cloud);
        // help
        help.Name = "help";
        help.Location = new Point(8, 270); // 261220Cl 変更 旧 (8, 252)
        help.Size = new Size(86, 25); // 261217Cl 変更 旧 (138, 34)
        resources.ApplyResources(help, "help");
        toolTip.SetToolTip(help, resources.GetString("help.ToolTip"));
        help.TabIndex = 17;
        help.Click += Help_Click;
        Controls.Add(help);
        // macros (261220Cl 追加: AI から実行してよいマクロを選ぶ窓を開く。マクロを渡さないアプリでは隠す)
        macros.Name = "macros";
        macros.Location = new Point(98, 270);
        macros.Size = new Size(86, 25);
        resources.ApplyResources(macros, "macros");
        toolTip.SetToolTip(macros, resources.GetString("macros.ToolTip"));
        macros.TabIndex = 18;
        macros.Click += Macros_Click;
        Controls.Add(macros);
        // apply // 261221Cl 変更前 (10 行: 「適用」のボタンをなくした)
        // apply.Name = "apply";
        // apply.Location = new Point(346, 270); // 261220Cl 変更 旧 (310, 252)
        // apply.Size = new Size(86, 25); // 261217Cl 変更 旧 (138, 34)
        // resources.ApplyResources(apply, "apply");
        // toolTip.SetToolTip(apply, resources.GetString("apply.ToolTip"));
        // apply.TabIndex = 19; // 261220Cl 変更 旧 18
        // apply.Enabled = false;
        // apply.Click += Apply_Click;
        // Controls.Add(apply);
        // close
        close.Name = "close";
        close.Location = new Point(436, 270); // 261220Cl 変更 旧 (400, 252)
        close.Size = new Size(86, 25); // 261217Cl 変更 旧 (138, 34)
        resources.ApplyResources(close, "close");
        toolTip.SetToolTip(close, resources.GetString("close.ToolTip"));
        close.TabIndex = 20; // 261220Cl 変更 旧 19
        close.DialogResult = DialogResult.Cancel;
        close.Click += Close_Click;
        Controls.Add(close);
        // FormMcpSetup
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(530, 301); // 261220Cl 変更 旧 (494, 283): Claude の 2 つを 1 行にまとめ、書き換えるファイルを 2 つ並べるので、名前と変更内容の欄を広げた。261217Cl 変更 旧 (750, 426)。作者「スカスカで逆に見にくい。ぎゅっと小さく」。案内の欄はポータブル版の OneDrive の一文で 2 行になる
        CancelButton = close;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FormMcpSetup";
        StartPosition = FormStartPosition.CenterScreen;
        resources.ApplyResources(this, "$this");
        ResumeLayout(false);
        PerformLayout();
    }

    private ToolTip toolTip;
    private Label client0;
    private Label status0;
    private Button add0;
    private Button remove0;
    private Label client1;
    private Label status1;
    private Button add1;
    private Button remove1;
    private Label client2;
    private Label status2;
    private Button add2;
    private Button remove2;
    private Label labelChanges;
    private TextBox preview;
    private Label notice;
    private Label cloud;
    private Button help;
    private Button macros; // 261220Cl 追加
    // private Button apply; // 261221Cl 変更前
    private Button close;
}
