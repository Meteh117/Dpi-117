using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace Dpi117;

public sealed class DpiEngine : IDisposable
{
    private readonly record struct DnsNatV4Entry(byte[] OrigDstIp, ushort OrigDstPort, DateTime CreatedUtc);
    private readonly record struct DnsNatV6Entry(byte[] OrigSrcIp, byte[] OrigDstIp, ushort OrigDstPort, DateTime CreatedUtc);

    private readonly object _stateLock = new();
    private readonly object _sendLock = new();
    private readonly ConcurrentDictionary<ushort, DnsNatV4Entry> _natV4 = new();
    private readonly ConcurrentDictionary<ushort, DnsNatV6Entry> _natV6 = new();

    private IntPtr _handle = WinDivertNative.InvalidHandle;
    private CancellationTokenSource? _cts;
    private Thread? _workerThread;
    private volatile byte[] _localGlobalIpv6 = Array.Empty<byte>();

    private long _tlsCount;
    private long _httpCount;
    private long _dnsCount;
    private long _rstCount;
    private long _quicCount;

    public bool IsRunning
    {
        get
        {
            lock (_stateLock)
                return _handle != WinDivertNative.InvalidHandle;
        }
    }

    public long TlsBypassedCount => Interlocked.Read(ref _tlsCount);
    public long HttpBypassedCount => Interlocked.Read(ref _httpCount);
    public long DnsResolvedCount => Interlocked.Read(ref _dnsCount);
    public long RstBlockedCount => Interlocked.Read(ref _rstCount);
    public long QuicDroppedCount => Interlocked.Read(ref _quicCount);

    public event Action<string>? LogMessage;

    public static string BuildFilter(DpiSettings settings)
    {
        DnsServerConfig dns = settings.GetDnsServer();

        var outboundParts = new List<string>
        {
            "(tcp.DstPort == 443 and tcp.PayloadLength > 0)",
            "(tcp.DstPort == 80 and tcp.PayloadLength > 0)"
        };

        if (settings.EnableDnsBypass)
            outboundParts.Add("(udp.DstPort == 53 and udp.PayloadLength > 0)");
        if (settings.BlockQuic)
            outboundParts.Add("(udp.DstPort == 443)");

        var branches = new List<string>
        {
            $"(outbound and ({string.Join(" or ", outboundParts)}))"
        };

        if (settings.EnableDnsBypass)
        {
            branches.Add($"(inbound and ((ip and ip.SrcAddr == {dns.Ipv4} and udp.SrcPort == {dns.Port}) or (ipv6 and ipv6.SrcAddr == {dns.Ipv6} and udp.SrcPort == {dns.Port})))");
        }

        if (settings.BlockPassiveRst)
        {
            branches.Add("(inbound and ip and tcp and (tcp.SrcPort == 443 or tcp.SrcPort == 80) and tcp.Rst and (ip.Id == 0 or ip.Id == 1))");
        }

        return $"!impostor and !loopback and ({string.Join(" or ", branches)})";
    }

    public void Start(DpiSettings settings)
    {
        lock (_stateLock)
        {
            if (_handle != WinDivertNative.InvalidHandle)
                return;

            _natV4.Clear();
            _natV6.Clear();
            _localGlobalIpv6 = DetectGlobalIpv6Address();

            Interlocked.Exchange(ref _tlsCount, 0);
            Interlocked.Exchange(ref _httpCount, 0);
            Interlocked.Exchange(ref _dnsCount, 0);
            Interlocked.Exchange(ref _rstCount, 0);
            Interlocked.Exchange(ref _quicCount, 0);

            string filter = BuildFilter(settings);
            IntPtr handle = WinDivertNative.WinDivertOpen(filter, WinDivertLayer.Network, 0, 0);
            if (handle == WinDivertNative.InvalidHandle)
            {
                int err = Marshal.GetLastWin32Error();
                throw new InvalidOperationException(TranslateWinDivertError(err));
            }

            _handle = handle;
            _cts = new CancellationTokenSource();
            CancellationToken ct = _cts.Token;

            DnsServerConfig dns = settings.GetDnsServer();
            byte[] dns4Bytes = IPAddress.Parse(dns.Ipv4).GetAddressBytes();
            byte[] dns6Bytes = IPAddress.Parse(dns.Ipv6).GetAddressBytes();

            _workerThread = new Thread(() => PacketLoop(handle, settings, dns4Bytes, dns6Bytes, dns.Port, ct))
            {
                IsBackground = true,
                Priority = ThreadPriority.AboveNormal,
                Name = "Dpi-117.PacketLoop"
            };
            _workerThread.Start();
            NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
        }

        try { WinDivertNative.DnsFlushResolverCache(); } catch { }

        string ipv6Note = _localGlobalIpv6.Length == 16
            ? $"IPv6 aktif ({new IPAddress(_localGlobalIpv6)})"
            : "IPv6 genel adres yok (IPv4 DNS NAT öncelikli)";
        Log($"Motor başlatıldı. {ipv6Note}.");
    }

    public void Stop()
    {
        IntPtr handleToClose;
        Thread? threadToJoin;
        CancellationTokenSource? ctsToDispose;

        lock (_stateLock)
        {
            if (_handle == WinDivertNative.InvalidHandle)
                return;

            handleToClose = _handle;
            _handle = WinDivertNative.InvalidHandle;
            threadToJoin = _workerThread;
            _workerThread = null;
            ctsToDispose = _cts;
            _cts = null;
        }

        try { NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged; } catch { }
        try { ctsToDispose?.Cancel(); } catch { }
        try { WinDivertNative.WinDivertShutdown(handleToClose, WinDivertShutdownHow.Both); } catch { }

        if (threadToJoin != null && threadToJoin.IsAlive)
            threadToJoin.Join(2000);

        try { WinDivertNative.WinDivertClose(handleToClose); } catch { }
        try { ctsToDispose?.Dispose(); } catch { }
        _natV4.Clear();
        _natV6.Clear();
        try { WinDivertNative.DnsFlushResolverCache(); } catch { }

        Log("Motor durduruldu. İnternet bağlantınız normal ayarlarına döndü.");
    }

    private void PacketLoop(
        IntPtr handle,
        DpiSettings settings,
        byte[] dns4Bytes,
        byte[] dns6Bytes,
        ushort dnsPort,
        CancellationToken ct)
    {
        byte[] buffer = new byte[65535];

        while (!ct.IsCancellationRequested)
        {
            WinDivertAddress addr = default;
            if (!WinDivertNative.WinDivertRecv(handle, buffer, (uint)buffer.Length, out uint recvLen, ref addr))
            {
                int err = Marshal.GetLastWin32Error();
                if (ct.IsCancellationRequested || err == 995 || err == 6)
                    break;
                continue;
            }

            if (recvLen == 0)
                continue;

            ReadOnlySpan<byte> packetSpan = buffer.AsSpan(0, (int)recvLen);
            if (!PacketProcessor.TryParsePacket(packetSpan, out var info))
            {
                SendRaw(handle, buffer, recvLen, addr);
                continue;
            }

            // === INBOUND PACKETS ===
            if (!addr.IsOutbound)
            {
                // 1. Passive DPI TCP RST blocker
                if (settings.BlockPassiveRst && PacketProcessor.IsPassiveDpiRst(packetSpan, info))
                {
                    Interlocked.Increment(ref _rstCount);
                    continue; // Drop spoofed RST
                }

                // 2. Inbound DNS NAT reply restoration
                if (settings.EnableDnsBypass && info.Protocol == PacketProcessor.ProtoUdp && info.SrcPort == dnsPort)
                {
                    if (!info.IsIPv6 && _natV4.TryGetValue(info.DstPort, out var v4Entry))
                    {
                        byte[] reply = packetSpan.ToArray();
                        if (PacketProcessor.RewriteDnsInboundV4(reply, v4Entry.OrigDstIp, v4Entry.OrigDstPort))
                        {
                            SendWithChecksums(handle, reply, addr);
                            Interlocked.Increment(ref _dnsCount);
                            continue;
                        }
                    }
                    else if (info.IsIPv6 && _natV6.TryGetValue(info.DstPort, out var v6Entry))
                    {
                        byte[] reply = packetSpan.ToArray();
                        if (PacketProcessor.RewriteDnsInboundV6(reply, v6Entry.OrigSrcIp, v6Entry.OrigDstIp, v6Entry.OrigDstPort))
                        {
                            SendWithChecksums(handle, reply, addr);
                            Interlocked.Increment(ref _dnsCount);
                            continue;
                        }
                    }
                }

                SendRaw(handle, buffer, recvLen, addr);
                continue;
            }

            // === OUTBOUND PACKETS ===
            // 1. QUIC (UDP 443) drop -> forces browsers to TCP/TLS
            if (info.Protocol == PacketProcessor.ProtoUdp && info.DstPort == 443 && settings.BlockQuic)
            {
                Interlocked.Increment(ref _quicCount);
                continue;
            }

            // 2. Outbound DNS (UDP 53) WinDivert NAT redirection (skip unblocked cloud/gaming platforms for native EU/TR GeoDNS)
            if (info.Protocol == PacketProcessor.ProtoUdp && info.DstPort == 53 && settings.EnableDnsBypass && info.PayloadLength >= 12)
            {
                ReadOnlySpan<byte> dnsPayload = packetSpan.Slice(info.PayloadOffset, info.PayloadLength);
                if (PacketProcessor.TryParseDnsQueryName(dnsPayload, out string? qname) && PacketProcessor.IsSafeBypassDomain(qname))
                {
                    SendRaw(handle, buffer, recvLen, addr);
                    continue;
                }

                byte[] pkt = packetSpan.ToArray();
                if (!info.IsIPv6)
                {
                    if (PacketProcessor.RewriteDnsOutboundV4(pkt, dns4Bytes, dnsPort, out byte[] origDstIp, out ushort origDstPort))
                    {
                        PruneNatTablesIfNeeded();
                        _natV4[info.SrcPort] = new DnsNatV4Entry(origDstIp, origDstPort, DateTime.UtcNow);
                        SendWithChecksums(handle, pkt, addr);
                        continue;
                    }
                }
                else
                {
                    if (PacketProcessor.RewriteDnsOutboundV6(
                        pkt,
                        dns6Bytes,
                        dnsPort,
                        _localGlobalIpv6,
                        out byte[] origSrcIp,
                        out byte[] origDstIp,
                        out ushort origDstPort))
                    {
                        PruneNatTablesIfNeeded();
                        _natV6[info.SrcPort] = new DnsNatV6Entry(origSrcIp, origDstIp, origDstPort, DateTime.UtcNow);
                        SendWithChecksums(handle, pkt, addr);
                        continue;
                    }
                    else
                    {
                        // Link-local IPv6 query but no global IPv6 address available -> drop so Windows falls back to IPv4 NAT
                        continue;
                    }
                }
            }

            // 3. HTTPS (TCP 443) TLS ClientHello 2-byte reverse split + fake packet
            if (info.Protocol == PacketProcessor.ProtoTcp && info.DstPort == 443 && info.PayloadLength > 0)
            {
                ReadOnlySpan<byte> tcpPayload = packetSpan.Slice(info.PayloadOffset, info.PayloadLength);
                bool isClientHello = tcpPayload.Length >= 6
                                     && tcpPayload[0] == 0x16
                                     && tcpPayload[1] == 0x03
                                     && tcpPayload[5] == 0x01;

                if (isClientHello)
                {
                    PacketProcessor.TryFindTlsSni(tcpPayload, out int sniOffset, out int sniLength, out string? sniHost);
                    if (PacketProcessor.IsSafeBypassDomain(sniHost))
                    {
                        SendRaw(handle, buffer, recvLen, addr);
                        continue;
                    }

                    List<GeneratedPacket> segments = PacketProcessor.BuildSplitTcpPackets(
                        packetSpan,
                        info,
                        settings.TlsSplitPosition,
                        sniOffset,
                        sniLength,
                        settings);

                    foreach (GeneratedPacket gp in segments)
                    {
                        SendGeneratedPacket(handle, gp, addr);
                    }

                    Interlocked.Increment(ref _tlsCount);
                    continue;
                }
            }

            // 4. HTTP (TCP 80) Host obfuscation + split
            if (info.Protocol == PacketProcessor.ProtoTcp && info.DstPort == 80 && info.PayloadLength >= 16)
            {
                if (PacketProcessor.TryProcessHttpPacket(packetSpan, info, settings, out List<GeneratedPacket> httpSegments))
                {
                    foreach (GeneratedPacket gp in httpSegments)
                    {
                        SendGeneratedPacket(handle, gp, addr);
                    }

                    Interlocked.Increment(ref _httpCount);
                    continue;
                }
            }

            SendRaw(handle, buffer, recvLen, addr);
        }
    }

    private void SendGeneratedPacket(IntPtr handle, GeneratedPacket gp, WinDivertAddress addr)
    {
        lock (_sendLock)
        {
            if (!IsHandleActive(handle))
                return;

            addr.HasIpChecksum = false;
            addr.HasTcpChecksum = false;
            addr.HasUdpChecksum = false;

            WinDivertNative.WinDivertHelperCalcChecksums(gp.Data, (uint)gp.Data.Length, ref addr, 0);

            if (gp.CorruptTcpChecksum && gp.Data.Length >= 40)
            {
                int ipHdrLen = (gp.Data[0] >> 4) == 6 ? 40 : (gp.Data[0] & 0x0F) * 4;
                if (ipHdrLen + 18 <= gp.Data.Length)
                {
                    gp.Data[ipHdrLen + 16] ^= 0xFF;
                    gp.Data[ipHdrLen + 17] ^= 0xFF;
                    addr.HasTcpChecksum = true;
                }
            }

            WinDivertNative.WinDivertSend(handle, gp.Data, (uint)gp.Data.Length, out _, ref addr);
        }
    }

    private void SendRaw(IntPtr handle, byte[] packet, uint len, WinDivertAddress addr)
    {
        lock (_sendLock)
        {
            if (!IsHandleActive(handle))
                return;
            WinDivertNative.WinDivertSend(handle, packet, len, out _, ref addr);
        }
    }

    private void SendWithChecksums(IntPtr handle, byte[] packet, WinDivertAddress addr)
    {
        lock (_sendLock)
        {
            if (!IsHandleActive(handle))
                return;
            addr.HasIpChecksum = false;
            addr.HasTcpChecksum = false;
            addr.HasUdpChecksum = false;
            WinDivertNative.WinDivertHelperCalcChecksums(packet, (uint)packet.Length, ref addr, 0);
            WinDivertNative.WinDivertSend(handle, packet, (uint)packet.Length, out _, ref addr);
        }
    }

    private void OnNetworkAddressChanged(object? sender, EventArgs e)
    {
        _localGlobalIpv6 = DetectGlobalIpv6Address();
    }

    private void PruneNatTablesIfNeeded()
    {
        if (_natV4.Count > 64)
        {
            DateTime cutoff = DateTime.UtcNow.AddSeconds(-15);
            foreach (var kv in _natV4)
            {
                if (kv.Value.CreatedUtc < cutoff)
                    _natV4.TryRemove(kv.Key, out _);
            }
        }

        if (_natV6.Count > 64)
        {
            DateTime cutoff = DateTime.UtcNow.AddSeconds(-15);
            foreach (var kv in _natV6)
            {
                if (kv.Value.CreatedUtc < cutoff)
                    _natV6.TryRemove(kv.Key, out _);
            }
        }
    }

    private static byte[] DetectGlobalIpv6Address()
    {
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up)
                    continue;
                if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                    continue;

                IPInterfaceProperties props = ni.GetIPProperties();
                if (props.GatewayAddresses.Count == 0)
                    continue;

                foreach (UnicastIPAddressInformation uni in props.UnicastAddresses)
                {
                    IPAddress ip = uni.Address;
                    if (ip.AddressFamily != AddressFamily.InterNetworkV6)
                        continue;
                    if (IPAddress.IsLoopback(ip) || ip.IsIPv6LinkLocal || ip.IsIPv6Multicast || ip.IsIPv6SiteLocal)
                        continue;

                    byte[] bytes = ip.GetAddressBytes();
                    if ((bytes[0] & 0xE0) == 0x20) // Global unicast 2000::/3
                        return bytes;
                }
            }
        }
        catch
        {
        }
        return Array.Empty<byte>();
    }

    private bool IsHandleActive(IntPtr expectedHandle)
    {
        lock (_stateLock)
            return _handle == expectedHandle && expectedHandle != WinDivertNative.InvalidHandle;
    }

    private void Log(string text) => LogMessage?.Invoke(text);

    private static string TranslateWinDivertError(int err)
    {
        return err switch
        {
            5 => "Yönetici izni gerekiyor. Programı sağ tıklayıp 'Yönetici olarak çalıştır' deyin.",
            2 => "WinDivert64.sys sürücü dosyası bulunamadı. Dpi-117.exe ile aynı klasörde olduğundan emin olun.",
            577 or 1275 => "Windows veya antivirüs sürücüyü engelledi. Klasörü Windows Defender istisnalarına ekleyin.",
            _ => $"WinDivert başlatılamadı (Hata kodu {err}: {new Win32Exception(err).Message})."
        };
    }

    public static (bool Success, string Message) CleanupWinDivertDriver()
    {
        bool anyDeleted = false;
        bool anyUnexpectedError = false;
        int lastErrorCode = 0;

        foreach (string serviceName in new[] { "WinDivert", "WinDivert1.4" })
        {
            RunSc($"stop {serviceName}");
            int delCode = RunSc($"delete {serviceName}");
            if (delCode == 0)
            {
                anyDeleted = true;
            }
            else if (delCode != 1060) // 1060 = service does not exist
            {
                anyUnexpectedError = true;
                lastErrorCode = delCode;
            }
        }

        if (anyUnexpectedError && !anyDeleted)
        {
            return (false, $"WinDivert sürücüsü temizlenemedi (sc.exe hata kodu: {lastErrorCode}). Programın yönetici olarak çalıştığından emin olun.");
        }

        if (anyDeleted)
        {
            return (true, "WinDivert sürücüsü temizlendi ✅ Bilgisayarı yeniden başlatmadan FACEIT / EAC oyunlarına girebilirsiniz.");
        }

        return (true, "WinDivert sürücüsü zaten temiz durumda ✅");
    }

    private static int RunSc(string arguments)
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo("sc.exe", arguments)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });

            if (proc == null)
                return -1;

            if (!proc.WaitForExit(5000))
            {
                try { proc.Kill(); } catch { }
                return -1;
            }

            return proc.ExitCode;
        }
        catch
        {
            return -1;
        }
    }

    public void Dispose()
    {
        Stop();
    }
}
