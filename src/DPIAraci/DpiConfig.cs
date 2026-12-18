namespace DPIAraci;

public enum DpiPreset
{
    TurkiyeVarsayilan,
    TurkiyeMod9,
    SuperonlineTtl3,
    AgresifCiftParcalama,
    SadeceTersParcalama
}

public enum DnsProvider
{
    YandexPrimary,
    YandexSecondary
}

public sealed record DnsServerConfig(string Ipv4, string Ipv6, ushort Port);

public sealed record DpiSettings
{
    public DpiPreset Preset { get; init; } = DpiPreset.TurkiyeVarsayilan;
    public DnsProvider DnsProvider { get; init; } = DnsProvider.YandexPrimary;
    public bool EnableDnsBypass { get; init; } = true;
    public bool BlockQuic { get; init; } = true;
    public int TlsSplitPosition { get; init; } = 2;
    public bool DoubleSplitWithSni { get; init; }
    public bool EnableFakePacket { get; init; } = true;
    public byte FakeTtl { get; init; } = 4;
    public bool UseWrongChecksum { get; init; } = true;
    public bool UseWrongSeq { get; init; }
    public bool ReverseSplitOrder { get; init; } = true;
    public bool BlockPassiveRst { get; init; } = true;
    public bool EnableHttpHostObfuscation { get; init; } = true;

    public DnsServerConfig GetDnsServer() => DnsProvider switch
    {
        DnsProvider.YandexSecondary => new DnsServerConfig("77.88.8.1", "2a02:6b8:0:1::feed:0ff", 1253),
        _ => new DnsServerConfig("77.88.8.8", "2a02:6b8::feed:0ff", 1253)
    };

    public static DpiSettings FromPreset(
        DpiPreset preset,
        DnsProvider dnsProvider,
        bool enableDnsBypass,
        bool blockQuic)
    {
        return preset switch
        {
            DpiPreset.TurkiyeVarsayilan => new DpiSettings
            {
                Preset = preset,
                DnsProvider = dnsProvider,
                EnableDnsBypass = enableDnsBypass,
                BlockQuic = blockQuic,
                TlsSplitPosition = 2,
                DoubleSplitWithSni = false,
                EnableFakePacket = true,
                FakeTtl = 4,
                UseWrongChecksum = true,
                UseWrongSeq = false,
                ReverseSplitOrder = true,
                BlockPassiveRst = true,
                EnableHttpHostObfuscation = true
            },
            DpiPreset.TurkiyeMod9 => new DpiSettings
            {
                Preset = preset,
                DnsProvider = dnsProvider,
                EnableDnsBypass = enableDnsBypass,
                BlockQuic = blockQuic,
                TlsSplitPosition = 2,
                DoubleSplitWithSni = false,
                EnableFakePacket = true,
                FakeTtl = 0,
                UseWrongChecksum = true,
                UseWrongSeq = true,
                ReverseSplitOrder = true,
                BlockPassiveRst = true,
                EnableHttpHostObfuscation = true
            },
            DpiPreset.SuperonlineTtl3 => new DpiSettings
            {
                Preset = preset,
                DnsProvider = dnsProvider,
                EnableDnsBypass = enableDnsBypass,
                BlockQuic = blockQuic,
                TlsSplitPosition = 2,
                DoubleSplitWithSni = false,
                EnableFakePacket = true,
                FakeTtl = 3,
                UseWrongChecksum = true,
                UseWrongSeq = false,
                ReverseSplitOrder = true,
                BlockPassiveRst = true,
                EnableHttpHostObfuscation = true
            },
            DpiPreset.AgresifCiftParcalama => new DpiSettings
            {
                Preset = preset,
                DnsProvider = dnsProvider,
                EnableDnsBypass = enableDnsBypass,
                BlockQuic = blockQuic,
                TlsSplitPosition = 2,
                DoubleSplitWithSni = true,
                EnableFakePacket = true,
                FakeTtl = 5,
                UseWrongChecksum = true,
                UseWrongSeq = true,
                ReverseSplitOrder = true,
                BlockPassiveRst = true,
                EnableHttpHostObfuscation = true
            },
            DpiPreset.SadeceTersParcalama => new DpiSettings
            {
                Preset = preset,
                DnsProvider = dnsProvider,
                EnableDnsBypass = enableDnsBypass,
                BlockQuic = blockQuic,
                TlsSplitPosition = 2,
                DoubleSplitWithSni = false,
                EnableFakePacket = false,
                FakeTtl = 0,
                UseWrongChecksum = false,
                UseWrongSeq = false,
                ReverseSplitOrder = true,
                BlockPassiveRst = true,
                EnableHttpHostObfuscation = true
            },
            _ => new DpiSettings
            {
                Preset = DpiPreset.TurkiyeVarsayilan,
                DnsProvider = dnsProvider,
                EnableDnsBypass = enableDnsBypass,
                BlockQuic = blockQuic
            }
        };
    }
}

public sealed record PresetOption(DpiPreset Preset, string DisplayName)
{
    public override string ToString() => DisplayName;
}

public sealed record DnsOption(DnsProvider Provider, string DisplayName)
{
    public override string ToString() => DisplayName;
}

public static class DpiUiOptions
{
    public static readonly PresetOption[] Presets =
    [
        new(DpiPreset.TurkiyeVarsayilan, "Türkiye Varsayılan — Mod -5 + TTL 4 Güvenli (Önerilen)"),
        new(DpiPreset.TurkiyeMod9, "Türkiye / Superonline — Mod -9 (TTL Yok, Yanlış Checksum + Seq)"),
        new(DpiPreset.SuperonlineTtl3, "Superonline / Vodafone — TTL 3 + Ters 2-Byte Parçalama"),
        new(DpiPreset.AgresifCiftParcalama, "Agresif — Çift Parçalama (2-Byte + SNI) + TTL 5 + Yanlış Checksum"),
        new(DpiPreset.SadeceTersParcalama, "Sadece Ters 2-Byte Parçalama (Sahte Paketsiz)")
    ];

    public static readonly DnsOption[] DnsProviders =
    [
        new(DnsProvider.YandexPrimary, "Yandex DNS 77.88.8.8:1253 + IPv6 (Türkiye Önerilen)"),
        new(DnsProvider.YandexSecondary, "Yandex Yedek 77.88.8.1:1253 + IPv6")
    ];
}
