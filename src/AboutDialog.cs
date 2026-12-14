using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

internal sealed class AboutDialog : Form
{
    public AboutDialog()
    {
        var assembly = typeof(AboutDialog).Assembly;
        string product = assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? "WinScrcpy";
        string version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version.ToString(3);
        string copyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright;

        string meta = string.IsNullOrWhiteSpace(copyright) ? "MIT License" : $"{copyright}  ·  MIT License";

        SuspendLayout();
        Text = "关于 " + product;
        UiTheme.ApplyWindowIcon(this);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ShowInTaskbar = MaximizeBox = MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = UiTheme.SurfaceBg;
        Font = UiTheme.BodyFont;

        var layout = new TableLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2, RowCount = 4, Padding = new Padding(22, 20, 22, 16)
        };
        var logo = new Panel { Size = new Size(48, 48), Margin = new Padding(0, 3, 16, 0), Anchor = AnchorStyles.Top };
        logo.Paint += (_, e) =>
        {
            if (Icon == null || logo.ClientSize.Width <= 0 || logo.ClientSize.Height <= 0) return;
            using var sized = new Icon(Icon, logo.ClientSize);
            e.Graphics.DrawIcon(sized, logo.ClientRectangle);
        };
        layout.Controls.Add(logo, 0, 0);
        layout.SetRowSpan(logo, 3);

        void AddLine(string text, Font font, Color color, int row)
        {
            layout.Controls.Add(new Label
            {
                AutoSize = true, Text = text, Font = font, ForeColor = color,
                Margin = new Padding(0, 0, 0, 5), UseMnemonic = false
            }, 1, row);
        }
        AddLine($"{product}  v{version}", UiTheme.TitleFont, UiTheme.TextPrimary, 0);
        AddLine("Windows 上的 scrcpy 投屏与无线 ADB 工具", UiTheme.SubFont, UiTheme.TextPrimary, 1);
        AddLine(meta, UiTheme.SubFont, UiTheme.TextSecondary, 2);

        Button ok = UiTheme.MakePrimaryButton("确定");
        ok.Anchor = AnchorStyles.Right;
        ok.Margin = new Padding(0, 14, 0, 0);
        ok.DialogResult = DialogResult.OK;
        layout.Controls.Add(ok, 1, 3);
        AcceptButton = CancelButton = ok;
        Controls.Add(layout);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Load += delegate { UiTheme.CenterOnOwner(this); };
        ResumeLayout(true);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        UiTheme.PrepareDialogHandle(this);
        base.OnHandleCreated(e);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        UiTheme.RevealDialog(this);
    }
}
