using System.Drawing;
using System.Windows.Forms;

namespace Crystallography.Mcp.Setup;

// 261220Cl 追加
partial class FormMcpMacros
{
    private System.ComponentModel.IContainer components;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormMcpMacros));
        toolTip = new ToolTip(components);
        enable = new CheckBox();
        list = new CheckedListBox();
        labelBody = new Label();
        body = new TextBox();
        notice = new Label();
        risk = new Label();
        help = new Button();
        close = new Button();
        SuspendLayout();
        // enable
        enable.Name = "enable";
        enable.Location = new Point(10, 6);
        enable.Size = new Size(476, 22);
        enable.TabIndex = 0;
        resources.ApplyResources(enable, "enable");
        toolTip.SetToolTip(enable, resources.GetString("enable.ToolTip"));
        enable.CheckedChanged += Enable_CheckedChanged;
        Controls.Add(enable);
        // list
        list.Name = "list";
        list.Location = new Point(8, 30);
        list.Size = new Size(478, 94);
        list.TabIndex = 1;
        list.IntegralHeight = false;
        list.HorizontalScrollbar = true;
        toolTip.SetToolTip(list, resources.GetString("list.ToolTip"));
        list.SelectedIndexChanged += List_SelectedIndexChanged;
        list.ItemCheck += List_ItemCheck;
        Controls.Add(list);
        // labelBody
        labelBody.Name = "labelBody";
        labelBody.Location = new Point(8, 128);
        labelBody.Size = new Size(478, 16);
        labelBody.TextAlign = ContentAlignment.MiddleLeft;
        resources.ApplyResources(labelBody, "labelBody");
        Controls.Add(labelBody);
        // body
        body.Name = "body";
        body.Location = new Point(8, 145);
        body.Size = new Size(478, 136); // 261220Cl 変更: 旧 150 (下の案内を 3 行にする)
        body.TabIndex = 2;
        body.Multiline = true;
        body.ReadOnly = true;
        body.ScrollBars = ScrollBars.Vertical;
        body.MaxLength = 0;
        toolTip.SetToolTip(body, resources.GetString("body.ToolTip"));
        Controls.Add(body);
        // notice
        notice.Name = "notice";
        notice.Location = new Point(8, 284); // 261220Cl 変更: 旧 (8, 298)、高さ 34 (return_policy の条件を足した案内が、ロシア語で 3 行になる)
        notice.Size = new Size(478, 48);
        notice.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(notice);
        // risk
        risk.Name = "risk";
        risk.Location = new Point(8, 334);
        risk.Size = new Size(478, 82);
        risk.TextAlign = ContentAlignment.MiddleLeft;
        resources.ApplyResources(risk, "risk");
        Controls.Add(risk);
        // help
        help.Name = "help";
        help.Location = new Point(8, 420);
        help.Size = new Size(86, 25);
        help.TabIndex = 3;
        resources.ApplyResources(help, "help");
        toolTip.SetToolTip(help, resources.GetString("help.ToolTip"));
        help.Click += Help_Click;
        Controls.Add(help);
        // close
        close.Name = "close";
        close.Location = new Point(400, 420);
        close.Size = new Size(86, 25);
        close.TabIndex = 4;
        close.DialogResult = DialogResult.Cancel;
        resources.ApplyResources(close, "close");
        toolTip.SetToolTip(close, resources.GetString("close.ToolTip"));
        close.Click += Close_Click;
        Controls.Add(close);
        // FormMcpMacros
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(494, 451);
        CancelButton = close;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FormMcpMacros";
        StartPosition = FormStartPosition.CenterParent;
        resources.ApplyResources(this, "$this");
        ResumeLayout(false);
        PerformLayout();
    }

    private ToolTip toolTip;
    private CheckBox enable;
    private CheckedListBox list;
    private Label labelBody;
    private TextBox body;
    private Label notice;
    private Label risk;
    private Button help;
    private Button close;
}
