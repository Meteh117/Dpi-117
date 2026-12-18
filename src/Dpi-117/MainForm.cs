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

    private readonly FluentStatusBadge _statusBadge;
    private readonly FluentTabBar _tabBar;

    // Tab 1: Genel (Everyday user)
    private readonly FluentCanvasPanel _panelSimple;
    private readonly FluentShieldIcon _shieldIcon;
    private readonly Label _lblSimpleHeroTitle;
    private readonly Label _lblSimpleHeroSub;
    private readonly FluentButton _btnToggle;
    private readonly Label _lblSimpleStatusLine;
    private readonly FluentButton _btnSimpleAutoDetect;
    private readonly FluentButton _btnSimpleTest;
    private readonly FluentButton _btnSimpleGuide;
    private readonly FluentButton _btnGoAdvanced;

    // Tab 2: Gelişmiş (Power user)
    private readonly FluentCanvasPanel _panelAdvanced;
    private readonly FluentMetricTile _tileTls;
    private readonly FluentMetricTile _tileDns;
    private readonly FluentMetricTile _tileRst;
    private readonly FluentMetricTile _tileQuic;
    private readonly FluentComboBox _cmbPreset;
    private readonly FluentComboBox _cmbDns;
    private readonly FluentComboBox _cmbTheme;
    private readonly Panel _advDivider;
    private readonly FluentToggleSwitch _swDnsBypass;
    private readonly FluentToggleSwitch _swBlockQuic;
    private readonly FluentToggleSwitch _swMinimizeToTray;
    private readonly FluentButton _btnCleanDriver;
    private readonly FluentButton _btnAdvTest;
    private readonly FluentButton _btnAdvAuto;
    private readonly FluentButton _btnOpenLog;
    private readonly Panel _logFrame;
    private readonly TextBox _txtLog;

    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _trayToggleItem;
    private readonly Icon _iconRunning;
    private readonly Icon _iconStopped;

    private bool _isInitializingUi = true;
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
        ClientSize = new Size(520, 600);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = FluentColors.CanvasBg;
        ForeColor = FluentColors.TextPrimary;
        Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9.5f, FontStyle.Regular);
        DoubleBuffered = true;

        _iconRunning = CreateCircleIcon(FluentColors.SuccessGreen);
        _iconStopped = CreateCircleIcon(FluentColors.DangerRed);
        Icon = _iconStopped;

        // === Persistent Top Chrome ===
        var lblTitle = new Label
        {
            Text = "Dpi-117",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Display", 16f, FontStyle.Bold),
            Location = new Point(20, 12),
            AutoSize = true
        };
        _primaryLabels.Add(lblTitle);

        var lblSub = new Label
        {
            Text = "Tek tıkla güvenli erişim",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.75f, FontStyle.Regular),
            Location = new Point(21, 41),
            AutoSize = true
        };
        _mutedLabels.Add(lblSub);

        _statusBadge = new FluentStatusBadge
        {
            Location = new Point(376, 18),
            Size = new Size(124, 28),
            State = FluentVisualState.Stopped
        };

        _tabBar = new FluentTabBar
        {
            Location = new Point(20, 66),
            Size = new Size(480, 36),
            Tabs = ["Genel", "Gelişmiş"],
            SelectedIndex = 0
        };
        _tabBar.SelectedIndexChanged += (_, _) => SwitchSection(_tabBar.SelectedIndex);

        // === Tab 1: Genel (Everyday User View) ===
        _panelSimple = new FluentCanvasPanel
        {
            Location = new Point(20, 114),
            Size = new Size(480, 468),
            Visible = true
        };

        var heroCard = new FluentCard
        {
            Location = new Point(0, 0),
            Size = new Size(480, 244)
        };

        _shieldIcon = new FluentShieldIcon
        {
            Location = new Point(208, 28),
            Size = new Size(64, 64),
            State = FluentVisualState.Stopped
        };

        _lblSimpleHeroTitle = new Label
        {
            Text = "Koruma Kapalı",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Display", 12.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(20, 102),
            Size = new Size(440, 26)
        };
        _cardPrimaryLabels.Add(_lblSimpleHeroTitle);

        _lblSimpleHeroSub = new Label
        {
            Text = "Bağlantıyı başlatmak için butona basın",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9f, FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true,
            Location = new Point(20, 130),
            Size = new Size(440, 22)
        };
        _cardSecondaryLabels.Add(_lblSimpleHeroSub);

        _btnToggle = new FluentButton
        {
            Text = "BAŞLAT",
            Kind = FluentButtonKind.Accent,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 10.5f, FontStyle.Bold),
            Location = new Point(120, 170),
            Size = new Size(240, 44)
        };
        _btnToggle.Click += OnToggleClick;

        heroCard.Controls.AddRange([_shieldIcon, _lblSimpleHeroTitle, _lblSimpleHeroSub, _btnToggle]);

        var quickCard = new FluentCard
        {
            Location = new Point(0, 256),
            Size = new Size(480, 136)
        };

        var lblQuickCap = new Label
        {
            Text = "DURUM VE KONTROL",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8f, FontStyle.Bold),
            Location = new Point(18, 14),
            AutoSize = true
        };
        _cardMutedLabels.Add(lblQuickCap);

        _lblSimpleStatusLine = new Label
        {
            Text = "Hazır — Başlatıp bağlantınızı kontrol edebilirsiniz.",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 9f, FontStyle.Regular),
            AutoEllipsis = true,
            Location = new Point(18, 38),
            Size = new Size(444, 22)
        };
        _cardSecondaryLabels.Add(_lblSimpleStatusLine);

        _btnSimpleAutoDetect = new FluentButton
        {
            Text = "En İyi Ayarı Bul",
            Kind = FluentButtonKind.Secondary,
            Location = new Point(18, 74),
            Size = new Size(216, 42)
        };
        _btnSimpleAutoDetect.Click += OnAutoDetectClick;

        _btnSimpleTest = new FluentButton
        {
            Text = "Bağlantıyı Kontrol Et",
            Kind = FluentButtonKind.Secondary,
            Location = new Point(246, 74),
            Size = new Size(216, 42)
        };
        _btnSimpleTest.Click += OnTestConnectionClick;

        quickCard.Controls.AddRange([lblQuickCap, _lblSimpleStatusLine, _btnSimpleAutoDetect, _btnSimpleTest]);

        var helpCard = new FluentCard
        {
            Location = new Point(0, 404),
            Size = new Size(480, 56)
        };

        _btnSimpleGuide = new FluentButton
        {
            Text = "Sorun Rehberi",
            Kind = FluentButtonKind.Subtle,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(18, 12),
            Size = new Size(216, 32)
        };
        _btnSimpleGuide.Click += (_, _) => OpenSupportFile("SORUN_GIDERME.md", createIfMissing: false);

        _btnGoAdvanced = new FluentButton
        {
            Text = "Gelişmiş →",
            Kind = FluentButtonKind.Subtle,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(246, 12),
            Size = new Size(216, 32)
        };
        _btnGoAdvanced.Click += (_, _) => _tabBar.SelectedIndex = 1;

        helpCard.Controls.AddRange([_btnSimpleGuide, _btnGoAdvanced]);
        _panelSimple.Controls.AddRange([heroCard, quickCard, helpCard]);

        // === Tab 2: Gelişmiş (Advanced / Technical View) ===
        _panelAdvanced = new FluentCanvasPanel
        {
            Location = new Point(20, 114),
            Size = new Size(480, 468),
            Visible = false
        };

        _tileTls = new FluentMetricTile
        {
            Location = new Point(0, 0),
            Size = new Size(112, 54),
            LabelText = "TLS",
            ValueText = "0",
            AccentColor = FluentColors.AccentBlue
        };
        _tileDns = new FluentMetricTile
        {
            Location = new Point(122, 0),
            Size = new Size(112, 54),
            LabelText = "DNS",
            ValueText = "0",
            AccentColor = FluentColors.SuccessGreen
        };
        _tileRst = new FluentMetricTile
        {
            Location = new Point(244, 0),
            Size = new Size(112, 54),
            LabelText = "RST",
            ValueText = "0",
            AccentColor = FluentColors.WarningAmber
        };
        _tileQuic = new FluentMetricTile
        {
            Location = new Point(366, 0),
            Size = new Size(114, 54),
            LabelText = "QUIC",
            ValueText = "0",
            AccentColor = FluentColors.ScanPurple
        };

        var advSettingsCard = new FluentCard
        {
            Location = new Point(0, 62),
            Size = new Size(480, 264)
        };

        var lblAdvCap = new Label
        {
            Text = "PROTOKOL, DNS VE GÖRÜNÜM AYARLARI",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8f, FontStyle.Bold),
            Location = new Point(16, 10),
            AutoSize = true
        };
        _cardMutedLabels.Add(lblAdvCap);

        var lblPreset = new Label
        {
            Text = "İnternet / DPI Modu",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Regular),
            Location = new Point(16, 30),
            AutoSize = true
        };
        _cardSecondaryLabels.Add(lblPreset);

        _cmbPreset = new FluentComboBox
        {
            Location = new Point(16, 48),
            Size = new Size(448, 28)
        };
        _cmbPreset.Items.AddRange(DpiUiOptions.Presets);
        SelectPreset(_userSettings.Preset);
        _cmbPreset.SelectedIndexChanged += OnSettingControlChanged;

        var lblDns = new Label
        {
            Text = "Sansürsüz DNS Sağlayıcı (IPv4 + IPv6 NAT)",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Regular),
            Location = new Point(16, 82),
            AutoSize = true
        };
        _cardSecondaryLabels.Add(lblDns);

        _cmbDns = new FluentComboBox
        {
            Location = new Point(16, 100),
            Size = new Size(268, 28)
        };
        _cmbDns.Items.AddRange(DpiUiOptions.DnsProviders);
        SelectDns(_userSettings.DnsProvider);
        _cmbDns.SelectedIndexChanged += OnSettingControlChanged;

        var lblTheme = new Label
        {
            Text = "Tema (themes\\*.css)",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Regular),
            Location = new Point(294, 82),
            AutoSize = true
        };
        _cardSecondaryLabels.Add(lblTheme);

        _cmbTheme = new FluentComboBox
        {
            Location = new Point(294, 100),
            Size = new Size(170, 28)
        };
        foreach (AppTheme t in _themes)
            _cmbTheme.Items.Add(t);
        SelectTheme(initialTheme.Name);
        _cmbTheme.SelectedIndexChanged += OnThemeComboChanged;

        _advDivider = new Panel
        {
            Location = new Point(16, 138),
            Size = new Size(448, 1)
        };

        _swDnsBypass = new FluentToggleSwitch
        {
            Location = new Point(422, 148),
            Checked = _userSettings.EnableDnsBypass
        };
        _swDnsBypass.CheckedChanged += OnSettingControlChanged;

        _swBlockQuic = new FluentToggleSwitch
        {
            Location = new Point(422, 184),
            Checked = _userSettings.BlockQuic
        };
        _swBlockQuic.CheckedChanged += OnSettingControlChanged;

        _swMinimizeToTray = new FluentToggleSwitch
        {
            Location = new Point(422, 220),
            Checked = _userSettings.MinimizeToTray
        };
        _swMinimizeToTray.CheckedChanged += OnSettingControlChanged;

        AddToggleRowLabels(advSettingsCard, 148, "DNS Yönlendirme (NAT)", "DNS engelini IPv4+IPv6 ile aşar", _swDnsBypass);
        AddToggleRowLabels(advSettingsCard, 184, "QUIC (UDP 443) Kapat", "Tarayıcıları kararlı TCP/TLS'e alır", _swBlockQuic);
        AddToggleRowLabels(advSettingsCard, 220, "Sistem Tepsisine Gizle", "Kapatınca saat yanında çalışır", _swMinimizeToTray);

        advSettingsCard.Controls.AddRange(
        [
            lblAdvCap, lblPreset, _cmbPreset,
            lblDns, _cmbDns, lblTheme, _cmbTheme, _advDivider,
            _swDnsBypass, _swBlockQuic, _swMinimizeToTray
        ]);

        // Action strip for power-user tools (including 1-click FACEIT driver cleanup)
        _btnCleanDriver = new FluentButton
        {
            Text = "Sürücüyü Temizle (FACEIT)",
            Kind = FluentButtonKind.Secondary,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(0, 334),
            Size = new Size(210, 32)
        };
        _btnCleanDriver.Click += OnCleanDriverClick;

        _btnAdvAuto = new FluentButton
        {
            Text = "Otomatik",
            Kind = FluentButtonKind.Secondary,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(218, 334),
            Size = new Size(84, 32)
        };
        _btnAdvAuto.Click += OnAutoDetectClick;

        _btnAdvTest = new FluentButton
        {
            Text = "Test Et",
            Kind = FluentButtonKind.Secondary,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(310, 334),
            Size = new Size(78, 32)
        };
        _btnAdvTest.Click += OnTestConnectionClick;

        _btnOpenLog = new FluentButton
        {
            Text = "Günlüğü Aç",
            Kind = FluentButtonKind.Secondary,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.5f, FontStyle.Bold),
            Location = new Point(396, 334),
            Size = new Size(84, 32)
        };
        _btnOpenLog.Click += (_, _) => OpenSupportFile("sorun_gunlugu.log", createIfMissing: true);

        var logCard = new FluentCard
        {
            Location = new Point(0, 374),
            Size = new Size(480, 92)
        };

        var lblLogCap = new Label
        {
            Text = "ETKİNLİK GÜNLÜĞÜ",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8f, FontStyle.Bold),
            Location = new Point(16, 8),
            AutoSize = true
        };
        _cardMutedLabels.Add(lblLogCap);

        _logFrame = new Panel
        {
            Location = new Point(14, 28),
            Size = new Size(452, 54),
            Padding = new Padding(8, 4, 8, 4)
        };

        _txtLog = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 8.25f)
        };
        _logFrame.Controls.Add(_txtLog);
        logCard.Controls.AddRange([lblLogCap, _logFrame]);

        _panelAdvanced.Controls.AddRange(
        [
            _tileTls, _tileDns, _tileRst, _tileQuic,
            advSettingsCard,
            _btnCleanDriver, _btnAdvAuto, _btnAdvTest, _btnOpenLog,
            logCard
        ]);

        Controls.AddRange([lblTitle, lblSub, _statusBadge, _tabBar, _panelSimple, _panelAdvanced]);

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

        ApplyTheme(initialTheme, saveSettings: false);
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
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!_userSettings.AutoDetectCompleted)
        {
            _ = RunAutoDetectAsync(isFirstLaunch: true);
        }
    }

    private void SwitchSection(int index)
    {
        _panelSimple.Visible = index == 0;
        _panelAdvanced.Visible = index == 1;
    }

    private void AddToggleRowLabels(FluentCard card, int y, string title, string subtitle, FluentToggleSwitch sw)
    {
        var lblMain = new Label
        {
            Text = title,
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8.75f, FontStyle.Bold),
            Location = new Point(16, y + 2),
            AutoSize = true,
            Cursor = Cursors.Hand
        };
        lblMain.Click += (_, _) => { if (sw.Enabled) sw.Checked = !sw.Checked; };
        _cardPrimaryLabels.Add(lblMain);

        var lblDesc = new Label
        {
            Text = $"• {subtitle}",
            Font = FluentGraphics.TryCreateFont("Segoe UI Variable Text", 8f, FontStyle.Regular),
            Location = new Point(176, y + 3),
            Size = new Size(240, 18),
            AutoEllipsis = true,
            Cursor = Cursors.Hand
        };
        lblDesc.Click += (_, _) => { if (sw.Enabled) sw.Checked = !sw.Checked; };
        _cardMutedLabels.Add(lblDesc);

        card.Controls.Add(lblMain);
        card.Controls.Add(lblDesc);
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
        if (WindowState == FormWindowState.Minimized && _swMinimizeToTray.Checked)
        {
            Hide();
        }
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
