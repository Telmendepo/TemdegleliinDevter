namespace TemdegleliinDevter;

partial class MainForm
{
    private MenuStrip menu = null!;
    private ToolStripMenuItem menuFile = null!, menuEdit = null!, menuView = null!, menuWeb = null!, menuWindow = null!, menuHelp = null!, menuOther = null!;
    private ToolStrip toolbar = null!;
    private TabControl tabs = null!;
    private StatusStrip status = null!;
    private ToolStripStatusLabel readyLabel = null!, positionLabel = null!;

    private void InitializeComponent()
    {
        menu = new MenuStrip();
        menuFile = new ToolStripMenuItem("Файл");
        menuEdit = new ToolStripMenuItem("Засвар");
        menuView = new ToolStripMenuItem("Үзэх");
        menuWeb = new ToolStripMenuItem("Вэб Апп");
        menuWindow = new ToolStripMenuItem("Цонх");
        menuHelp = new ToolStripMenuItem("Тусламж");
        menuOther = new ToolStripMenuItem("Бусад");
        toolbar = new ToolStrip();
        tabs = new TabControl();
        status = new StatusStrip();
        readyLabel = new ToolStripStatusLabel("Ready");
        positionLabel = new ToolStripStatusLabel("Мөр: 1  Багана: 1  Line: 1");
        SuspendLayout();
        menu.Items.AddRange(new ToolStripItem[] { menuFile, menuEdit, menuView, menuWeb, menuWindow, menuHelp, menuOther });
        menu.Dock = DockStyle.Top;
        toolbar.Dock = DockStyle.Top;
        toolbar.GripStyle = ToolStripGripStyle.Hidden;
        tabs.Dock = DockStyle.Fill;
        status.Dock = DockStyle.Bottom;
        readyLabel.Spring = true;
        readyLabel.TextAlign = ContentAlignment.MiddleLeft;
        status.Items.AddRange(new ToolStripItem[] { readyLabel, positionLabel });
        Controls.Add(tabs);
        Controls.Add(status);
        Controls.Add(toolbar);
        Controls.Add(menu);
        MainMenuStrip = menu;
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(1040, 640);
        MinimumSize = new Size(680, 400);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Тэмдэглэлийн дэвтэр";
        ResumeLayout(false);
        PerformLayout();
    }
}
