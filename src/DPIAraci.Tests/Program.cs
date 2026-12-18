using System.Buffers.Binary;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using DPIAraci;

int passed = 0;
int failed = 0;

void Assert(bool condition, string name)
{
    if (condition)
    {
        passed++;
        Console.WriteLine($"[PASS] {name}");
    }
    else
    {
        failed++;
        Console.WriteLine($"[FAIL] {name}");
    }
}

byte[] BuildTlsClientHelloPayload(string hostname)
{
    byte[] hostBytes = Encoding.ASCII.GetBytes(hostname);
    int sniBodyLen = 2 + 1 + 2 + hostBytes.Length;
    int totalExtLen = 4 + sniBodyLen;
    int helloBodyLen = 2 + 32 + 1 + 2 + 2 + 1 + 1 + 2 + totalExtLen;
    int handshakeLen = 4 + helloBodyLen;
    int totalLen = 5 + handshakeLen;

    byte[] payload = new byte[totalLen];
    int p = 0;

    payload[p++] = 0x16;
    payload[p++] = 0x03;
    payload[p++] = 0x01;
    BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(p, 2), (ushort)handshakeLen);
    p += 2;

    payload[p++] = 0x01;
    payload[p++] = 0x00;
    BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(p, 2), (ushort)helloBodyLen);
    p += 2;

    payload[p++] = 0x03;
    payload[p++] = 0x03;
    for (int i = 0; i < 32; i++) payload[p++] = (byte)(i + 1);
    payload[p++] = 0;

    BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(p, 2), 2);
    p += 2;
    payload[p++] = 0x13;
    payload[p++] = 0x01;
    payload[p++] = 1;
    payload[p++] = 0;

    BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(p, 2), (ushort)totalExtLen);
    p += 2;
    BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(p, 2), 0x0000);
    p += 2;
    BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(p, 2), (ushort)sniBodyLen);
    p += 2;
    BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(p, 2), (ushort)(1 + 2 + hostBytes.Length));
    p += 2;
    payload[p++] = 0x00;
    BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(p, 2), (ushort)hostBytes.Length);
    p += 2;
    hostBytes.CopyTo(payload.AsSpan(p));

    return payload;
}

byte[] WrapIpv4Tcp(byte[] dstIp, ushort srcPort, ushort dstPort, uint seq, byte[] payload, ushort ipId = 0x1234, byte tcpFlags = 0x18)
{
    int totalLen = 20 + 20 + payload.Length;
    byte[] pkt = new byte[totalLen];
    pkt[0] = 0x45;
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(2, 2), (ushort)totalLen);
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(4, 2), ipId);
    pkt[8] = 128;
    pkt[9] = PacketProcessor.ProtoTcp;
    new byte[] { 192, 168, 1, 107 }.CopyTo(pkt.AsSpan(12, 4));
    dstIp.CopyTo(pkt.AsSpan(16, 4));

    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(20, 2), srcPort);
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(22, 2), dstPort);
    BinaryPrimitives.WriteUInt32BigEndian(pkt.AsSpan(24, 4), seq);
    BinaryPrimitives.WriteUInt32BigEndian(pkt.AsSpan(28, 4), 200000);
    pkt[32] = 0x50;
    pkt[33] = tcpFlags;
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(34, 2), 65535);
    payload.CopyTo(pkt.AsSpan(40));
    return pkt;
}

byte[] WrapIpv6Tcp(ushort srcPort, ushort dstPort, uint seq, byte[] payload)
{
    int tcpAndPayloadLen = 20 + payload.Length;
    byte[] pkt = new byte[40 + tcpAndPayloadLen];
    pkt[0] = 0x60;
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(4, 2), (ushort)tcpAndPayloadLen);
    pkt[6] = PacketProcessor.ProtoTcp;
    pkt[7] = 128;
    pkt[8] = 0x2A; pkt[23] = 0x01;
    pkt[24] = 0x26; pkt[39] = 0x02;

    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(40, 2), srcPort);
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(42, 2), dstPort);
    BinaryPrimitives.WriteUInt32BigEndian(pkt.AsSpan(44, 4), seq);
    BinaryPrimitives.WriteUInt32BigEndian(pkt.AsSpan(48, 4), 200000);
    pkt[52] = 0x50;
    pkt[53] = 0x18;
    payload.CopyTo(pkt.AsSpan(60));
    return pkt;
}

byte[] WrapIpv4Udp(byte[] srcIp, byte[] dstIp, ushort srcPort, ushort dstPort, byte[] payload)
{
    int udpLen = 8 + payload.Length;
    int totalLen = 20 + udpLen;
    byte[] pkt = new byte[totalLen];
    pkt[0] = 0x45;
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(2, 2), (ushort)totalLen);
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(4, 2), 0x4321);
    pkt[8] = 64;
    pkt[9] = PacketProcessor.ProtoUdp;
    srcIp.CopyTo(pkt.AsSpan(12, 4));
    dstIp.CopyTo(pkt.AsSpan(16, 4));

    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(20, 2), srcPort);
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(22, 2), dstPort);
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(24, 2), (ushort)udpLen);
    payload.CopyTo(pkt.AsSpan(28));
    return pkt;
}

byte[] WrapIpv6Udp(byte[] srcIp, byte[] dstIp, ushort srcPort, ushort dstPort, byte[] payload)
{
    int udpLen = 8 + payload.Length;
    byte[] pkt = new byte[40 + udpLen];
    pkt[0] = 0x60;
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(4, 2), (ushort)udpLen);
    pkt[6] = PacketProcessor.ProtoUdp;
    pkt[7] = 64;
    srcIp.CopyTo(pkt.AsSpan(8, 16));
    dstIp.CopyTo(pkt.AsSpan(24, 16));

    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(40, 2), srcPort);
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(42, 2), dstPort);
    BinaryPrimitives.WriteUInt16BigEndian(pkt.AsSpan(44, 2), (ushort)udpLen);
    payload.CopyTo(pkt.AsSpan(48));
    return pkt;
}

// 1. WinDivertAddress size & checksum flags
Assert(Marshal.SizeOf<WinDivertAddress>() == 80, "WinDivertAddress size == 80 bytes");
{
    WinDivertAddress addr = default;
    addr.IsOutbound = true;
    addr.HasIpChecksum = true;
    addr.HasTcpChecksum = true;
    addr.HasUdpChecksum = true;
    Assert(addr.Flags == (0x02 | 0x20 | 0x40 | 0x80), "WinDivertAddress checksum flags map to bits 5,6,7");
}

// 2. TLS SNI extraction
{
    byte[] discordHello = BuildTlsClientHelloPayload("discord.com");
    bool ok1 = PacketProcessor.TryFindTlsSni(discordHello, out int off1, out int len1, out string? host1);
    Assert(ok1 && host1 == "discord.com" && off1 > 44 && len1 == "discord.com".Length, "TLS SNI extracts discord.com");

    byte[] robloxHello = BuildTlsClientHelloPayload("www.roblox.com");
    bool ok2 = PacketProcessor.TryFindTlsSni(robloxHello, out int off2, out int len2, out string? host2);
    Assert(ok2 && host2 == "www.roblox.com" && off2 > 44 && len2 == "www.roblox.com".Length, "TLS SNI extracts www.roblox.com");
}

// 3. IPv4 2-byte reverse split + TTL 5 fake packet (TurkiyeVarsayilan)
{
    byte[] payload = BuildTlsClientHelloPayload("discord.com");
    PacketProcessor.TryFindTlsSni(payload, out int sniOff, out int sniLen, out _);
    uint origSeq = 100000;
    byte[] pkt = WrapIpv4Tcp([162, 159, 135, 232], 54321, 443, origSeq, payload);
    PacketProcessor.TryParsePacket(pkt, out var info);

    var settings = DpiSettings.FromPreset(DpiPreset.TurkiyeVarsayilan, DnsProvider.YandexPrimary, true, true);
    List<GeneratedPacket> outPkts = PacketProcessor.BuildSplitTcpPackets(pkt, info, settings.TlsSplitPosition, sniOff, sniLen, settings);

    Assert(outPkts.Count == 3, "TurkiyeVarsayilan produces 3 packets (fake + seg2 + seg1)");
    byte[] fake = outPkts[0].Data;
    byte[] seg2 = outPkts[1].Data;
    byte[] seg1 = outPkts[2].Data;

    Assert(fake[8] == 4 && outPkts[0].CorruptTcpChecksum, "Fake packet has TTL = 4 and CorruptTcpChecksum");
    PacketProcessor.TryFindTlsSni(fake.AsSpan(40), out _, out _, out string? fakeSni);
    Assert(fakeSni != null && fakeSni != "discord.com" && fakeSni.Length == "discord.com".Length, "Fake packet SNI replaced");

    ushort seg1IpLen = BinaryPrimitives.ReadUInt16BigEndian(seg1.AsSpan(2, 2));
    ushort seg2IpLen = BinaryPrimitives.ReadUInt16BigEndian(seg2.AsSpan(2, 2));
    Assert(seg1IpLen == 42 && seg2IpLen == 40 + (payload.Length - 2), "2-byte split produces seg1=2B and seg2=rest");
    Assert(BinaryPrimitives.ReadUInt32BigEndian(seg2.AsSpan(24, 4)) == origSeq + 2, "seg2 seq == origSeq + 2 and emitted before seg1");

    byte[] reassembled = [.. seg1.AsSpan(40), .. seg2.AsSpan(40)];
    Assert(reassembled.AsSpan().SequenceEqual(payload), "IPv4 2-byte reverse split reassembly matches original");
}

// 4. Mod -9 (WrongChecksum + WrongSeq, no TTL) & IPv6
{
    byte[] payload = BuildTlsClientHelloPayload("www.roblox.com");
    PacketProcessor.TryFindTlsSni(payload, out int sniOff, out int sniLen, out _);
    uint origSeq = 500000;
    byte[] pkt = WrapIpv6Tcp(55555, 443, origSeq, payload);
    PacketProcessor.TryParsePacket(pkt, out var info);

    var settings = DpiSettings.FromPreset(DpiPreset.TurkiyeMod9, DnsProvider.YandexPrimary, true, true);
    List<GeneratedPacket> outPkts = PacketProcessor.BuildSplitTcpPackets(pkt, info, settings.TlsSplitPosition, sniOff, sniLen, settings);

    Assert(outPkts.Count == 3 && outPkts[0].CorruptTcpChecksum, "TurkiyeMod9 marks fake packet CorruptTcpChecksum");
    byte[] fake = outPkts[0].Data;
    Assert(fake[7] == 128, "TurkiyeMod9 keeps original IPv6 HopLimit");
    Assert(BinaryPrimitives.ReadUInt32BigEndian(fake.AsSpan(44, 4)) == unchecked(origSeq - 0x10000u), "Fake TCP seq decremented by 0x10000");
    Assert(BinaryPrimitives.ReadUInt32BigEndian(fake.AsSpan(48, 4)) == unchecked(200000u - 0x10000u), "Fake TCP ack decremented by 0x10000");

    byte[] seg2 = outPkts[1].Data;
    byte[] seg1 = outPkts[2].Data;
    byte[] reassembled = [.. seg1.AsSpan(60), .. seg2.AsSpan(60)];
    Assert(reassembled.AsSpan().SequenceEqual(payload), "IPv6 2-byte reverse split reassembly matches original");
}

// 5. 3-way double split (byte 2 + sniMid) in reverse order
{
    byte[] payload = BuildTlsClientHelloPayload("discord.com");
    PacketProcessor.TryFindTlsSni(payload, out int sniOff, out int sniLen, out _);
    uint origSeq = 900000;
    byte[] pkt = WrapIpv4Tcp([162, 159, 135, 232], 51111, 443, origSeq, payload);
    PacketProcessor.TryParsePacket(pkt, out var info);

    var settings = DpiSettings.FromPreset(DpiPreset.AgresifCiftParcalama, DnsProvider.YandexPrimary, true, true);
    List<GeneratedPacket> outPkts = PacketProcessor.BuildSplitTcpPackets(pkt, info, settings.TlsSplitPosition, sniOff, sniLen, settings);

    Assert(outPkts.Count == 4 && outPkts[0].CorruptTcpChecksum, "AgresifCiftParcalama produces 4 packets (fake + seg3 + seg2 + seg1)");
    byte[] seg3 = outPkts[1].Data;
    byte[] seg2 = outPkts[2].Data;
    byte[] seg1 = outPkts[3].Data;
    byte[] reassembled = [.. seg1.AsSpan(40), .. seg2.AsSpan(40), .. seg3.AsSpan(40)];
    Assert(reassembled.AsSpan().SequenceEqual(payload), "3-way double split reverse reassembly matches original");
}

// 6. IPv4 DNS NAT outbound & inbound roundtrip
{
    byte[] dnsQuery = [0xAB, 0xCD, 0x01, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];
    byte[] clientIp = [192, 168, 1, 107];
    byte[] routerDnsIp = [192, 168, 1, 1];
    byte[] yandexIp = IPAddress.Parse("77.88.8.8").GetAddressBytes();

    byte[] outPkt = WrapIpv4Udp(clientIp, routerDnsIp, 59123, 53, dnsQuery);
    bool okOut = PacketProcessor.RewriteDnsOutboundV4(outPkt, yandexIp, 1253, out byte[] origDstIp, out ushort origDstPort);
    Assert(okOut && origDstIp.SequenceEqual(routerDnsIp) && origDstPort == 53
           && outPkt.AsSpan(16, 4).SequenceEqual(yandexIp)
           && BinaryPrimitives.ReadUInt16BigEndian(outPkt.AsSpan(22, 2)) == 1253,
        "IPv4 DNS NAT outbound rewrites dst to 77.88.8.8:1253");

    byte[] inPkt = WrapIpv4Udp(yandexIp, clientIp, 1253, 59123, dnsQuery);
    bool okIn = PacketProcessor.RewriteDnsInboundV4(inPkt, origDstIp, origDstPort);
    Assert(okIn && inPkt.AsSpan(12, 4).SequenceEqual(routerDnsIp)
           && BinaryPrimitives.ReadUInt16BigEndian(inPkt.AsSpan(20, 2)) == 53,
        "IPv4 DNS NAT inbound restores src to 192.168.1.1:53");
}

// 7. IPv6 Link-Local DNS NAT outbound & inbound roundtrip
{
    byte[] dnsQuery = [0xAB, 0xCD, 0x01, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];
    byte[] linkLocalClient = IPAddress.Parse("fe80::5cc5:fb92:f88b:b180").GetAddressBytes();
    byte[] linkLocalRouter = IPAddress.Parse("fe80::1").GetAddressBytes();
    byte[] globalClient = IPAddress.Parse("2a00:1d34:74ce:e900:f460:3935:49aa:d28d").GetAddressBytes();
    byte[] yandexV6 = IPAddress.Parse("2a02:6b8::feed:0ff").GetAddressBytes();

    byte[] noGlobalPkt = WrapIpv6Udp(linkLocalClient, linkLocalRouter, 60111, 53, dnsQuery);
    bool failWithoutGlobal = !PacketProcessor.RewriteDnsOutboundV6(noGlobalPkt, yandexV6, 1253, Array.Empty<byte>(), out _, out _, out _);
    Assert(failWithoutGlobal, "IPv6 link-local DNS NAT rejects when no global IPv6 is present");

    byte[] outPkt6 = WrapIpv6Udp(linkLocalClient, linkLocalRouter, 60111, 53, dnsQuery);
    bool okOut6 = PacketProcessor.RewriteDnsOutboundV6(outPkt6, yandexV6, 1253, globalClient, out byte[] origSrc6, out byte[] origDst6, out ushort origPort6);
    Assert(okOut6 && outPkt6.AsSpan(8, 16).SequenceEqual(globalClient)
           && outPkt6.AsSpan(24, 16).SequenceEqual(yandexV6)
           && BinaryPrimitives.ReadUInt16BigEndian(outPkt6.AsSpan(42, 2)) == 1253,
        "IPv6 link-local DNS NAT translates src to global IPv6 and dst to Yandex IPv6:1253");

    byte[] inPkt6 = WrapIpv6Udp(yandexV6, globalClient, 1253, 60111, dnsQuery);
    bool okIn6 = PacketProcessor.RewriteDnsInboundV6(inPkt6, origSrc6, origDst6, origPort6);
    Assert(okIn6 && inPkt6.AsSpan(8, 16).SequenceEqual(linkLocalRouter)
           && inPkt6.AsSpan(24, 16).SequenceEqual(linkLocalClient)
           && BinaryPrimitives.ReadUInt16BigEndian(inPkt6.AsSpan(40, 2)) == 53,
        "IPv6 DNS NAT inbound restores link-local src/dst IPs and port 53");
}

// 8. Passive DPI TCP RST detection
{
    byte[] rstId0 = WrapIpv4Tcp([162, 159, 135, 232], 443, 55000, 1, [], ipId: 0, tcpFlags: 0x14);
    byte[] rstId1 = WrapIpv4Tcp([162, 159, 135, 232], 443, 55000, 1, [], ipId: 1, tcpFlags: 0x04);
    byte[] normalAck = WrapIpv4Tcp([162, 159, 135, 232], 443, 55000, 1, [], ipId: 0, tcpFlags: 0x10);
    byte[] rstOtherId = WrapIpv4Tcp([162, 159, 135, 232], 443, 55000, 1, [], ipId: 1234, tcpFlags: 0x04);

    PacketProcessor.TryParsePacket(rstId0, out var i0);
    PacketProcessor.TryParsePacket(rstId1, out var i1);
    PacketProcessor.TryParsePacket(normalAck, out var i2);
    PacketProcessor.TryParsePacket(rstOtherId, out var i3);

    Assert(PacketProcessor.IsPassiveDpiRst(rstId0, i0)
           && PacketProcessor.IsPassiveDpiRst(rstId1, i1)
           && !PacketProcessor.IsPassiveDpiRst(normalAck, i2)
           && !PacketProcessor.IsPassiveDpiRst(rstOtherId, i3),
        "IsPassiveDpiRst matches ip.Id 0/1 RST from 443/80 and ignores normal packets");
}

// 9. TryParsePacket clamps PayloadLength to IPv4 TotalLength when trailing padding exists
{
    byte[] raw = WrapIpv4Tcp([162, 159, 135, 232], 55111, 443, 1, [0xAA, 0xBB, 0xCC]);
    byte[] padded = new byte[raw.Length + 6];
    raw.CopyTo(padded, 0); // IPv4 TotalLength remains raw.Length (43), trailing 6 bytes are padding
    bool ok = PacketProcessor.TryParsePacket(padded, out var info);
    Assert(ok && info.PayloadLength == 3, "TryParsePacket clamps PayloadLength to IPv4 TotalLength");
}

// 10. SettingsStore roundtrip and corrupt/missing fallback
{
    string tmpDir = Path.Combine(Path.GetTempPath(), "dpi_test_" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tmpDir);
    try
    {
        string missingPath = Path.Combine(tmpDir, "missing.json");
        AppUserSettings def = SettingsStore.Load(missingPath);
        Assert(def.Preset == DpiPreset.TurkiyeVarsayilan && !def.AutoDetectCompleted, "SettingsStore returns defaults when file missing");

        string settingsPath = Path.Combine(tmpDir, "ayarlar.json");
        var custom = new AppUserSettings
        {
            Preset = DpiPreset.TurkiyeMod9,
            DnsProvider = DnsProvider.YandexSecondary,
            EnableDnsBypass = false,
            BlockQuic = false,
            MinimizeToTray = true,
            AutoDetectCompleted = true,
            ThemeName = "Vaporwave"
        };
        SettingsStore.Save(custom, settingsPath);
        AppUserSettings loaded = SettingsStore.Load(settingsPath);
        Assert(loaded.Preset == DpiPreset.TurkiyeMod9
               && loaded.DnsProvider == DnsProvider.YandexSecondary
               && !loaded.EnableDnsBypass
               && !loaded.BlockQuic
               && loaded.MinimizeToTray
               && loaded.AutoDetectCompleted
               && loaded.ThemeName == "Vaporwave",
            "SettingsStore Save/Load roundtrip preserves all fields including ThemeName");

        string corruptPath = Path.Combine(tmpDir, "corrupt.json");
        File.WriteAllText(corruptPath, "{ invalid json !!!");
        AppUserSettings corruptFallback = SettingsStore.Load(corruptPath);
        Assert(corruptFallback.Preset == DpiPreset.TurkiyeVarsayilan, "SettingsStore falls back to defaults on corrupt JSON");
    }
    finally
    {
        try { Directory.Delete(tmpDir, true); } catch { }
    }
}

// 11. DiagnosticLogger writes Turkish issue/cause/fix lines and rotates when exceeding maxBytes
{
    string tmpDir = Path.Combine(Path.GetTempPath(), "dpi_log_" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tmpDir);
    try
    {
        string logPath = Path.Combine(tmpDir, "sorun_gunlugu.log");
        var logger = new DiagnosticLogger(logPath, maxBytes: 1024);
        logger.LogIssue("Test sorunu", "Test nedeni", "Test çözümü");
        string content = File.ReadAllText(logPath, Encoding.UTF8);
        Assert(content.Contains("[SORUN] Test sorunu")
               && content.Contains("Olası Neden : Test nedeni")
               && content.Contains("Önerilen Çözüm: Test çözümü"),
            "DiagnosticLogger writes structured Turkish issue/cause/fix");

        for (int i = 0; i < 30; i++)
            logger.LogEvent("TEST", $"Satır {i} - uzun test mesajı önbellek dolum kontrolü için yazılıyor");

        long finalSize = new FileInfo(logPath).Length;
        string rotated = File.ReadAllText(logPath, Encoding.UTF8);
        Assert(finalSize <= 1024 && rotated.Contains("kırpıldı"),
            "DiagnosticLogger rotates log when exceeding maxBytes");
    }
    finally
    {
        try { Directory.Delete(tmpDir, true); } catch { }
    }
}

// 12. ThemeCssParser & ThemeManager load built-in + custom .css themes
{
    string css = @"
    /* comment */
    :root {
      --name: Ozel Aero;
      --light: true;
      --style: aero;
      --canvas-top: #112233;
      --accent: #00AABB;
    }";
    AppTheme parsed = ThemeCssParser.Parse(css, ThemeManager.FluentDark);
    Assert(parsed.Name == "Ozel Aero"
           && parsed.IsLight
           && parsed.Style == ThemeVisualStyle.FrutigerAero
           && parsed.CanvasTop.R == 0x11 && parsed.CanvasTop.G == 0x22 && parsed.CanvasTop.B == 0x33
           && parsed.Accent.R == 0x00 && parsed.Accent.G == 0xAA && parsed.Accent.B == 0xBB,
        "ThemeCssParser parses :root variables, style, light flag, and hex colors");

    string tmpThemes = Path.Combine(Path.GetTempPath(), "dpi_themes_" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(tmpThemes);
    try
    {
        File.WriteAllText(Path.Combine(tmpThemes, "custom.css"), ":root { --name: Neon Test; --style: vaporwave; --accent: #FF00AA; }");
        List<AppTheme> all = ThemeManager.LoadAllThemes(tmpThemes);
        Assert(all.Count == 6 && ThemeManager.FindByName(all, "Neon Test").Style == ThemeVisualStyle.Vaporwave,
            "ThemeManager loads 5 built-in themes plus custom .css file");
    }
    finally
    {
        try { Directory.Delete(tmpThemes, true); } catch { }
    }
}

// 13. IsSafeBypassDomain exempts unblocked Google/Microsoft/Apple/GitHub domains cleanly
{
    Assert(PacketProcessor.IsSafeBypassDomain("daily-cloudcode-pa.googleapis.com")
           && PacketProcessor.IsSafeBypassDomain("google.com")
           && PacketProcessor.IsSafeBypassDomain("GITHUB.COM.")
           && !PacketProcessor.IsSafeBypassDomain("discord.com")
           && !PacketProcessor.IsSafeBypassDomain("www.roblox.com")
           && !PacketProcessor.IsSafeBypassDomain("evilgoogleapis.com"),
        "IsSafeBypassDomain matches safelisted domains with strict boundary check");
}

// 14. TryParseDnsQueryName + Gaming platforms safelist
{
    byte[] BuildDnsQ(string domain)
    {
        var list = new List<byte> { 0x12, 0x34, 0x01, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 };
        foreach (string label in domain.Split('.'))
        {
            byte[] b = Encoding.ASCII.GetBytes(label);
            list.Add((byte)b.Length);
            list.AddRange(b);
        }
        list.Add(0);
        list.AddRange([0x00, 0x01, 0x00, 0x01]);
        return list.ToArray();
    }

    Assert(PacketProcessor.TryParseDnsQueryName(BuildDnsQ("gosredirector.ea.com"), out string? q1)
           && q1 == "gosredirector.ea.com"
           && PacketProcessor.IsSafeBypassDomain(q1),
        "DNS parser + safelist detects BF1/EA (gosredirector.ea.com)");

    Assert(PacketProcessor.TryParseDnsQueryName(BuildDnsQ("api.epicgames.dev"), out string? q2)
           && q2 == "api.epicgames.dev"
           && PacketProcessor.IsSafeBypassDomain(q2),
        "DNS parser + safelist detects Squad/Epic (api.epicgames.dev)");

    Assert(PacketProcessor.TryParseDnsQueryName(BuildDnsQ("api.steampowered.com"), out string? q3)
           && q3 == "api.steampowered.com"
           && PacketProcessor.IsSafeBypassDomain(q3),
        "DNS parser + safelist detects Steam (api.steampowered.com)");

    Assert(PacketProcessor.TryParseDnsQueryName(BuildDnsQ("discord.com"), out string? q4)
           && q4 == "discord.com"
           && !PacketProcessor.IsSafeBypassDomain(q4),
        "DNS parser keeps discord.com routed via Yandex NAT");

    Assert(!PacketProcessor.TryParseDnsQueryName([0x01, 0x02, 0x03], out _)
           && !PacketProcessor.TryParseDnsQueryName([0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 99, 65, 66, 67, 0], out _),
        "DNS parser safely rejects truncated/malformed queries");
}

Console.WriteLine($"Summary: {passed} passed, {failed} failed.");
return failed == 0 ? 0 : 1;
