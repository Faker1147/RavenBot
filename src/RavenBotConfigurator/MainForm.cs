using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using BigInteger = System.Numerics.BigInteger;
using System.Text;
using System.Windows.Forms;

namespace RavenBotConfigurator
{
    public class KeyOption
    {
        public readonly string Id;
        public readonly string Label;
        public KeyOption(string id, string label) { Id = id; Label = label; }
        public override string ToString() { return Label; }
    }

    public class MainForm : Form
    {
        // Header / game dir
        TextBox txtGameDir;
        Button btnDetect, btnBrowse;
        Label lblGameStatus;
        TabControl tabs;

        // Tab 1: count & side
        CheckBox chkEnabled, chkRespawn, chkNoTicketDrain, chkShowKillMessage;
        ComboBox cboSide;
        NumericUpDown numBotCount, numSquadSize, numRespawnDelay;

        // Tab 2: difficulty & combat
        ComboBox cboSkill;
        NumericUpDown numReactionMin, numReactionMax, numAccuracy, numHeadshot;
        TrackBar tbAccuracy, tbHeadshot;
        NumericUpDown numEngageRange, numMoveSpeed, numHealth, numDamageMult;
        CheckBox chkAlwaysCharge, chkIgnoreFOV, chkCanSprint;

        // Tab 3: weapons & appearance
        ComboBox cboPrimary, cboSecondary, cboGear1, cboGear2, cboGear3, cboSkin;
        TextBox txtCustomNames;
        Button btnRefreshWeapons;
        Label lblWeaponStatus;

        // Tab 4: name prefix, regeneration, player health & movement speed
        TextBox txtNamePrefix;
        TextBox txtPlayerHealth;
        NumericUpDown numHealthRegen, numAmmoRegen, numPlayerHealthRegen, numPlayerAmmoRegen, numPlayerMoveSpeed;

        // Tab 5: hotkeys / files / help
        ComboBox cboToggleKey, cboReloadKey;
        CheckBox chkShowOverlay;
        TextBox txtConfigPath;
        Button btnOpenCfgFolder, btnReloadCfg;

        // Bottom bar
        Button btnSave, btnReloadAll, btnInstallOnly, btnLaunch, btnUninstall;
        Label lblStatus;

        Timer weaponTimer;
        DateTime lastWeaponListWrite = DateTime.MinValue;
        const string Version = "2.5.0";
        bool suppressEvents;

        public MainForm()
        {
            InitializeComponent();
            try { this.Icon = SystemIcons.Application; } catch { }
            string dir = GameLocator.FindGameDir();
            if (dir != null) txtGameDir.Text = dir;
            RefreshWeaponLists();
            LoadConfigIntoUi();
            UpdateGameStatus();

            weaponTimer = new Timer();
            weaponTimer.Interval = 2000;
            weaponTimer.Tick += delegate { PollWeaponListFile(); };
            weaponTimer.Start();
            this.FormClosed += delegate { try { weaponTimer.Stop(); } catch { } };
        }

        void InitializeComponent()
        {
            this.Text = "RavenBot 设置程序 - 单人第三方 AI 人机";
            this.ClientSize = new Size(840, 650);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(244, 246, 249);
            this.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 134);
            this.AutoScaleMode = AutoScaleMode.None;

            // ---------------- Header ----------------
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 54;
            header.BackColor = Color.FromArgb(32, 36, 44);
            this.Controls.Add(header);

            Label title = new Label();
            title.Text = "RavenBot";
            title.ForeColor = Color.White;
            title.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(16, 7);
            header.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "Ravenfield 单人第三方 AI 人机  ·  BepInEx 5 插件  ·  设置程序";
            subtitle.ForeColor = Color.FromArgb(160, 168, 180);
            subtitle.Font = new Font("Microsoft YaHei UI", 9F);
            subtitle.AutoSize = true;
            subtitle.Location = new Point(140, 17);
            header.Controls.Add(subtitle);

            Label ver = new Label();
            ver.Text = "v" + Version;
            ver.ForeColor = Color.FromArgb(120, 200, 160);
            ver.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            ver.AutoSize = true;
            ver.Location = new Point(778, 17);
            header.Controls.Add(ver);

            // ---------------- Game directory ----------------
            GroupBox grpGame = new GroupBox();
            grpGame.Text = "游戏目录与状态";
            grpGame.Location = new Point(12, 60);
            grpGame.Size = new Size(816, 86);
            this.Controls.Add(grpGame);

            Label lblDir = new Label();
            lblDir.Text = "游戏目录";
            lblDir.AutoSize = true;
            lblDir.Location = new Point(12, 27);
            grpGame.Controls.Add(lblDir);

            txtGameDir = new TextBox();
            txtGameDir.Location = new Point(76, 23);
            txtGameDir.Size = new Size(516, 23);
            txtGameDir.TextChanged += delegate { UpdateGameStatus(); };
            grpGame.Controls.Add(txtGameDir);

            btnDetect = new Button();
            btnDetect.Text = "自动检测";
            btnDetect.Location = new Point(604, 21);
            btnDetect.Size = new Size(94, 27);
            btnDetect.Click += delegate
            {
                string d = GameLocator.FindGameDir();
                if (d == null)
                {
                    MessageBox.Show(this, "未自动找到 Ravenfield。请点击「浏览...」手动选择 ravenfield.exe 所在目录。", "RavenBot", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                txtGameDir.Text = d;
                GameLocator.SaveGameDir(d);
                RefreshWeaponLists();
                LoadConfigIntoUi();
                UpdateGameStatus();
            };
            grpGame.Controls.Add(btnDetect);

            btnBrowse = new Button();
            btnBrowse.Text = "浏览...";
            btnBrowse.Location = new Point(704, 21);
            btnBrowse.Size = new Size(94, 27);
            btnBrowse.Click += delegate
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Title = "请选择 Ravenfield 游戏目录中的 ravenfield.exe";
                    ofd.Filter = "Ravenfield (ravenfield.exe)|ravenfield.exe|可执行文件 (*.exe)|*.exe";
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        string d = Path.GetDirectoryName(ofd.FileName);
                        txtGameDir.Text = d;
                        GameLocator.SaveGameDir(d);
                        RefreshWeaponLists();
                        LoadConfigIntoUi();
                        UpdateGameStatus();
                    }
                }
            };
            grpGame.Controls.Add(btnBrowse);

            lblGameStatus = new Label();
            lblGameStatus.Location = new Point(12, 55);
            lblGameStatus.Size = new Size(794, 22);
            lblGameStatus.AutoSize = false;
            lblGameStatus.ForeColor = Color.DimGray;
            grpGame.Controls.Add(lblGameStatus);

            // ---------------- Tabs ----------------
            tabs = new TabControl();
            tabs.Location = new Point(12, 152);
            tabs.Size = new Size(816, 426);
            this.Controls.Add(tabs);

            TabPage tabBasic = new TabPage("数量与阵营");
            tabBasic.UseVisualStyleBackColor = true;
            TabPage tabCombat = new TabPage("难度与战斗");
            tabCombat.UseVisualStyleBackColor = true;
            TabPage tabGear = new TabPage("武器与外观");
            tabGear.UseVisualStyleBackColor = true;
            TabPage tabRecovery = new TabPage("名字与恢复");
            tabRecovery.UseVisualStyleBackColor = true;
            TabPage tabMisc = new TabPage("热键/配置/说明");
            tabMisc.UseVisualStyleBackColor = true;
            tabs.TabPages.Add(tabBasic);
            tabs.TabPages.Add(tabCombat);
            tabs.TabPages.Add(tabGear);
            tabs.TabPages.Add(tabRecovery);
            tabs.TabPages.Add(tabMisc);

            BuildBasicTab(tabBasic);
            BuildCombatTab(tabCombat);
            BuildGearTab(tabGear);
            BuildRecoveryTab(tabRecovery);
            BuildMiscTab(tabMisc);

            // ---------------- Bottom bar ----------------
            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 66;
            bottom.BackColor = Color.FromArgb(234, 237, 242);
            this.Controls.Add(bottom);

            btnSave = new Button();
            btnSave.Text = "保存并安装";
            btnSave.Location = new Point(12, 6);
            btnSave.Size = new Size(132, 34);
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.BackColor = Color.FromArgb(45, 127, 249);
            btnSave.ForeColor = Color.White;
            btnSave.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
            btnSave.Click += delegate { SaveToGame(); };
            bottom.Controls.Add(btnSave);

            btnReloadAll = new Button();
            btnReloadAll.Text = "重读配置";
            btnReloadAll.Location = new Point(152, 6);
            btnReloadAll.Size = new Size(96, 34);
            btnReloadAll.Click += delegate
            {
                LoadConfigIntoUi();
                RefreshWeaponLists();
                SetStatus("已从配置文件重新读取设置。", false);
            };
            bottom.Controls.Add(btnReloadAll);

            btnInstallOnly = new Button();
            btnInstallOnly.Text = "仅安装/更新插件";
            btnInstallOnly.Location = new Point(256, 6);
            btnInstallOnly.Size = new Size(132, 34);
            btnInstallOnly.Click += delegate
            {
                try
                {
                    string dir = CurrentDir();
                    PluginInstaller.Install(dir, true);
                    SetStatus("已安装/更新插件: " + PluginInstaller.PluginPath(dir), false);
                    UpdateGameStatus();
                }
                catch (Exception ex) { ShowError(ex.Message); }
            };
            bottom.Controls.Add(btnInstallOnly);

            btnLaunch = new Button();
            btnLaunch.Text = "启动游戏";
            btnLaunch.Location = new Point(396, 6);
            btnLaunch.Size = new Size(100, 34);
            btnLaunch.Click += delegate { LaunchGame(); };
            bottom.Controls.Add(btnLaunch);

            btnUninstall = new Button();
            btnUninstall.Text = "卸载插件";
            btnUninstall.Location = new Point(504, 6);
            btnUninstall.Size = new Size(96, 34);
            btnUninstall.Click += delegate
            {
                string dir = CurrentDir();
                if (!GameLocator.IsValidGameDir(dir)) { ShowError("请先选择正确的游戏目录。"); return; }
                if (MessageBox.Show(this, "确认要从游戏中删除 RavenBot 插件？\n配置文件 RavenBot.ini 会保留。", "RavenBot",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                bool removed = PluginInstaller.Uninstall(dir);
                SetStatus(removed ? "插件已卸载。" : "没有找到已安装的插件。", false);
                UpdateGameStatus();
            };
            bottom.Controls.Add(btnUninstall);

            lblStatus = new Label();
            lblStatus.Location = new Point(12, 44);
            lblStatus.Size = new Size(816, 18);
            lblStatus.AutoSize = false;
            lblStatus.ForeColor = Color.DimGray;
            lblStatus.Text = "准备就绪。";
            bottom.Controls.Add(lblStatus);
        }

        void BuildBasicTab(TabPage page)
        {
            GroupBox grpBasic = MakeGroup(page, "基础设置", 14, 12, 384, 274);

            chkEnabled = MakeCheck(grpBasic, "启用插件（Enabled）", 18, 28, 340);
            AddLabel(grpBasic, "加入阵营", 20, 66, 100, 22);
            cboSide = new ComboBox();
            cboSide.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSide.Location = new Point(150, 62);
            cboSide.Size = new Size(210, 23);
            cboSide.Items.Add("敌人（加入敌方阵营）");
            cboSide.Items.Add("友军（与玩家同阵营）");
            cboSide.Items.Add("双方（两边同时加入）");
            cboSide.Items.Add("仅红方（RAVEN）");
            cboSide.Items.Add("仅蓝方（EAGLE）");
            cboSide.SelectedIndex = 0;
            grpBasic.Controls.Add(cboSide);

            AddLabel(grpBasic, "每方生成数量（1-200）", 20, 100, 190, 22);
            numBotCount = MakeNum(grpBasic, 220, 96, 90, 1, 200, 0, 1);
            AddLabel(grpBasic, "小队规模（1-6）", 20, 134, 190, 22);
            numSquadSize = MakeNum(grpBasic, 220, 130, 90, 1, 6, 0, 1);

            chkRespawn = MakeCheck(grpBasic, "阵亡后自动续命（Respawn）", 18, 168, 330);
            AddLabel(grpBasic, "复活延迟（秒）", 40, 202, 160, 22);
            numRespawnDelay = MakeNum(grpBasic, 220, 198, 90, 0, 60, 1, 0.5m);
            AddHint(grpBasic, "数量按每个启用阵营分别计算；小队规模决定每次生成或复活的批次人数。", 18, 234, 350, 34);

            GroupBox grpFlags = MakeGroup(page, "对局与提示", 414, 12, 384, 274);
            chkNoTicketDrain = MakeCheck(grpFlags, "机器人阵亡不扣兵力票（NoTicketDrain）", 18, 28, 350);
            AddHint(grpFlags, "勾选后机器人阵亡不会扣除兵力票；取消勾选则按游戏正常规则扣票。", 36, 54, 328, 34);
            chkShowKillMessage = MakeCheck(grpFlags, "显示击杀提示（ShowKillMessage）", 18, 96, 350);
            AddHint(grpFlags, "是否在击杀信息中显示机器人击杀提示。", 36, 122, 328, 24);
            AddHint(grpFlags, "关闭自动续命后，阵亡的机器人仍会占用生成名额，不会补充新机器人。\r\n选择「双方」时，每个阵营都会生成所设置数量的机器人。\r\n提示：单方最多 200 人；人数越多，对 CPU 和帧率影响越大。", 18, 162, 350, 90);

            Panel notice = new Panel();
            notice.Location = new Point(14, 296);
            notice.Size = new Size(784, 96);
            notice.BackColor = Color.FromArgb(255, 248, 225);
            notice.BorderStyle = BorderStyle.FixedSingle;
            page.Controls.Add(notice);
            Label lblNotice = new Label();
            lblNotice.Dock = DockStyle.Fill;
            lblNotice.Padding = new Padding(10, 6, 10, 6);
            lblNotice.TextAlign = ContentAlignment.MiddleLeft;
            lblNotice.BackColor = Color.FromArgb(255, 248, 225);
            lblNotice.ForeColor = Color.FromArgb(120, 80, 0);
            lblNotice.Text = "【仅限单人模式】本插件仅用于 Ravenfield 单人模式（Instant Action / 战役），请勿用于多人联机或任何线上对局。\r\n" +
                "第三方人机会作为真实 AI 士兵加入所选阵营并参与小队作战、寻敌、开火、阵亡与复活，不是自瞄、透视或修改弹道。\r\n" +
                "观察者模式（玩家无阵营）下可选择「仅红方」「仅蓝方」或「双方」；「敌人/友军」需要玩家已加入阵营。";
            notice.Controls.Add(lblNotice);
        }

        void BuildCombatTab(TabPage page)
        {
            GroupBox grpAi = MakeGroup(page, "AI 难度与反应", 14, 12, 384, 368);
            AddLabel(grpAi, "AI 难度等级", 16, 30, 120, 22);
            cboSkill = new ComboBox();
            cboSkill.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSkill.Location = new Point(140, 26);
            cboSkill.Size = new Size(220, 23);
            cboSkill.Items.Add("新手（Beginner）");
            cboSkill.Items.Add("普通（Normal）");
            cboSkill.Items.Add("老兵（Veteran）");
            cboSkill.Items.Add("精英（Elite）");
            cboSkill.SelectedIndex = 1;
            grpAi.Controls.Add(cboSkill);

            AddLabel(grpAi, "最短反应时间（秒）", 16, 68, 170, 22);
            numReactionMin = MakeNum(grpAi, 200, 64, 90, 0, 5, 2, 0.05m);
            AddLabel(grpAi, "最长反应时间（秒）", 16, 102, 170, 22);
            numReactionMax = MakeNum(grpAi, 200, 98, 90, 0, 5, 2, 0.05m);

            AddLabel(grpAi, "射击精度（0-100%）", 16, 136, 170, 22);
            numAccuracy = MakeNum(grpAi, 200, 132, 70, 0, 100, 0, 1);
            AddLabel(grpAi, "%", 274, 136, 20, 22);
            tbAccuracy = new TrackBar();
            tbAccuracy.Location = new Point(16, 160);
            tbAccuracy.Size = new Size(348, 34);
            tbAccuracy.Minimum = 0;
            tbAccuracy.Maximum = 100;
            tbAccuracy.TickFrequency = 10;
            tbAccuracy.SmallChange = 1;
            tbAccuracy.LargeChange = 5;
            grpAi.Controls.Add(tbAccuracy);
            HookPercent(tbAccuracy, numAccuracy);

            AddLabel(grpAi, "爆头率（0-100%）", 16, 200, 170, 22);
            numHeadshot = MakeNum(grpAi, 200, 196, 70, 0, 100, 0, 1);
            AddLabel(grpAi, "%", 274, 200, 20, 22);
            tbHeadshot = new TrackBar();
            tbHeadshot.Location = new Point(16, 224);
            tbHeadshot.Size = new Size(348, 34);
            tbHeadshot.Minimum = 0;
            tbHeadshot.Maximum = 100;
            tbHeadshot.TickFrequency = 10;
            tbHeadshot.SmallChange = 1;
            tbHeadshot.LargeChange = 5;
            grpAi.Controls.Add(tbHeadshot);
            HookPercent(tbHeadshot, numHeadshot);

            AddHint(grpAi, "反应时间：锁定或切换目标后延迟开火的时间区间，每个目标随机取值。\r\n精度：数值越高弹着点越稳定；越低则瞄准漂移越明显。\r\n爆头率：锁定目标时选择瞄准头部的概率（目标坐下或乘车时不会瞄头）。", 16, 266, 352, 90);

            GroupBox grpCombat = MakeGroup(page, "射程、属性与战斗风格", 414, 12, 384, 368);
            AddLabel(grpCombat, "交战/探测射程（米）", 16, 30, 180, 22);
            numEngageRange = MakeNum(grpCombat, 220, 26, 100, 10, 1000, 0, 10);

            AddLabel(grpCombat, "移动速度倍率", 16, 66, 180, 22);
            numMoveSpeed = MakeNum(grpCombat, 220, 62, 100, 0.2m, 3m, 2, 0.05m);

            AddLabel(grpCombat, "生命值", 16, 102, 180, 22);
            numHealth = MakeNum(grpCombat, 220, 98, 100, 10, 2000, 0, 10);

            AddLabel(grpCombat, "伤害倍率", 16, 138, 180, 22);
            numDamageMult = MakeNum(grpCombat, 220, 134, 100, 0.1m, 5m, 2, 0.05m);

            chkAlwaysCharge = MakeCheck(grpCombat, "总是冲锋（AlwaysCharge）", 16, 174, 340);
            chkIgnoreFOV = MakeCheck(grpCombat, "忽略视野限制（IgnoreFOV）", 16, 204, 340);
            chkCanSprint = MakeCheck(grpCombat, "允许冲刺（CanSprint）", 16, 234, 340);
            AddHint(grpCombat, "射程同时用于 AI 探测距离与强制脱离交战：目标超出射程约 10% 后机器人会放弃瞄准/追击。\r\n速度、生命、伤害倍率与勾选项会热重载到存活机器人；当前生命按比例保留。", 16, 278, 352, 76);
        }

        void BuildGearTab(TabPage page)
        {
            GroupBox grpWeapons = MakeGroup(page, "武器槽位", 14, 12, 784, 240);
            string[] labels = new string[] { "主武器", "副武器", "装备 1", "装备 2", "装备 3" };
            cboPrimary = MakeWeaponCombo(grpWeapons, 96, 28, 410);
            cboSecondary = MakeWeaponCombo(grpWeapons, 96, 64, 410);
            cboGear1 = MakeWeaponCombo(grpWeapons, 96, 100, 410);
            cboGear2 = MakeWeaponCombo(grpWeapons, 96, 136, 410);
            cboGear3 = MakeWeaponCombo(grpWeapons, 96, 172, 410);
            ComboBox[] combos = new ComboBox[] { cboPrimary, cboSecondary, cboGear1, cboGear2, cboGear3 };
            for (int i = 0; i < labels.Length; i++)
            {
                AddLabel(grpWeapons, labels[i], 16, 32 + i * 36, 76, 22);
            }

            btnRefreshWeapons = new Button();
            btnRefreshWeapons.Text = "刷新武器/皮肤列表";
            btnRefreshWeapons.Location = new Point(536, 24);
            btnRefreshWeapons.Size = new Size(220, 30);
            btnRefreshWeapons.Click += delegate
            {
                RefreshWeaponLists();
                SetStatus("已刷新武器/皮肤列表。", false);
            };
            grpWeapons.Controls.Add(btnRefreshWeapons);

            AddHint(grpWeapons, "「随机」= 使用游戏 AI 的默认武器选择；「无」= 该槽位不携带武器；也可以直接输入武器名称。", 536, 62, 232, 62);
            lblWeaponStatus = new Label();
            lblWeaponStatus.Location = new Point(536, 128);
            lblWeaponStatus.Size = new Size(232, 92);
            lblWeaponStatus.ForeColor = Color.DimGray;
            lblWeaponStatus.Text = "";
            grpWeapons.Controls.Add(lblWeaponStatus);

            GroupBox grpLook = MakeGroup(page, "名字与外观", 14, 262, 784, 130);
            AddLabel(grpLook, "自定义名字", 16, 32, 82, 22);
            txtCustomNames = new TextBox();
            txtCustomNames.Location = new Point(104, 28);
            txtCustomNames.Size = new Size(648, 23);
            grpLook.Controls.Add(txtCustomNames);
            AddHint(grpLook, "多个名字用逗号或分号分隔（中英文标点均可）；留空则使用游戏随机名字。名字在机器人下次生成/复活时生效。", 104, 56, 648, 22);

            AddLabel(grpLook, "角色皮肤", 16, 90, 82, 22);
            cboSkin = new ComboBox();
            cboSkin.DropDownStyle = ComboBoxStyle.DropDown;
            cboSkin.Location = new Point(104, 86);
            cboSkin.Size = new Size(420, 23);
            cboSkin.Items.Add("默认（按阵营）");
            cboSkin.Text = "默认（按阵营）";
            grpLook.Controls.Add(cboSkin);
            AddHint(grpLook, "默认使用游戏按阵营的皮肤；皮肤名称来自导出列表，可下拉选择或手动输入。", 104, 111, 648, 18);
        }

        void BuildRecoveryTab(TabPage page)
        {
            GroupBox grpName = MakeGroup(page, "机器人名字前缀", 14, 12, 784, 104);
            AddLabel(grpName, "名字前缀", 16, 30, 80, 22);
            txtNamePrefix = new TextBox();
            txtNamePrefix.Location = new Point(104, 26);
            txtNamePrefix.Size = new Size(648, 23);
            txtNamePrefix.MaxLength = 64;
            grpName.Controls.Add(txtNamePrefix);
            AddHint(grpName, "前缀会原样加在每个 RavenBot 机器人名字前面，例如填「[BOT] 」会显示为「[BOT] 原名字」。\r\n对自定义名字和游戏随机名字都生效；留空则只显示原名字，最多 64 个字符。保存后热应用到存活的机器人。", 104, 54, 648, 42);

            GroupBox grpBotRegen = MakeGroup(page, "RavenBot 恢复（0 = 关闭）", 14, 124, 384, 194);
            AddLabel(grpBotRegen, "每秒恢复生命值", 14, 34, 126, 22);
            numHealthRegen = MakeNum(grpBotRegen, 142, 30, 90, 0, 2000, 1, 1);
            AddLabel(grpBotRegen, "点/秒", 236, 34, 50, 22);
            AddLabel(grpBotRegen, "每秒恢复备弹", 14, 74, 126, 22);
            numAmmoRegen = MakeNum(grpBotRegen, 142, 70, 90, 0, 9999, 0, 1);
            AddLabel(grpBotRegen, "发/秒", 236, 74, 50, 22);
            AddHint(grpBotRegen, "仅对 RavenBot 管理的第三方机器人生效。\r\n生命补至其最大生命值；阵亡机器人不会复活。\r\n备弹逐武器补至上限，不改弹匣弹药；无限备弹不处理。", 14, 106, 354, 64);

            GroupBox grpPlayerRegen = MakeGroup(page, "玩家恢复与移动（0 = 关闭恢复）", 414, 124, 384, 194);
            AddLabel(grpPlayerRegen, "每秒恢复生命值", 14, 34, 126, 22);
            numPlayerHealthRegen = MakeNum(grpPlayerRegen, 142, 30, 90, 0, 2000, 1, 1);
            AddLabel(grpPlayerRegen, "点/秒", 236, 34, 50, 22);
            AddLabel(grpPlayerRegen, "每秒恢复备弹", 14, 74, 126, 22);
            numPlayerAmmoRegen = MakeNum(grpPlayerRegen, 142, 70, 90, 0, 9999, 0, 1);
            AddLabel(grpPlayerRegen, "发/秒", 236, 74, 50, 22);
            AddLabel(grpPlayerRegen, "移动速度倍率", 14, 114, 126, 22);
            numPlayerMoveSpeed = MakeNum(grpPlayerRegen, 142, 110, 90, 0.2m, 3m, 2, 0.05m);
            AddLabel(grpPlayerRegen, "倍", 236, 114, 50, 22);
            AddHint(grpPlayerRegen, "仅对本地玩家生效，不影响队友、敌人或原生 AI。\r\n生命/备弹每秒恢复，阵亡时不恢复；备弹逐武器封顶。\r\n移动速度倍率 1 = 原版速度，范围 0.2–3.0。", 14, 142, 354, 48);

            string healthLimit = BotConfig.PlayerHealthMax.ToString(CultureInfo.InvariantCulture);
            GroupBox grpPlayerHealth = MakeGroup(page, "玩家生命值（上限 " + healthLimit + "）", 14, 324, 784, 66);
            AddLabel(grpPlayerHealth, "玩家生命值", 14, 26, 104, 22);
            txtPlayerHealth = new TextBox();
            txtPlayerHealth.Location = new Point(122, 22);
            txtPlayerHealth.Size = new Size(632, 23);
            txtPlayerHealth.MaxLength = 90;
            txtPlayerHealth.Text = "100";
            txtPlayerHealth.KeyPress += delegate(object sender, KeyPressEventArgs e)
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
            };
            grpPlayerHealth.Controls.Add(txtPlayerHealth);
            AddLabel(grpPlayerHealth, "点", 760, 26, 20, 22);
            AddHint(grpPlayerHealth, "默认 100 = 原版基准（保留技能增益），可填 1–90 位整数；受 float 限制实际最高约 3.4×10^38。", 14, 48, 756, 18);
        }

        void BuildMiscTab(TabPage page)
        {
            GroupBox grpKeys = MakeGroup(page, "热键与界面", 14, 12, 300, 152);
            AddLabel(grpKeys, "启用/停用热键", 16, 32, 110, 22);
            cboToggleKey = new ComboBox();
            cboToggleKey.DropDownStyle = ComboBoxStyle.DropDownList;
            cboToggleKey.Location = new Point(132, 28);
            cboToggleKey.Size = new Size(140, 23);
            grpKeys.Controls.Add(cboToggleKey);
            FillKeyCombo(cboToggleKey);

            AddLabel(grpKeys, "配置重载热键", 16, 68, 110, 22);
            cboReloadKey = new ComboBox();
            cboReloadKey.DropDownStyle = ComboBoxStyle.DropDownList;
            cboReloadKey.Location = new Point(132, 64);
            cboReloadKey.Size = new Size(140, 23);
            grpKeys.Controls.Add(cboReloadKey);
            FillKeyCombo(cboReloadKey);

            chkShowOverlay = MakeCheck(grpKeys, "游戏内显示状态条（Overlay）", 16, 106, 272);

            GroupBox grpFiles = MakeGroup(page, "配置文件", 324, 12, 474, 152);
            AddLabel(grpFiles, "配置路径", 14, 30, 70, 22);
            txtConfigPath = new TextBox();
            txtConfigPath.Location = new Point(88, 26);
            txtConfigPath.Size = new Size(372, 23);
            txtConfigPath.ReadOnly = true;
            grpFiles.Controls.Add(txtConfigPath);

            btnOpenCfgFolder = new Button();
            btnOpenCfgFolder.Text = "打开配置文件夹";
            btnOpenCfgFolder.Location = new Point(88, 60);
            btnOpenCfgFolder.Size = new Size(140, 28);
            btnOpenCfgFolder.Click += delegate
            {
                string cfg = txtConfigPath.Text;
                if (string.IsNullOrEmpty(cfg)) { ShowError("请先选择正确的游戏目录。"); return; }
                string d = Path.GetDirectoryName(cfg);
                if (Directory.Exists(d)) Process.Start("explorer.exe", "\"" + d + "\"");
                else ShowError("配置文件夹不存在，请先保存一次配置。");
            };
            grpFiles.Controls.Add(btnOpenCfgFolder);

            btnReloadCfg = new Button();
            btnReloadCfg.Text = "从文件重新读取";
            btnReloadCfg.Location = new Point(236, 60);
            btnReloadCfg.Size = new Size(140, 28);
            btnReloadCfg.Click += delegate
            {
                LoadConfigIntoUi();
                RefreshWeaponLists();
                SetStatus("已从配置文件重新读取设置。", false);
            };
            grpFiles.Controls.Add(btnReloadCfg);

            AddHint(grpFiles, "武器/皮肤列表：BepInEx\\config\\RavenBotWeapons.txt（启动游戏后由插件自动导出）。\r\n保存设置后插件约 0.4 秒内自动热重载，无需重启游戏。", 14, 100, 448, 44);

            GroupBox grpHelp = MakeGroup(page, "使用说明与免责声明", 14, 174, 784, 216);
            TextBox txtHelp = new TextBox();
            txtHelp.Location = new Point(10, 22);
            txtHelp.Size = new Size(764, 184);
            txtHelp.Multiline = true;
            txtHelp.ReadOnly = true;
            txtHelp.ScrollBars = ScrollBars.Vertical;
            txtHelp.BorderStyle = BorderStyle.None;
            txtHelp.BackColor = Color.White;
            txtHelp.Text = "【仅限单人模式】本插件与设置程序仅用于 Ravenfield 单人模式（Instant Action / 战役）。请勿用于多人联机或任何线上对局，由此产生的一切后果由使用者自行承担。\r\n\r\n" +
                "使用步骤：\r\n" +
                "1. 确认上方游戏目录正确（自动检测失败时点击「浏览...」选择 ravenfield.exe 所在目录）。\r\n" +
                "2. 调整参数后点击底部「保存并安装」：写入 BepInEx\\config\\RavenBot.ini，并安装/更新 BepInEx\\plugins\\RavenBot\\RavenBot.dll。\r\n" +
                "3. 启动游戏并进入单人模式（Instant Action / 战役）。进入战斗约 0.75 秒后，第三方 AI 人机会以真实士兵身份编入小队并加入战斗。\r\n" +
                "4. 保存设置后无需重启游戏：插件约 0.4 秒内自动热重载；游戏内按重载键（默认 F9）可立即重载。\r\n" +
                "5. 在「名字与恢复」页可设置机器人名字前缀、RavenBot 和玩家各自的每秒恢复生命值、备弹量、玩家移动速度倍率与玩家生命值（恢复 0 = 关闭，速度 1 = 原版，玩家生命 100 = 原版基准）；保存后同样会热应用。\r\n" +
                "6. 游戏内按开关热键（默认 F8）可随时启用/停用 RavenBot（含人机、玩家生命值、玩家恢复与玩家移速），并移除已生成的机器人。\r\n" +
                "7. 观察者模式（玩家无阵营）下，请在「数量与阵营」选择「仅红方（RAVEN）」「仅蓝方（EAGLE）」或「双方」；「敌人/友军」需要玩家已加入阵营。\r\n\r\n" +
                "说明：反应时间、精度、爆头率、射程、速度、生命值、伤害倍率、名字前缀，以及 RavenBot 和玩家的每秒恢复量、玩家移动速度倍率、玩家生命值可在游戏运行中调整；武器、皮肤与自定义名字在机器人下次生成或复活时生效。武器/皮肤列表来自插件导出的 RavenBotWeapons.txt，首次运行游戏后生成，也可直接在武器/皮肤框中手动输入名称。";
            grpHelp.Controls.Add(txtHelp);
        }

        // ------------------------------------------------------------------
        //  UI helpers
        // ------------------------------------------------------------------
        static GroupBox MakeGroup(Control parent, string text, int x, int y, int w, int h)
        {
            GroupBox g = new GroupBox();
            g.Text = text;
            g.Location = new Point(x, y);
            g.Size = new Size(w, h);
            parent.Controls.Add(g);
            return g;
        }

        static Label AddLabel(Control parent, string text, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.AutoSize = false;
            parent.Controls.Add(l);
            return l;
        }

        static Label AddHint(Control parent, string text, int x, int y, int w, int h)
        {
            Label l = AddLabel(parent, text, x, y, w, h);
            l.ForeColor = Color.DimGray;
            return l;
        }

        static NumericUpDown MakeNum(Control parent, int x, int y, int w, decimal min, decimal max, int decimals, decimal inc)
        {
            NumericUpDown n = new NumericUpDown();
            n.Location = new Point(x, y);
            n.Size = new Size(w, 23);
            n.Minimum = min;
            n.Maximum = max;
            n.DecimalPlaces = decimals;
            n.Increment = inc;
            n.ThousandsSeparator = false;
            parent.Controls.Add(n);
            return n;
        }

        static CheckBox MakeCheck(Control parent, string text, int x, int y, int w)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.Location = new Point(x, y);
            c.Size = new Size(w, 24);
            parent.Controls.Add(c);
            return c;
        }

        static ComboBox MakeWeaponCombo(Control parent, int x, int y, int w)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDown;
            c.Location = new Point(x, y);
            c.Size = new Size(w, 23);
            c.Items.Add("随机");
            c.Items.Add("无");
            c.Text = "随机";
            parent.Controls.Add(c);
            return c;
        }

        static void FillKeyCombo(ComboBox cbo)
        {
            cbo.Items.Clear();
            for (int i = 1; i <= 12; i++) cbo.Items.Add(new KeyOption("F" + i, "F" + i));
            cbo.Items.Add(new KeyOption("Insert", "Insert"));
            cbo.Items.Add(new KeyOption("Home", "Home"));
            cbo.Items.Add(new KeyOption("End", "End"));
            cbo.Items.Add(new KeyOption("PageUp", "PageUp"));
            cbo.Items.Add(new KeyOption("PageDown", "PageDown"));
            cbo.Items.Add(new KeyOption("Delete", "Delete"));
            cbo.Items.Add(new KeyOption("Pause", "Pause"));
            cbo.Items.Add(new KeyOption("ScrollLock", "ScrollLock"));
            cbo.Items.Add(new KeyOption("J", "J"));
            cbo.Items.Add(new KeyOption("K", "K"));
            cbo.Items.Add(new KeyOption("L", "L"));
            cbo.Items.Add(new KeyOption("U", "U"));
            cbo.Items.Add(new KeyOption("I", "I"));
            cbo.Items.Add(new KeyOption("O", "O"));
            cbo.Items.Add(new KeyOption("P", "P"));
        }

        static void SelectKey(ComboBox cbo, string id)
        {
            if (string.IsNullOrEmpty(id)) id = "F8";
            for (int i = 0; i < cbo.Items.Count; i++)
            {
                KeyOption k = cbo.Items[i] as KeyOption;
                if (k != null && k.Id == id) { cbo.SelectedIndex = i; return; }
            }
            KeyOption extra = new KeyOption(id, id);
            cbo.Items.Add(extra);
            cbo.SelectedIndex = cbo.Items.Count - 1;
        }

        static string SelectedKey(ComboBox cbo)
        {
            KeyOption k = cbo.SelectedItem as KeyOption;
            if (k != null) return k.Id;
            return cbo.Text;
        }

        void HookPercent(TrackBar tb, NumericUpDown num)
        {
            tb.Scroll += delegate
            {
                if (suppressEvents) return;
                suppressEvents = true;
                try { num.Value = tb.Value; }
                finally { suppressEvents = false; }
            };
            num.ValueChanged += delegate
            {
                if (suppressEvents) return;
                suppressEvents = true;
                try { tb.Value = (int)num.Value; }
                finally { suppressEvents = false; }
            };
        }

        // ------------------------------------------------------------------
        //  Weapon / skin list
        // ------------------------------------------------------------------
        void RefreshWeaponLists()
        {
            string dir = CurrentDir();
            WeaponListData data = new WeaponListData();
            if (GameLocator.IsValidGameDir(dir))
            {
                data = WeaponListData.Load(PluginInstaller.WeaponsListPath(dir));
            }
            lastWeaponListWrite = data.WriteTimeUtc;

            string tPrimary = cboPrimary.Text;
            string tSecondary = cboSecondary.Text;
            string tGear1 = cboGear1.Text;
            string tGear2 = cboGear2.Text;
            string tGear3 = cboGear3.Text;
            string tSkin = cboSkin.Text;

            FillWeaponCombo(cboPrimary, data.Weapons, tPrimary);
            FillWeaponCombo(cboSecondary, data.Weapons, tSecondary);
            FillWeaponCombo(cboGear1, data.Weapons, tGear1);
            FillWeaponCombo(cboGear2, data.Weapons, tGear2);
            FillWeaponCombo(cboGear3, data.Weapons, tGear3);
            FillSkinCombo(cboSkin, data.Skins, tSkin);

            if (data.FileFound)
            {
                lblWeaponStatus.Text = "已加载 " + data.Weapons.Count + " 个武器、" + data.Skins.Count + " 个皮肤（来自 RavenBotWeapons.txt）。";
                lblWeaponStatus.ForeColor = Color.SeaGreen;
            }
            else
            {
                lblWeaponStatus.Text = "尚未找到 RavenBotWeapons.txt：请先运行一次游戏让插件导出，或直接在输入框中手动输入武器/皮肤名称。";
                lblWeaponStatus.ForeColor = Color.DimGray;
            }
        }

        static void FillWeaponCombo(ComboBox cbo, System.Collections.Generic.List<string> weapons, string currentText)
        {
            string keep = currentText == null ? "" : currentText.Trim();
            if (keep.Length == 0) keep = "随机";
            cbo.BeginUpdate();
            try
            {
                cbo.Items.Clear();
                cbo.Items.Add("随机");
                cbo.Items.Add("无");
                for (int i = 0; i < weapons.Count; i++) cbo.Items.Add(weapons[i]);
            }
            finally { cbo.EndUpdate(); }
            cbo.Text = keep;
        }

        static void FillSkinCombo(ComboBox cbo, System.Collections.Generic.List<string> skins, string currentText)
        {
            string keep = currentText == null ? "" : currentText.Trim();
            if (keep.Length == 0) keep = "默认（按阵营）";
            cbo.BeginUpdate();
            try
            {
                cbo.Items.Clear();
                cbo.Items.Add("默认（按阵营）");
                for (int i = 0; i < skins.Count; i++) cbo.Items.Add(skins[i]);
            }
            finally { cbo.EndUpdate(); }
            cbo.Text = keep;
        }

        void PollWeaponListFile()
        {
            string dir = CurrentDir();
            if (!GameLocator.IsValidGameDir(dir)) return;
            try
            {
                string path = PluginInstaller.WeaponsListPath(dir);
                if (!File.Exists(path))
                {
                    if (lastWeaponListWrite != DateTime.MinValue)
                    {
                        lastWeaponListWrite = DateTime.MinValue;
                        RefreshWeaponLists();
                    }
                    return;
                }
                DateTime w = File.GetLastWriteTimeUtc(path);
                if (w != lastWeaponListWrite) RefreshWeaponLists();
            }
            catch { }
        }

        static string WeaponValueToDisplay(string v)
        {
            v = BotConfig.NormalizeWeaponValue(v);
            if (v.Length == 0) return "随机";
            if (v.Equals("none", StringComparison.OrdinalIgnoreCase)) return "无";
            return v;
        }

        static string DisplayToWeaponValue(string s)
        {
            return BotConfig.NormalizeWeaponValue(s);
        }

        static string SkinValueToDisplay(string v)
        {
            v = BotConfig.NormalizeSkinName(v);
            if (v.Length == 0) return "默认（按阵营）";
            return v;
        }

        static string DisplayToSkinValue(string s)
        {
            return BotConfig.NormalizeSkinName(s);
        }

        // ------------------------------------------------------------------
        //  Config load / collect
        // ------------------------------------------------------------------
        void LoadConfigIntoUi()
        {
            string dir = CurrentDir();
            BotConfig c = new BotConfig();
            string path = GameLocator.IsValidGameDir(dir) ? PluginInstaller.ConfigPath(dir) : null;
            if (path != null && File.Exists(path))
            {
                try { c = BotConfig.Load(path); }
                catch (Exception ex) { SetStatus("读取配置失败，已使用默认值: " + ex.Message, true); }
            }
            BindConfig(c);
            UpdateGameStatus();
        }

        static decimal ClampNum(NumericUpDown n, decimal v)
        {
            if (v < n.Minimum) return n.Minimum;
            if (v > n.Maximum) return n.Maximum;
            return v;
        }

        void BindConfig(BotConfig c)
        {
            suppressEvents = true;
            try
            {
                chkEnabled.Checked = c.Enabled;
                cboSide.SelectedIndex = (int)c.Side;
                numBotCount.Value = ClampNum(numBotCount, c.BotCount);
                numSquadSize.Value = ClampNum(numSquadSize, c.SquadSize);
                chkRespawn.Checked = c.Respawn;
                numRespawnDelay.Value = ClampNum(numRespawnDelay, (decimal)c.RespawnDelay);

                chkNoTicketDrain.Checked = c.NoTicketDrain;
                chkShowKillMessage.Checked = c.ShowKillMessage;

                cboSkill.SelectedIndex = (int)c.Skill;
                numReactionMin.Value = ClampNum(numReactionMin, (decimal)c.ReactionMin);
                numReactionMax.Value = ClampNum(numReactionMax, (decimal)c.ReactionMax);
                int acc = (int)Math.Round((double)c.Accuracy * 100.0);
                if (acc < 0) acc = 0;
                if (acc > 100) acc = 100;
                numAccuracy.Value = acc;
                tbAccuracy.Value = acc;
                int hs = (int)Math.Round((double)c.HeadshotRate * 100.0);
                if (hs < 0) hs = 0;
                if (hs > 100) hs = 100;
                numHeadshot.Value = hs;
                tbHeadshot.Value = hs;

                numEngageRange.Value = ClampNum(numEngageRange, (decimal)c.EngageRange);
                numMoveSpeed.Value = ClampNum(numMoveSpeed, (decimal)c.MoveSpeed);
                numHealth.Value = ClampNum(numHealth, (decimal)c.Health);
                numDamageMult.Value = ClampNum(numDamageMult, (decimal)c.DamageMult);
                chkAlwaysCharge.Checked = c.AlwaysCharge;
                chkIgnoreFOV.Checked = c.IgnoreFOV;
                chkCanSprint.Checked = c.CanSprint;

                cboPrimary.Text = WeaponValueToDisplay(c.WeaponPrimary);
                cboSecondary.Text = WeaponValueToDisplay(c.WeaponSecondary);
                cboGear1.Text = WeaponValueToDisplay(c.WeaponGear1);
                cboGear2.Text = WeaponValueToDisplay(c.WeaponGear2);
                cboGear3.Text = WeaponValueToDisplay(c.WeaponGear3);
                txtCustomNames.Text = c.CustomNames;
                txtNamePrefix.Text = c.NamePrefix ?? "";
                numHealthRegen.Value = ClampNum(numHealthRegen, (decimal)c.HealthRegenPerSecond);
                numAmmoRegen.Value = ClampNum(numAmmoRegen, c.AmmoRegenPerSecond);
                numPlayerHealthRegen.Value = ClampNum(numPlayerHealthRegen, (decimal)c.PlayerHealthRegenPerSecond);
                numPlayerAmmoRegen.Value = ClampNum(numPlayerAmmoRegen, c.PlayerAmmoRegenPerSecond);
                numPlayerMoveSpeed.Value = ClampNum(numPlayerMoveSpeed, (decimal)c.PlayerMoveSpeed);
                txtPlayerHealth.Text = c.PlayerHealth.ToString(CultureInfo.InvariantCulture);
                cboSkin.Text = SkinValueToDisplay(c.SkinName);
                chkShowOverlay.Checked = c.ShowOverlay;
                SelectKey(cboToggleKey, c.ToggleKey);
                SelectKey(cboReloadKey, c.ReloadKey);
            }
            finally
            {
                suppressEvents = false;
            }
        }

        BotConfig CollectConfig()
        {
            BotConfig c = new BotConfig();
            c.Enabled = chkEnabled.Checked;
            c.Side = (BotSide)cboSide.SelectedIndex;
            c.BotCount = (int)numBotCount.Value;
            c.SquadSize = (int)numSquadSize.Value;
            c.Respawn = chkRespawn.Checked;
            c.RespawnDelay = (float)numRespawnDelay.Value;
            c.NoTicketDrain = chkNoTicketDrain.Checked;
            c.ShowKillMessage = chkShowKillMessage.Checked;

            c.Skill = (BotSkill)cboSkill.SelectedIndex;
            c.ReactionMin = (float)numReactionMin.Value;
            c.ReactionMax = (float)numReactionMax.Value;
            c.Accuracy = (float)(numAccuracy.Value / 100m);
            c.HeadshotRate = (float)(numHeadshot.Value / 100m);
            c.EngageRange = (float)numEngageRange.Value;
            c.MoveSpeed = (float)numMoveSpeed.Value;
            c.Health = (float)numHealth.Value;
            c.DamageMult = (float)numDamageMult.Value;
            c.AlwaysCharge = chkAlwaysCharge.Checked;
            c.IgnoreFOV = chkIgnoreFOV.Checked;
            c.CanSprint = chkCanSprint.Checked;

            c.WeaponPrimary = DisplayToWeaponValue(cboPrimary.Text);
            c.WeaponSecondary = DisplayToWeaponValue(cboSecondary.Text);
            c.WeaponGear1 = DisplayToWeaponValue(cboGear1.Text);
            c.WeaponGear2 = DisplayToWeaponValue(cboGear2.Text);
            c.WeaponGear3 = DisplayToWeaponValue(cboGear3.Text);
            c.CustomNames = txtCustomNames.Text.Trim();
            c.NamePrefix = txtNamePrefix.Text;
            c.HealthRegenPerSecond = (float)numHealthRegen.Value;
            c.AmmoRegenPerSecond = (int)numAmmoRegen.Value;
            c.PlayerHealthRegenPerSecond = (float)numPlayerHealthRegen.Value;
            c.PlayerAmmoRegenPerSecond = (int)numPlayerAmmoRegen.Value;
            c.PlayerMoveSpeed = (float)numPlayerMoveSpeed.Value;
            BigInteger playerHealth;
            if (!BotConfig.TryParsePlayerHealth(txtPlayerHealth.Text, out playerHealth)) playerHealth = new BigInteger(100);
            c.PlayerHealth = playerHealth;
            c.SkinName = DisplayToSkinValue(cboSkin.Text);
            c.ShowOverlay = chkShowOverlay.Checked;
            string tk = SelectedKey(cboToggleKey);
            string rk = SelectedKey(cboReloadKey);
            c.ToggleKey = string.IsNullOrEmpty(tk) ? "F8" : tk;
            c.ReloadKey = string.IsNullOrEmpty(rk) ? "F9" : rk;
            c.Sanitize();
            return c;
        }

        // ------------------------------------------------------------------
        //  Actions
        // ------------------------------------------------------------------
        string CurrentDir()
        {
            string d = txtGameDir.Text.Trim();
            if (d.Length > 1) d = d.TrimEnd('\\', '/');
            return d;
        }

        void SetStatus(string text, bool error)
        {
            lblStatus.Text = text;
            lblStatus.ForeColor = error ? Color.Firebrick : Color.DimGray;
        }

        void ShowError(string text)
        {
            MessageBox.Show(this, text, "RavenBot", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void UpdateGameStatus()
        {
            string dir = CurrentDir();
            bool gameOk = GameLocator.IsValidGameDir(dir);
            bool bep = gameOk && PluginInstaller.HasBepInEx(dir);
            Version installed = gameOk ? PluginInstaller.GetInstalledVersion(dir) : null;
            Version embedded = PluginInstaller.GetEmbeddedVersion();

            string text = "游戏: " + (gameOk ? "已找到" : "未找到");
            text += "     BepInEx: " + (bep ? "已安装" : (gameOk ? "未找到" : "未知"));
            if (installed != null)
            {
                text += "     RavenBot 插件: 已安装 v" + installed.ToString(3);
                if (embedded != null && installed != embedded) text += "（可更新到 v" + embedded.ToString(3) + "）";
            }
            else
            {
                text += "     RavenBot 插件: 未安装";
            }
            lblGameStatus.Text = text;

            if (gameOk && bep && installed != null) lblGameStatus.ForeColor = Color.SeaGreen;
            else if (gameOk && bep) lblGameStatus.ForeColor = Color.DarkOrange;
            else lblGameStatus.ForeColor = Color.Firebrick;

            if (txtConfigPath != null) txtConfigPath.Text = gameOk ? PluginInstaller.ConfigPath(dir) : "";
        }

        void SaveToGame()
        {
            string dir = CurrentDir();
            if (!GameLocator.IsValidGameDir(dir))
            {
                ShowError("游戏目录无效：未找到 ravenfield.exe。\r\n请点击「自动检测」或「浏览...」选择正确的游戏目录。");
                return;
            }
            if (!PluginInstaller.HasBepInEx(dir))
            {
                ShowError("游戏目录中未找到 BepInEx。\r\n请先安装 BepInEx 5（或使用包含 BepInEx 的整合包），再保存设置。");
                return;
            }
            BigInteger enteredPlayerHealth;
            if (!BotConfig.TryParsePlayerHealth(txtPlayerHealth.Text, out enteredPlayerHealth))
            {
                ShowError("玩家生命值必须是大于等于 1 的整数（最多 90 位）。");
                txtPlayerHealth.Focus();
                return;
            }
            if (enteredPlayerHealth > BotConfig.PlayerHealthMax)
            {
                ShowError("玩家生命值不能超过上限：\r\n" + BotConfig.PlayerHealthMax.ToString(CultureInfo.InvariantCulture));
                txtPlayerHealth.Focus();
                return;
            }
            try
            {
                BotConfig c = CollectConfig();
                string cfgPath = PluginInstaller.ConfigPath(dir);
                Directory.CreateDirectory(Path.GetDirectoryName(cfgPath));
                string tempPath = cfgPath + ".tmp";
                File.WriteAllText(tempPath, c.Serialize(), new UTF8Encoding(false));
                if (File.Exists(cfgPath))
                {
                    try { File.Replace(tempPath, cfgPath, null); }
                    catch { File.Copy(tempPath, cfgPath, true); try { File.Delete(tempPath); } catch { } }
                }
                else
                {
                    File.Move(tempPath, cfgPath);
                }
                bool wrotePlugin = PluginInstaller.Install(dir, false);
                GameLocator.SaveGameDir(dir);
                UpdateGameStatus();
                string msg = "设置已保存：\n" + cfgPath + "\n\n";
                msg += wrotePlugin ? "插件已安装/更新：" : "插件已是最新版本：";
                msg += "\n" + PluginInstaller.PluginPath(dir) + "\n\n";
                msg += "游戏运行中会自动热重载（约 0.4 秒），无需重启游戏。";
                MessageBox.Show(this, msg, "RavenBot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                SetStatus("已保存配置并安装/更新插件。", false);
            }
            catch (Exception ex)
            {
                ShowError("保存失败：\n" + ex.Message);
            }
        }

        void LaunchGame()
        {
            string dir = CurrentDir();
            if (!GameLocator.IsValidGameDir(dir)) { ShowError("请先选择正确的游戏目录。"); return; }
            if (PluginInstaller.GetInstalledVersion(dir) == null)
            {
                if (MessageBox.Show(this, "插件尚未安装，是否现在保存并安装？", "RavenBot", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    SaveToGame();
                    if (PluginInstaller.GetInstalledVersion(dir) == null) return;
                }
            }
            try
            {
                bool steamRunning = Process.GetProcessesByName("steam").Length > 0;
                if (steamRunning)
                {
                    Process.Start("steam://rungameid/" + GameLocator.SteamAppId);
                }
                else
                {
                    ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(dir, GameLocator.RavenfieldExe));
                    psi.WorkingDirectory = dir;
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                SetStatus("正在启动游戏...（仅限单人模式）", false);
            }
            catch (Exception ex)
            {
                ShowError("启动失败：" + ex.Message);
            }
        }
    }
}
