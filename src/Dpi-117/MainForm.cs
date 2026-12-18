using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net;

namespace Dpi117;

public sealed class MainForm : Form
{
    private static readonly DpiPreset[] AutoDetectOrder =
    [
        DpiPreset.TurkiyeVarsayilan,
        DpiPreset.TurkiyeMod9,
        DpiPreset.SuperonlineTtl3,
        DpiPreset.AgresifCiftParcalama,
        DpiPreset.SadeceTersParcalama
    ];

    private readonly DpiEngine _engine = new();
    private readonly DiagnosticLogger _diagLogger = new();
    private readonly AppUserSettings _userSettings;
    private readonly List<AppTheme> _themes;
    private readonly System.Windows.Forms.Timer _statsTimer;
    private readonly CancellationTokenSource _formCts = new();

    private readonly List<Label> _primaryLabels = [];
    private readonly List<Label> _secondaryLabels = [];
    private readonly List<Label> _mutedLabels = [];
    private readonly List<Label> _cardPrimaryLabels = [];
    private readonly List<Label> _cardSecondaryLabels = [];
    private readonly List<Label> _cardMutedLabels = [];

    private readonly Label _lblTitle;
    private readonly Label _lblSub;
    private readonly FluentStatusBadge _statusBadge;
    private readonly FluentTabBar _tabBar;

    // Tab 1: Genel (Everyday user)
    private readonly FluentCanvasPanel _panelSimple;
    private readonly FluentCard _heroCard;
    private readonly FluentShieldIcon _shieldIcon;
    private readonly Label _lblSimpleHeroTitle;
    private readonly Label _lblSimpleHeroSub;
    private readonly FluentButton _btnToggle;
    private readonly FluentCard _quickCard;
    private readonly Label _lblQuickCap;
    private readonly Label _lblSimpleStatusLine;
    private readonly FluentButton _btnSimpleAutoDetect;
    private readonly FluentButton _btnSimpleTest;
    private readonly FluentCard _helpCard;
    private readonly FluentButton _btnSimpleGuide;
    private readonly FluentButton _btnGoAdvanced;

    // Tab 2: Gelişmiş (Power user)
    private readonly FluentCanvasPanel _panelAdvanced;
    private readonly FluentMetricTile _tileTls;
    private readonly FluentMetricTile _tileDns;
    private readonly FluentMetricTile _tileRst;
    private readonly FluentMetricTile _tileQuic;
    private readonly FluentCard _advSettingsCard;
    private readonly Label _lblAdvCap;
    private readonly Label _lblPreset;
    private readonly FluentDropdown _cmbPreset;
    private readonly Label _lblDns;
    private readonly FluentDropdown _cmbDns;
    private readonly Label _lblTheme;
    private readonly FluentDropdown _cmbTheme;
    private readonly Panel _advDivider;
    private readonly FluentToggleSwitch _swDnsBypass;
    private readonly FluentToggleSwitch _swBlockQuic;
    private readonly FluentToggleSwitch _swMinimizeToTray;
    private readonly List<(Label Title, Label Desc, FluentToggleSwitch Switch)> _advToggleRows = [];
    private readonly FluentButton _btnCleanDriver;
    private readonly FluentButton _btnAdvTest;
    private readonly FluentButton _btnAdvAuto;
    private readonly FluentButton _btnOpenLog;
    private readonly FluentCard _logCard;
    private readonly Label _lblLogCap;
    private readonly Panel _logFrame;
    private readonly TextBox _txtLog;

    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _trayToggleItem;
    private readonly Icon _iconRunning;
    private readonly Icon _iconStopped;

    private bool _isInitializingUi = true;
    private bool _controlsReady;
    private bool _isScanning;
    private bool _isTesting;
    private bool _isExiting;

    public MainForm()
    {
        _userSettings = SettingsStore.Load();
        _themes = ThemeManager.LoadAllThemes();
        AppTheme initialTheme = ThemeManager.FindByName(_themes, _userSettings.ThemeName);
        FluentColors.Apply(initialTheme);

        Text = "Dpi-117";
        ClientSize = new Size(620, 720);
        MinimumSize = new Size(580, 680);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = FluentColors.CanvasBg;
        ForeColor = FluentColors.TextPrimary;
        Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9.5f, FontStyle.Regular);
        DoubleBuffered = true;

        _iconRunning = CreateCircleIcon(FluentColors.SuccessGreen);
        _iconStopped = CreateCircleIcon(FluentColors.DangerRed);
        Icon = _iconStopped;

        // === Persistent Top Chrome ===
        _lblTitle = new Label
        {
            Text = "Dpi-117",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Display", 16f, FontStyle.Bold),
            Location = new Point(20, 10),
            AutoSize = true
        };
        _primaryLabels.Add(_lblTitle);

        _lblSub = new Label
        {
            Text = "Tek tıkla güvenli erişim",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.75f, FontStyle.Regular),
            Location = new Point(21, 46),
            AutoSize = true
        };
        _mutedLabels.Add(_lblSub);

        _statusBadge = new FluentStatusBadge
        {
            Location = new Point(476, 18),
            Size = new Size(124, 28),
            State = FluentVisualState.Stopped
        };

        _tabBar = new FluentTabBar
        {
            Location = new Point(20, 74),
            Size = new Size(580, 36),
            Tabs = ["Genel", "Gelişmiş"],
            SelectedIndex = 0
        };
        _tabBar.SelectedIndexChanged += (_, _) => SwitchSection(_tabBar.SelectedIndex);

        // === Tab 1: Genel (Everyday User View) ===
        _panelSimple = new FluentCanvasPanel
        {
            Location = new Point(20, 122),
            Size = new Size(580, 582),
            Visible = true
        };

        _heroCard = new FluentCard
        {
            Location = new Point(0, 0),
            Size = new Size(580, 260)
        };

        _shieldIcon = new FluentShieldIcon
        {
            Location = new Point(258, 30),
            Size = new Size(64, 64),
            State = FluentVisualState.Stopped
        };

        _lblSimpleHeroTitle = new Label
        {
            Text = "Koruma Kapalı",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Display", 12.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(20, 106),
            Size = new Size(540, 28)
        };
        _cardPrimaryLabels.Add(_lblSimpleHeroTitle);

        _lblSimpleHeroSub = new Label
        {
            Text = "Bağlantıyı başlatmak için butona basın",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9f, FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true,
            Location = new Point(20, 136),
            Size = new Size(540, 22)
        };
        _cardSecondaryLabels.Add(_lblSimpleHeroSub);

        _btnToggle = new FluentButton
        {
            Text = "BAŞLAT",
            Kind = FluentButtonKind.Accent,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 10.5f, FontStyle.Bold),
            Location = new Point(160, 178),
            Size = new Size(260, 46)
        };
        _btnToggle.Click += OnToggleClick;

        _heroCard.Controls.AddRange([_shieldIcon, _lblSimpleHeroTitle, _lblSimpleHeroSub, _btnToggle]);

        _quickCard = new FluentCard
        {
            Location = new Point(0, 272),
            Size = new Size(580, 140)
        };

        _lblQuickCap = new Label
        {
            Text = "DURUM VE KONTROL",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8f, FontStyle.Bold),
            Location = new Point(18, 14),
            AutoSize = true
        };
        _cardMutedLabels.Add(_lblQuickCap);

        _lblSimpleStatusLine = new Label
        {
            Text = "Hazır — Başlatıp bağlantınızı kontrol edebilirsiniz.",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9f, FontStyle.Regular),
            AutoEllipsis = true,
            Location = new Point(18, 38),
            Size = new Size(544, 22)
        };
        _cardSecondaryLabels.Add(_lblSimpleStatusLine);

        _btnSimpleAutoDetect = new FluentButton
        {
            Text = "En İyi Ayarı Bul",
            Kind = FluentButtonKind.Secondary,
            Location = new Point(18, 76),
            Size = new Size(266, 42)
        };
        _btnSimpleAutoDetect.Click += OnAutoDetectClick;

        _btnSimpleTest = new FluentButton
        {
            Text = "Bağlantıyı Kontrol Et",
            Kind = FluentButtonKind.Secondary,
            Location = new Point(296, 76),
            Size = new Size(266, 42)
        };
        _btnSimpleTest.Click += OnTestConnectionClick;

        _quickCard.Controls.AddRange([_lblQuickCap, _lblSimpleStatusLine, _btnSimpleAutoDetect, _btnSimpleTest]);

        _helpCard = new FluentCard
        {
            Location = new Point(0, 424),
            Size = new Size(580, 58)
        };

        _btnSimpleGuide = new FluentButton
        {
            Text = "Sorun Rehberi",
            Kind = FluentButtonKind.Subtle,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(18, 12),
            Size = new Size(266, 34)
        };
        _btnSimpleGuide.Click += (_, _) => OpenSupportFile("SORUN_GIDERME.md", createIfMissing: false);

        _btnGoAdvanced = new FluentButton
        {
            Text = "Gelişmiş →",
            Kind = FluentButtonKind.Subtle,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(296, 12),
            Size = new Size(266, 34)
        };
        _btnGoAdvanced.Click += (_, _) => _tabBar.SelectedIndex = 1;

        _helpCard.Controls.AddRange([_btnSimpleGuide, _btnGoAdvanced]);
        _panelSimple.Controls.AddRange([_heroCard, _quickCard, _helpCard]);

        // === Tab 2: Gelişmiş (Advanced / Technical View) ===
        _panelAdvanced = new FluentCanvasPanel
        {
            Location = new Point(20, 122),
            Size = new Size(580, 582),
            Visible = false
        };

        _tileTls = new FluentMetricTile
        {
            Location = new Point(0, 0),
            Size = new Size(137, 66),
            LabelText = "TLS",
            ValueText = "0",
            AccentColor = FluentColors.AccentBlue
        };
        _tileDns = new FluentMetricTile
        {
            Location = new Point(147, 0),
            Size = new Size(137, 66),
            LabelText = "DNS",
            ValueText = "0",
            AccentColor = FluentColors.SuccessGreen
        };
        _tileRst = new FluentMetricTile
        {
            Location = new Point(294, 0),
            Size = new Size(137, 66),
            LabelText = "RST",
            ValueText = "0",
            AccentColor = FluentColors.WarningAmber
        };
        _tileQuic = new FluentMetricTile
        {
            Location = new Point(441, 0),
            Size = new Size(139, 66),
            LabelText = "QUIC",
            ValueText = "0",
            AccentColor = FluentColors.ScanPurple
        };

        _advSettingsCard = new FluentCard
        {
            Location = new Point(0, 76),
            Size = new Size(580, 306)
        };

        _lblAdvCap = new Label
        {
            Text = "PROTOKOL, DNS VE GÖRÜNÜM AYARLARI",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8f, FontStyle.Bold),
            Location = new Point(16, 12),
            AutoSize = true
        };
        _cardMutedLabels.Add(_lblAdvCap);

        _lblPreset = new Label
        {
            Text = "İnternet / DPI Modu",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Regular),
            Location = new Point(16, 36),
            AutoSize = true
        };
        _cardSecondaryLabels.Add(_lblPreset);

        _cmbPreset = new FluentDropdown
        {
            Location = new Point(16, 56),
            Size = new Size(548, 32)
        };
        _cmbPreset.Items.AddRange(DpiUiOptions.Presets);
        SelectPreset(_userSettings.Preset);
        _cmbPreset.SelectedIndexChanged += OnSettingControlChanged;

        _lblDns = new Label
        {
            Text = "DNS Sağlayıcı",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Regular),
            Location = new Point(16, 96),
            Size = new Size(298, 18),
            AutoEllipsis = true
        };
        _cardSecondaryLabels.Add(_lblDns);

        _cmbDns = new FluentDropdown
        {
            Location = new Point(16, 116),
            Size = new Size(298, 32)
        };
        _cmbDns.Items.AddRange(DpiUiOptions.DnsProviders);
        SelectDns(_userSettings.DnsProvider);
        _cmbDns.SelectedIndexChanged += OnSettingControlChanged;

        _lblTheme = new Label
        {
            Text = "Görünüm Teması",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Regular),
            Location = new Point(328, 96),
            Size = new Size(236, 18),
            AutoEllipsis = true
        };
        _cardSecondaryLabels.Add(_lblTheme);

        _cmbTheme = new FluentDropdown
        {
            Location = new Point(328, 116),
            Size = new Size(236, 32)
        };
        foreach (AppTheme t in _themes)
            _cmbTheme.Items.Add(t);
        SelectTheme(initialTheme.Name);
        _cmbTheme.SelectedIndexChanged += OnThemeComboChanged;

        _advDivider = new Panel
        {
            Location = new Point(16, 160),
            Size = new Size(548, 1)
        };

        _swDnsBypass = new FluentToggleSwitch
        {
            Location = new Point(522, 178),
            Checked = _userSettings.EnableDnsBypass
        };
        _swDnsBypass.CheckedChanged += OnSettingControlChanged;

        _swBlockQuic = new FluentToggleSwitch
        {
            Location = new Point(522, 222),
            Checked = _userSettings.BlockQuic
        };
        _swBlockQuic.CheckedChanged += OnSettingControlChanged;

        _swMinimizeToTray = new FluentToggleSwitch
        {
            Location = new Point(522, 266),
            Checked = _userSettings.MinimizeToTray
        };
        _swMinimizeToTray.CheckedChanged += OnSettingControlChanged;

        AddToggleRowLabels(_advSettingsCard, "DNS Yönlendirme (NAT)", "DNS engelini IPv4 + IPv6 ile aşar", _swDnsBypass);
        AddToggleRowLabels(_advSettingsCard, "QUIC (UDP 443) Kapat", "Tarayıcıları kararlı TCP/TLS akışına alır", _swBlockQuic);
        AddToggleRowLabels(_advSettingsCard, "Sistem Tepsisine Gizle", "Kapatınca saat yanında arka planda çalışır", _swMinimizeToTray);

        _advSettingsCard.Controls.AddRange(
        [
            _lblAdvCap, _lblPreset, _cmbPreset,
            _lblDns, _cmbDns, _lblTheme, _cmbTheme, _advDivider,
            _swDnsBypass, _swBlockQuic, _swMinimizeToTray
        ]);

        // Action strip for power-user tools (including 1-click FACEIT driver cleanup)
        _btnCleanDriver = new FluentButton
        {
            Text = "Sürücüyü Temizle (FACEIT)",
            Kind = FluentButtonKind.Secondary,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(0, 392),
            Size = new Size(232, 34)
        };
        _btnCleanDriver.Click += OnCleanDriverClick;

        _btnAdvAuto = new FluentButton
        {
            Text = "Otomatik",
            Kind = FluentButtonKind.Secondary,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(240, 392),
            Size = new Size(110, 34)
        };
        _btnAdvAuto.Click += OnAutoDetectClick;

        _btnAdvTest = new FluentButton
        {
            Text = "Test Et",
            Kind = FluentButtonKind.Secondary,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(358, 392),
            Size = new Size(104, 34)
        };
        _btnAdvTest.Click += OnTestConnectionClick;

        _btnOpenLog = new FluentButton
        {
            Text = "Günlüğü Aç",
            Kind = FluentButtonKind.Secondary,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(470, 392),
            Size = new Size(110, 34)
        };
        _btnOpenLog.Click += (_, _) => OpenSupportFile("sorun_gunlugu.log", createIfMissing: true);

        _logCard = new FluentCard
        {
            Location = new Point(0, 436),
            Size = new Size(580, 146)
        };

        _lblLogCap = new Label
        {
            Text = "ETKİNLİK GÜNLÜĞÜ",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8f, FontStyle.Bold),
            Location = new Point(16, 10),
            AutoSize = true
        };
        _cardMutedLabels.Add(_lblLogCap);

        _logFrame = new Panel
        {
            Location = new Point(14, 30),
            Size = new Size(552, 104),
            Padding = new Padding(8, 6, 8, 6)
        };

        _txtLog = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 8.5f)
        };
        _txtLog.HandleCreated += (_, _) => FluentWindowHelper.ApplyScrollBarTheme(_txtLog.Handle, FluentColors.Current.IsLight);
        _logFrame.Controls.Add(_txtLog);
        _logCard.Controls.AddRange([_lblLogCap, _logFrame]);

        _panelAdvanced.Controls.AddRange(
        [
            _tileTls, _tileDns, _tileRst, _tileQuic,
            _advSettingsCard,
            _btnCleanDriver, _btnAdvAuto, _btnAdvTest, _btnOpenLog,
            _logCard
        ]);

        Controls.AddRange([_lblTitle, _lblSub, _statusBadge, _tabBar, _panelSimple, _panelAdvanced]);

        // System Tray
        var trayMenu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("Pencereyi Aç", null, (_, _) => RestoreFromTray());
        _trayToggleItem = new ToolStripMenuItem("Başlat", null, OnToggleClick);
        var exitItem = new ToolStripMenuItem("Çıkış", null, (_, _) => ExitApplication());
        trayMenu.Items.AddRange([openItem, _trayToggleItem, new ToolStripSeparator(), exitItem]);

        _trayIcon = new NotifyIcon
        {
            Icon = _iconStopped,
            Text = "Dpi-117 (Kapalı)",
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => RestoreFromTray();

        _engine.LogMessage += msg =>
        {
            if (IsDisposed) return;
            if (InvokeRequired)
                BeginInvoke(() => AppendLog(msg));
            else
                AppendLog(msg);
        };

        _statsTimer = new System.Windows.Forms.Timer { Interval = 500 };
        _statsTimer.Tick += (_, _) =>
        {
            _tileTls.ValueText = _engine.TlsBypassedCount.ToString();
            _tileDns.ValueText = _engine.DnsResolvedCount.ToString();
            _tileRst.ValueText = _engine.RstBlockedCount.ToString();
            _tileQuic.ValueText = _engine.QuicDroppedCount.ToString();
        };
        _statsTimer.Start();

        _controlsReady = true;
        ApplyTheme(initialTheme, saveSettings: false);
        LayoutRoot();
        _isInitializingUi = false;

        if (_userSettings.AutoDetectCompleted)
        {
            AppendLog("Hazır. Kaydedilmiş ayarlar yüklendi — başlamak için 'BAŞLAT'a basın.");
        }
        else
        {
            _lblSimpleStatusLine.Text = "İlk kurulum: Hattınız için en uygun ayar taranıyor...";
            AppendLog("İlk kurulum algılandı: İnternet hattınız için en uygun mod otomatik aranacak...");
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        FluentBackgroundPainter.PaintCanvas(e.Graphics, ClientRectangle);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        FluentWindowHelper.ApplyThemeChrome(Handle, FluentColors.Current);
        if (_txtLog is { IsHandleCreated: true })
            FluentWindowHelper.ApplyScrollBarTheme(_txtLog.Handle, FluentColors.Current.IsLight);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        LayoutRoot();
        if (!_userSettings.AutoDetectCompleted)
        {
            _ = RunAutoDetectAsync(isFirstLaunch: true);
        }
    }

    private void LayoutRoot()
    {
        if (!_controlsReady)
            return;

        int w = ClientSize.Width;
        int h = ClientSize.Height;
        if (w <= 0 || h <= 0)
            return;

        int pad = 20;
        int contentW = Math.Max(320, w - (pad * 2));

        _lblTitle.Location = new Point(pad, 10);
        _lblSub.Location = new Point(pad + 1, 46);
        _statusBadge.Location = new Point(w - pad - _statusBadge.Width, 18);

        _tabBar.Location = new Point(pad, 74);
        _tabBar.Size = new Size(contentW, 36);

        int panelTop = 122;
        int panelH = Math.Max(360, h - panelTop - 16);

        _panelSimple.Location = new Point(pad, panelTop);
        _panelSimple.Size = new Size(contentW, panelH);

        _panelAdvanced.Location = new Point(pad, panelTop);
        _panelAdvanced.Size = new Size(contentW, panelH);

        LayoutSimple(contentW, panelH);
        LayoutAdvanced(contentW, panelH);
    }

    private void LayoutSimple(int pw, int ph)
    {
        int heroH = Math.Max(244, Math.Min(300, ph - 224));
        _heroCard.Location = new Point(0, 0);
        _heroCard.Size = new Size(pw, heroH);

        int btnW = Math.Min(280, Math.Max(220, pw / 2));
        int contentTop = Math.Max(20, (heroH - 196) / 2);
        _shieldIcon.Location = new Point((pw - _shieldIcon.Width) / 2, contentTop);
        _lblSimpleHeroTitle.Location = new Point(20, contentTop + 76);
        _lblSimpleHeroTitle.Size = new Size(pw - 40, 28);
        _lblSimpleHeroSub.Location = new Point(20, contentTop + 106);
        _lblSimpleHeroSub.Size = new Size(pw - 40, 22);
        _btnToggle.Location = new Point((pw - btnW) / 2, contentTop + 146);
        _btnToggle.Size = new Size(btnW, 46);

        int quickY = heroH + 12;
        _quickCard.Location = new Point(0, quickY);
        _quickCard.Size = new Size(pw, 140);
        _lblSimpleStatusLine.Location = new Point(18, 38);
        _lblSimpleStatusLine.Size = new Size(pw - 36, 22);

        int halfBtnW = (pw - 36 - 12) / 2;
        _btnSimpleAutoDetect.Location = new Point(18, 76);
        _btnSimpleAutoDetect.Size = new Size(halfBtnW, 42);
        _btnSimpleTest.Location = new Point(18 + halfBtnW + 12, 76);
        _btnSimpleTest.Size = new Size(pw - 36 - 12 - halfBtnW, 42);

        _helpCard.Location = new Point(0, quickY + 152);
        _helpCard.Size = new Size(pw, 58);
        _btnSimpleGuide.Location = new Point(18, 12);
        _btnSimpleGuide.Size = new Size(halfBtnW, 34);
        _btnGoAdvanced.Location = new Point(18 + halfBtnW + 12, 12);
        _btnGoAdvanced.Size = new Size(pw - 36 - 12 - halfBtnW, 34);
    }

    private void LayoutAdvanced(int pw, int ph)
    {
        // Row 0: 4 Metric tiles
        int tileGap = 10;
        int tileW = (pw - (tileGap * 3)) / 4;
        FluentMetricTile[] tiles = [_tileTls, _tileDns, _tileRst, _tileQuic];
        for (int i = 0; i < tiles.Length; i++)
        {
            int x = i * (tileW + tileGap);
            int w = (i == tiles.Length - 1) ? (pw - x) : tileW;
            tiles[i].Location = new Point(x, 0);
            tiles[i].Size = new Size(w, 66);
        }

        // Row 1: Settings Card
        int cardY = 76;
        int cardH = 306;
        _advSettingsCard.Location = new Point(0, cardY);
        _advSettingsCard.Size = new Size(pw, cardH);

        int innerW = pw - 32;
        _cmbPreset.Location = new Point(16, 56);
        _cmbPreset.Size = new Size(innerW, 32);

        int colGap = 14;
        int leftW = (int)((innerW - colGap) * 0.56);
        int rightW = innerW - colGap - leftW;
        int rightX = 16 + leftW + colGap;

        _lblDns.Location = new Point(16, 96);
        _lblDns.Size = new Size(leftW, 18);
        _cmbDns.Location = new Point(16, 116);
        _cmbDns.Size = new Size(leftW, 32);

        _lblTheme.Location = new Point(rightX, 96);
        _lblTheme.Size = new Size(rightW, 18);
        _cmbTheme.Location = new Point(rightX, 116);
        _cmbTheme.Size = new Size(rightW, 32);

        _advDivider.Location = new Point(16, 160);
        _advDivider.Size = new Size(innerW, 1);

        int rowY = 170;
        int rowStep = 44;
        int textMaxW = Math.Max(120, innerW - 58);
        for (int i = 0; i < _advToggleRows.Count; i++)
        {
            (Label titleLbl, Label descLbl, FluentToggleSwitch sw) = _advToggleRows[i];
            int y = rowY + (i * rowStep);
            titleLbl.Location = new Point(16, y);
            titleLbl.Size = new Size(textMaxW, 18);
            descLbl.Location = new Point(16, y + 19);
            descLbl.Size = new Size(textMaxW, 17);
            sw.Location = new Point(pw - 16 - sw.Width, y + 8);
        }

        // Row 2: Action buttons strip
        int actionY = cardY + cardH + 10;
        int btnGap = 8;
        int w1 = Math.Max(184, (int)(pw * 0.40));
        int w2 = Math.Max(92, (int)(pw * 0.19));
        int w3 = Math.Max(84, (int)(pw * 0.18));
        int w4 = Math.Max(94, pw - w1 - w2 - w3 - (btnGap * 3));

        _btnCleanDriver.Location = new Point(0, actionY);
        _btnCleanDriver.Size = new Size(w1, 34);

        _btnAdvAuto.Location = new Point(w1 + btnGap, actionY);
        _btnAdvAuto.Size = new Size(w2, 34);

        _btnAdvTest.Location = new Point(w1 + btnGap + w2 + btnGap, actionY);
        _btnAdvTest.Size = new Size(w3, 34);

        _btnOpenLog.Location = new Point(w1 + btnGap + w2 + btnGap + w3 + btnGap, actionY);
        _btnOpenLog.Size = new Size(w4, 34);

        // Row 3: Resizable Activity Log card filling remaining space
        int logY = actionY + 44;
        int logH = Math.Max(110, ph - logY);
        _logCard.Location = new Point(0, logY);
        _logCard.Size = new Size(pw, logH);
        _lblLogCap.Location = new Point(16, 10);
        _logFrame.Location = new Point(14, 30);
        _logFrame.Size = new Size(pw - 28, Math.Max(66, logH - 42));
    }

    private void SwitchSection(int index)
    {
        _panelSimple.Visible = index == 0;
        _panelAdvanced.Visible = index == 1;
    }

    private void AddToggleRowLabels(FluentCard card, string title, string subtitle, FluentToggleSwitch sw)
    {
        var lblMain = new Label
        {
            Text = title,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.75f, FontStyle.Bold),
            AutoEllipsis = true,
            Cursor = Cursors.Hand
        };
        lblMain.Click += (_, _) => { if (sw.Enabled) sw.Checked = !sw.Checked; };
        _cardPrimaryLabels.Add(lblMain);

        var lblDesc = new Label
        {
            Text = subtitle,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8f, FontStyle.Regular),
            AutoEllipsis = true,
            Cursor = Cursors.Hand
        };
        lblDesc.Click += (_, _) => { if (sw.Enabled) sw.Checked = !sw.Checked; };
        _cardMutedLabels.Add(lblDesc);

        card.Controls.Add(lblMain);
        card.Controls.Add(lblDesc);
        _advToggleRows.Add((lblMain, lblDesc, sw));
    }

    private void OnThemeComboChanged(object? sender, EventArgs e)
    {
        if (_isInitializingUi)
            return;

        if (_cmbTheme.SelectedItem is AppTheme theme)
            ApplyTheme(theme, saveSettings: true);
    }

    private void ApplyTheme(AppTheme theme, bool saveSettings)
    {
        FluentColors.Apply(theme);

        BackColor = theme.CanvasTop;
        ForeColor = theme.TextPrimary;
        FluentWindowHelper.ApplyThemeChrome(Handle, theme);

        foreach (Label l in _primaryLabels) { l.ForeColor = theme.TextPrimary; l.BackColor = theme.CanvasTop; }
        foreach (Label l in _secondaryLabels) { l.ForeColor = theme.TextSecondary; l.BackColor = theme.CanvasTop; }
        foreach (Label l in _mutedLabels) { l.ForeColor = theme.TextMuted; l.BackColor = theme.CanvasTop; }

        Color cardLabelBg = theme.CardBg == theme.CardBgBottom ? theme.CardBg : theme.CardBgBottom;
        foreach (Label l in _cardPrimaryLabels) { l.ForeColor = theme.TextPrimary; l.BackColor = cardLabelBg; }
        foreach (Label l in _cardSecondaryLabels) { l.ForeColor = theme.TextSecondary; l.BackColor = cardLabelBg; }
        foreach (Label l in _cardMutedLabels) { l.ForeColor = theme.TextMuted; l.BackColor = cardLabelBg; }

        _lblSimpleHeroTitle.BackColor = theme.CardBg;
        _lblSimpleHeroSub.BackColor = theme.CardBg;
        _lblSimpleStatusLine.BackColor = theme.CardBg;

        _advDivider.BackColor = theme.Divider;
        _logFrame.BackColor = theme.LogBg;
        _txtLog.BackColor = theme.LogBg;
        _txtLog.ForeColor = theme.TextSecondary;
        if (_txtLog.IsHandleCreated)
            FluentWindowHelper.ApplyScrollBarTheme(_txtLog.Handle, theme.IsLight);

        _tileTls.AccentColor = theme.Accent;
        _tileDns.AccentColor = theme.Success;
        _tileRst.AccentColor = theme.Warning;
        _tileQuic.AccentColor = theme.Scan;

        _cmbPreset.RefreshTheme();
        _cmbDns.RefreshTheme();
        _cmbTheme.RefreshTheme();

        if (saveSettings)
        {
            _userSettings.ThemeName = theme.Name;
            SettingsStore.Save(_userSettings);
        }

        Invalidate(true);
    }

    private void OnSettingControlChanged(object? sender, EventArgs e)
    {
        if (_isInitializingUi || _isScanning)
            return;

        SaveCurrentUserSettings();
    }

    private void OnToggleClick(object? sender, EventArgs e)
    {
        if (_isScanning)
            return;

        if (_engine.IsRunning)
        {
            _engine.Stop();
            _diagLogger.LogEvent("MOTOR", "Kullanıcı motoru durdurdu.");
            _lblSimpleStatusLine.Text = "Koruma durduruldu. İstediğiniz zaman tekrar başlatabilirsiniz.";
            UpdateRunningUi(false);
        }
        else
        {
            try
            {
                SaveCurrentUserSettings();
                DpiSettings settings = BuildCurrentSettings();
                _engine.Start(settings);
                _diagLogger.LogEvent("MOTOR", $"Motor başlatıldı. Mod={settings.Preset}, DNS={settings.DnsProvider}, DoH/NAT={settings.EnableDnsBypass}, QUIC={settings.BlockQuic}");
                _lblSimpleStatusLine.Text = "Koruma açık! Bağlantıyı kontrol etmek için sağdaki butona basın.";
                UpdateRunningUi(true);
            }
            catch (Exception ex)
            {
                _diagLogger.LogIssue(
                    $"WinDivert başlatılamadı: {ex.Message}",
                    "Yönetici izni verilmemiş, WinDivert64.sys eksik veya antivirüs sürücüyü engellemiş olabilir.",
                    "Dpi-117.exe dosyasını WinDivert.dll ve WinDivert64.sys ile aynı klasörde yönetici olarak çalıştırın (SORUN_GIDERME.md).");
                AppendLog($"HATA: {ex.Message}");
                _lblSimpleStatusLine.Text = "Başlatılamadı ❌ Ayrıntı için 'Sorun Rehberi'ne tıklayın.";
                MessageBox.Show(
                    ex.Message,
                    "Dpi-117 — Başlatma Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }

    private async void OnAutoDetectClick(object? sender, EventArgs e)
    {
        await RunAutoDetectAsync(isFirstLaunch: false);
    }

    private async Task RunAutoDetectAsync(bool isFirstLaunch)
    {
        if (_isScanning || _isTesting)
            return;

        _isScanning = true;
        SetControlsForScanning(true);
        CancellationToken ct = _formCts.Token;

        string intro = isFirstLaunch
            ? "İlk kurulum: Hattınıza en uygun mod otomatik taranıyor..."
            : "Otomatik mod taraması başlatılıyor...";
        AppendLog(intro);
        _diagLogger.LogEvent("OTO-MOD", intro);

        try
        {
            if (_engine.IsRunning)
            {
                _engine.Stop();
                UpdateRunningUi(false);
            }

            DnsProvider dns = _cmbDns.SelectedItem is DnsOption d ? d.Provider : DnsProvider.YandexPrimary;
            bool dnsBypass = _swDnsBypass.Checked;
            bool blockQuic = _swBlockQuic.Checked;

            DpiPreset? winningPreset = null;
            DpiPreset bestPreset = AutoDetectOrder[0];
            int bestScore = -1;

            using var handler = new SocketsHttpHandler
            {
                UseProxy = false,
                ConnectTimeout = TimeSpan.FromSeconds(4)
            };
            using var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(4)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");

            for (int idx = 0; idx < AutoDetectOrder.Length; idx++)
            {
                ct.ThrowIfCancellationRequested();
                DpiPreset candidate = AutoDetectOrder[idx];

                string displayName = GetPresetDisplayName(candidate);
                _lblSimpleStatusLine.Text = $"Hattınız için en iyi ayar deneniyor ({idx + 1}/{AutoDetectOrder.Length})...";
                AppendLog($"Deneniyor: {displayName}");
                DpiSettings settings = DpiSettings.FromPreset(candidate, dns, dnsBypass, blockQuic);

                try
                {
                    _engine.Start(settings);
                }
                catch (Exception ex)
                {
                    _diagLogger.LogIssue(
                        $"Otomatik mod taraması sürücü hatasıyla durdu: {ex.Message}",
                        "WinDivert başlatılamadı (yönetici izni, eksik sürücü dosyası veya antivirüs engeli).",
                        "SORUN_GIDERME.md içindeki WinDivert bölümüne bakın.");
                    AppendLog($"HATA: {ex.Message}");
                    _lblSimpleStatusLine.Text = "Sürücü başlatılamadı ❌ 'Sorun Rehberi'ne tıklayın.";
                    if (!isFirstLaunch)
                    {
                        MessageBox.Show(ex.Message, "Dpi-117", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    return;
                }

                await Task.Delay(250, ct);

                var (dOk, dNote) = await ProbeSiteDetailedAsync(client, "discord.com", "https://discord.com", ct);
                var (rOk, rNote) = await ProbeSiteDetailedAsync(client, "www.roblox.com", "https://www.roblox.com", ct);
                int score = (dOk ? 1 : 0) + (rOk ? 1 : 0);

                AppendLog($"  Test ({score}/2) -> Hedef-1: {dNote} | Hedef-2: {rNote}");

                if (score > bestScore)
                {
                    bestScore = score;
                    bestPreset = candidate;
                }

                if (score == 2)
                {
                    winningPreset = candidate;
                    break;
                }

                _engine.Stop();
            }

            if (IsDisposed || Disposing || ct.IsCancellationRequested)
                return;

            DpiPreset chosen = winningPreset ?? bestPreset;
            _isInitializingUi = true;
            SelectPreset(chosen);
            _isInitializingUi = false;

            _userSettings.AutoDetectCompleted = true;
            SaveCurrentUserSettings();

            if (winningPreset.HasValue)
            {
                _isScanning = false;
                UpdateRunningUi(true);
                string winName = GetPresetDisplayName(chosen);
                _lblSimpleStatusLine.Text = "Otomatik kurulum tamamlandı ✅ Bağlantı hazır!";
                AppendLog($"Otomatik kurulum tamamlandı ✅ Seçilen mod aktif: {winName}");
                _diagLogger.LogEvent("OTO-MOD", $"Başarılı (2/2): {winName} ({chosen}) seçildi ve aktif bırakıldı.");
            }
            else if (bestScore > 0)
            {
                DpiSettings fallbackSettings = DpiSettings.FromPreset(chosen, dns, dnsBypass, blockQuic);
                _engine.Start(fallbackSettings);
                _isScanning = false;
                UpdateRunningUi(true);
                string bestName = GetPresetDisplayName(chosen);
                _lblSimpleStatusLine.Text = "Kısmi erişim sağlandı ⚠️ Ayrıntılar için 'Sorun Rehberi'ne bakın.";
                AppendLog($"Kısmi eşleşme ({bestScore}/2). En iyi mod aktif edildi: {bestName}");
                _diagLogger.LogIssue(
                    $"Otomatik mod taramasında tüm testler tam geçmedi (En iyi: {bestName}, {bestScore}/2).",
                    "İSS bazı hedefler için farklı TTL veya önbellek nedeniyle engelliyor olabilir.",
                    "SORUN_GIDERME.md rehberini inceleyin.");
            }
            else
            {
                _isScanning = false;
                UpdateRunningUi(false);
                _lblSimpleStatusLine.Text = "Otomatik ayar bulunamadı ❌ İnternetinizi veya 'Sorun Rehberi'ni kontrol edin.";
                AppendLog("Hiçbir mod otomatik testten geçemedi ❌ Ayrıntılar sorun_gunlugu.log dosyasına yazıldı.");
                _diagLogger.LogIssue(
                    "Otomatik mod taramasında hiçbir mod bağlantı testini geçemedi (0/2).",
                    "İnternet bağlantısı kopuk, DNS yönlendirme kapalı veya güvenlik duvarı/antivirüs engelliyor olabilir.",
                    "İnternetinizi kontrol edip 'Gelişmiş -> DNS Yönlendirme' anahtarını açın; ayrıntılar için SORUN_GIDERME.md'ye bakın.");
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        finally
        {
            _isScanning = false;
            if (!IsDisposed && !Disposing)
            {
                SetControlsForScanning(false);
                UpdateRunningUi(_engine.IsRunning);
            }
        }
    }

    private async void OnTestConnectionClick(object? sender, EventArgs e)
    {
        if (_isScanning || _isTesting)
            return;

        _isTesting = true;
        SetActionButtonsEnabled(false);
        _btnSimpleTest.Text = "Kontrol Ediliyor...";
        _btnAdvTest.Text = "...";
        _lblSimpleStatusLine.Text = "Bağlantı kontrol ediliyor...";
        AppendLog("DNS ve HTTPS bağlantısı test ediliyor...");

        CancellationToken ct = _formCts.Token;
        try
        {
            using var handler = new SocketsHttpHandler
            {
                UseProxy = false,
                ConnectTimeout = TimeSpan.FromSeconds(5)
            };
            using var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(6)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");

            var (dOk, dMsg) = await ProbeSiteDetailedAsync(client, "discord.com", "https://discord.com", ct);
            var (rOk, rMsg) = await ProbeSiteDetailedAsync(client, "www.roblox.com", "https://www.roblox.com", ct);

            if (IsDisposed || Disposing || ct.IsCancellationRequested)
                return;

            AppendLog($"Hedef-1: {dMsg}");
            AppendLog($"Hedef-2: {rMsg}");

            if (dOk && rOk)
            {
                _lblSimpleStatusLine.Text = "Bağlantı testi başarılı ✅ Güvenli erişim çalışıyor.";
                _diagLogger.LogEvent("TEST", $"Başarılı -> Hedef-1: {dMsg} | Hedef-2: {rMsg}");
            }
            else if (dOk || rOk)
            {
                _lblSimpleStatusLine.Text = "Kısmi erişim ⚠️ 'En İyi Ayarı Bul' veya 'Sorun Rehberi'ni deneyin.";
                _diagLogger.LogIssue(
                    $"Kısmi bağlantı testi -> Hedef-1: {dMsg} | Hedef-2: {rMsg}",
                    "Seçili mod bazı hedeflere yetmiyor veya eski önbellek aktif olabilir.",
                    "'En İyi Ayarı Bul' butonunu veya SORUN_GIDERME.md adımlarını deneyin.");
            }
            else
            {
                _lblSimpleStatusLine.Text = "Bağlantı sağlanamadı ❌ 'En İyi Ayarı Bul'u deneyin.";
                _diagLogger.LogIssue(
                    $"Bağlantı testi başarısız -> Hedef-1: {dMsg} | Hedef-2: {rMsg}",
                    "Seçili mod mevcut İSS engeline uygun değil veya DNS önbelleği eski kalmış olabilir.",
                    "'En İyi Ayarı Bul' butonunu ve SORUN_GIDERME.md adımlarını deneyin.");
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        finally
        {
            _isTesting = false;
            if (!IsDisposed && !Disposing)
            {
                SetActionButtonsEnabled(true);
                _btnSimpleTest.Text = "Bağlantıyı Kontrol Et";
                _btnAdvTest.Text = "Test Et";
            }
        }
    }

    private static async Task<(bool Success, string Message)> ProbeSiteDetailedAsync(
        HttpClient client,
        string host,
        string url,
        CancellationToken ct)
    {
        try
        {
            IPAddress[] ips = await Dns.GetHostAddressesAsync(host, ct);
            string ipSummary = ips.Length > 0 ? ips[0].ToString() : "yok";

            foreach (IPAddress ip in ips)
            {
                string s = ip.ToString();
                if (s == "195.175.254.2" || s == "2a01:358:4014:a00::3")
                {
                    return (false, $"DNS hala İSS engelli IP döndürüyor ({s})");
                }
            }

            using var req = new HttpRequestMessage(HttpMethod.Head, url);
            using var resp = await client.SendAsync(req, ct);
            return (true, $"Erişilebilir ✅ (IP: {ipSummary}, HTTP {(int)resp.StatusCode})");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (false, $"Erişilemiyor ❌ ({ex.GetType().Name})");
        }
    }

    private async void OnCleanDriverClick(object? sender, EventArgs e)
    {
        if (_isScanning || _isTesting)
            return;

        if (_engine.IsRunning)
        {
            _engine.Stop();
            UpdateRunningUi(false);
        }

        _btnCleanDriver.Enabled = false;
        _btnToggle.Enabled = false;
        SetActionButtonsEnabled(false);
        AppendLog("WinDivert sürücü kaydı temizleniyor...");

        try
        {
            var (success, message) = await Task.Run(DpiEngine.CleanupWinDivertDriver);
            if (IsDisposed || Disposing)
                return;

            AppendLog(message);
            _lblSimpleStatusLine.Text = success
                ? "Sürücü temizlendi ✅ Anti-hileli oyunlara girebilirsiniz."
                : "Sürücü temizlenemedi ❌ Yönetici iznini kontrol edin.";
            _diagLogger.LogEvent("SÜRÜCÜ", message);

            MessageBox.Show(
                message,
                "Dpi-117 — Sürücü Temizleme",
                MessageBoxButtons.OK,
                success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed && !Disposing)
            {
                _btnCleanDriver.Enabled = true;
                _btnToggle.Enabled = true;
                SetActionButtonsEnabled(true);
            }
        }
    }

    private void OpenSupportFile(string fileName, bool createIfMissing)
    {
        try
        {
            string fullPath = Path.Combine(AppContext.BaseDirectory, fileName);
            if (!File.Exists(fullPath))
            {
                if (createIfMissing)
                {
                    _diagLogger.LogEvent("BİLGİ", "Sorun günlüğü dosyası kullanıcı tarafından açıldı.");
                }
                else
                {
                    MessageBox.Show(
                        $"{fileName} dosyası uygulama klasöründe bulunamadı.",
                        "Dpi-117",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }
            }

            Process.Start(new ProcessStartInfo(fullPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppendLog($"Dosya açılamadı ({fileName}): {ex.Message}");
        }
    }

    private void SelectPreset(DpiPreset preset)
    {
        for (int i = 0; i < _cmbPreset.Items.Count; i++)
        {
            if (_cmbPreset.Items[i] is PresetOption opt && opt.Preset == preset)
            {
                _cmbPreset.SelectedIndex = i;
                return;
            }
        }
        if (_cmbPreset.Items.Count > 0)
            _cmbPreset.SelectedIndex = 0;
    }

    private void SelectDns(DnsProvider provider)
    {
        for (int i = 0; i < _cmbDns.Items.Count; i++)
        {
            if (_cmbDns.Items[i] is DnsOption opt && opt.Provider == provider)
            {
                _cmbDns.SelectedIndex = i;
                return;
            }
        }
        if (_cmbDns.Items.Count > 0)
            _cmbDns.SelectedIndex = 0;
    }

    private void SelectTheme(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            for (int i = 0; i < _cmbTheme.Items.Count; i++)
            {
                if (_cmbTheme.Items[i] is AppTheme t && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    _cmbTheme.SelectedIndex = i;
                    return;
                }
            }
        }
        if (_cmbTheme.Items.Count > 0)
            _cmbTheme.SelectedIndex = 0;
    }

    private static string GetPresetDisplayName(DpiPreset preset)
    {
        foreach (PresetOption opt in DpiUiOptions.Presets)
        {
            if (opt.Preset == preset)
                return opt.DisplayName;
        }
        return preset.ToString();
    }

    private void SaveCurrentUserSettings()
    {
        if (_cmbPreset.SelectedItem is not PresetOption presetOpt || _cmbDns.SelectedItem is not DnsOption dnsOpt)
            return;

        _userSettings.Preset = presetOpt.Preset;
        _userSettings.DnsProvider = dnsOpt.Provider;
        _userSettings.EnableDnsBypass = _swDnsBypass.Checked;
        _userSettings.BlockQuic = _swBlockQuic.Checked;
        _userSettings.MinimizeToTray = _swMinimizeToTray.Checked;
        _userSettings.ThemeName = FluentColors.Current.Name;
        SettingsStore.Save(_userSettings);
    }

    private DpiSettings BuildCurrentSettings()
    {
        DpiPreset preset = _cmbPreset.SelectedItem is PresetOption p ? p.Preset : DpiPreset.TurkiyeVarsayilan;
        DnsProvider dns = _cmbDns.SelectedItem is DnsOption d ? d.Provider : DnsProvider.YandexPrimary;
        return DpiSettings.FromPreset(preset, dns, _swDnsBypass.Checked, _swBlockQuic.Checked);
    }

    private void SetActionButtonsEnabled(bool enabled)
    {
        _btnSimpleAutoDetect.Enabled = enabled;
        _btnSimpleTest.Enabled = enabled;
        _btnAdvAuto.Enabled = enabled;
        _btnAdvTest.Enabled = enabled;
        _btnCleanDriver.Enabled = enabled;
    }

    private void SetControlsForScanning(bool scanning)
    {
        _btnToggle.Enabled = !scanning;
        SetActionButtonsEnabled(!scanning);
        _btnSimpleAutoDetect.Text = scanning ? "Taranıyor..." : "En İyi Ayarı Bul";
        _btnAdvAuto.Text = scanning ? "..." : "Otomatik";

        if (scanning)
        {
            _cmbPreset.Enabled = false;
            _cmbDns.Enabled = false;
            _swDnsBypass.Enabled = false;
            _swBlockQuic.Enabled = false;

            _statusBadge.State = FluentVisualState.Scanning;
            _shieldIcon.State = FluentVisualState.Scanning;
            _lblSimpleHeroTitle.Text = "En İyi Ayar Bulunuyor...";
            _lblSimpleHeroSub.Text = "İnternet hattınız için uygun yöntem test ediliyor";
        }
    }

    private void UpdateRunningUi(bool running)
    {
        if (_isScanning)
            return;

        _cmbPreset.Enabled = !running;
        _cmbDns.Enabled = !running;
        _swDnsBypass.Enabled = !running;
        _swBlockQuic.Enabled = !running;

        if (running)
        {
            _statusBadge.State = FluentVisualState.Running;
            _shieldIcon.State = FluentVisualState.Running;
            _lblSimpleHeroTitle.Text = "Koruma Aktif";
            _lblSimpleHeroSub.Text = "Güvenli bağlantı aktif";
            _btnToggle.Text = "DURDUR";
            _btnToggle.Kind = FluentButtonKind.Danger;
            _trayToggleItem.Text = "Durdur";
            _trayIcon.Text = "Dpi-117 (Aktif)";
            _trayIcon.Icon = _iconRunning;
            Icon = _iconRunning;
        }
        else
        {
            _statusBadge.State = FluentVisualState.Stopped;
            _shieldIcon.State = FluentVisualState.Stopped;
            _lblSimpleHeroTitle.Text = "Koruma Kapalı";
            _lblSimpleHeroSub.Text = "Bağlantıyı başlatmak için butona basın";
            _btnToggle.Text = "BAŞLAT";
            _btnToggle.Kind = FluentButtonKind.Accent;
            _trayToggleItem.Text = "Başlat";
            _trayIcon.Text = "Dpi-117 (Kapalı)";
            _trayIcon.Icon = _iconStopped;
            Icon = _iconStopped;
        }
    }

    private void AppendLog(string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";
        _txtLog.AppendText(line);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (!_controlsReady)
            return;

        if (WindowState == FormWindowState.Minimized && _swMinimizeToTray.Checked)
        {
            Hide();
            return;
        }

        if (WindowState != FormWindowState.Minimized)
            LayoutRoot();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_isExiting && _swMinimizeToTray.Checked && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _statsTimer.Stop();
        try { _formCts.Cancel(); } catch { }
        _formCts.Dispose();
        _engine.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _iconRunning.Dispose();
        _iconStopped.Dispose();
        base.OnFormClosing(e);
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _isExiting = true;
        Close();
    }

    private static Icon CreateCircleIcon(Color fillColor)
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using var borderBrush = new SolidBrush(Color.FromArgb(32, 32, 32));
        g.FillEllipse(borderBrush, 1, 1, 30, 30);

        using var fillBrush = new SolidBrush(fillColor);
        g.FillEllipse(fillBrush, 4, 4, 24, 24);

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using Icon temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
