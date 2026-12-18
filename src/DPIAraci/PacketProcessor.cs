using System.Buffers.Binary;
using System.Text;

namespace DPIAraci;

public readonly record struct ParsedPacketInfo(
    bool IsValid,
    bool IsIPv6,
    int IpHeaderLength,
    byte Protocol,
    int TransportOffset,
    int TransportHeaderLength,
    int PayloadOffset,
    int PayloadLength,
    ushort SrcPort,
    ushort DstPort);

public readonly record struct GeneratedPacket(byte[] Data, bool CorruptTcpChecksum);

public static class PacketProcessor
{
    public const byte ProtoTcp = 6;
    public const byte ProtoUdp = 17;

    private static readonly byte[][] HttpMethodPrefixes =
    [
        Encoding.ASCII.GetBytes("GET "),
        Encoding.ASCII.GetBytes("POST "),
        Encoding.ASCII.GetBytes("HEAD "),
        Encoding.ASCII.GetBytes("PUT "),
        Encoding.ASCII.GetBytes("DELETE "),
        Encoding.ASCII.GetBytes("OPTIONS ")
    ];

    private static readonly string[] SafeBypassDomains =
    [
        // Altyapı & Bulut
        "googleapis.com",
        "google.com",
        "gstatic.com",
        "googleusercontent.com",
        "gvt1.com",
        "youtube.com",
        "ytimg.com",
        "googlevideo.com",
        "microsoft.com",
        "windows.com",
        "windowsupdate.com",
        "live.com",
        "apple.com",
        "icloud.com",
        "turkiye.gov.tr",
        "edevlet.gov.tr",
        "github.com",
        "githubusercontent.com",

        // Oyun Platformları & Server Browser (EA/BF1, Steam, Epic/Squad, Riot, Blizzard, Ubisoft, Xbox, Rockstar)
        "ea.com",
        "origin.com",
        "dice.se",
        "battlefield.com",
        "tnt-ea.com",
        "steampowered.com",
        "steamcommunity.com",
        "steamstatic.com",
        "steamserver.net",
        "steamcontent.com",
        "valvesoftware.com",
        "epicgames.com",
        "epicgames.dev",
        "unrealengine.com",
        "offworldindustries.com",
        "joinsquad.com",
        "riotgames.com",
        "riotcdn.net",
        "leagueoflegends.com",
        "playvalorant.com",
        "battle.net",
        "blizzard.com",
        "ubisoft.com",
        "ubi.com",
        "xboxlive.com",
        "playfabapi.com",
        "rockstargames.com"
    ];

    public static bool IsSafeBypassDomain(string? sniHost)
    {
        if (string.IsNullOrWhiteSpace(sniHost))
            return false;

        string host = sniHost.Trim().TrimEnd('.').ToLowerInvariant();
        foreach (string domain in SafeBypassDomains)
        {
            if (host == domain || host.EndsWith("." + domain, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    public static bool TryParseDnsQueryName(ReadOnlySpan<byte> dnsPayload, out string? qname)
    {
        qname = null;
        if (dnsPayload.Length < 17)
            return false;

        ushort qdCount = BinaryPrimitives.ReadUInt16BigEndian(dnsPayload.Slice(4, 2));
        if (qdCount < 1)
            return false;

        int pos = 12;
        var sb = new StringBuilder(64);

        while (pos < dnsPayload.Length)
        {
            byte labelLen = dnsPayload[pos++];
            if (labelLen == 0)
            {
                if (sb.Length == 0)
                    return false;
                qname = sb.ToString();
                return true;
            }

            // Compression pointer or invalid label length
            if ((labelLen & 0xC0) != 0 || pos + labelLen > dnsPayload.Length)
                return false;

            if (sb.Length > 0)
                sb.Append('.');

            sb.Append(Encoding.ASCII.GetString(dnsPayload.Slice(pos, labelLen)));
            pos += labelLen;
        }

        return false;
    }

    public static bool TryParsePacket(ReadOnlySpan<byte> packet, out ParsedPacketInfo info)
    {
        info = default;
        if (packet.Length < 20)
            return false;

        int version = packet[0] >> 4;
        bool isIPv6;
        int ipHdrLen;
        int effectiveLen;
        byte proto;

        if (version == 4)
        {
            isIPv6 = false;
            ipHdrLen = (packet[0] & 0x0F) * 4;
            if (ipHdrLen < 20 || ipHdrLen > packet.Length)
                return false;

            ushort totalLen = BinaryPrimitives.ReadUInt16BigEndian(packet.Slice(2, 2));
            if (totalLen < ipHdrLen || totalLen > packet.Length)
                return false;

            effectiveLen = totalLen;
            proto = packet[9];
        }
        else if (version == 6)
        {
            isIPv6 = true;
            ipHdrLen = 40;
            if (packet.Length < 40)
                return false;

            ushort ipv6PayloadLen = BinaryPrimitives.ReadUInt16BigEndian(packet.Slice(4, 2));
            if (40 + ipv6PayloadLen > packet.Length)
                return false;

            effectiveLen = 40 + ipv6PayloadLen;
            proto = packet[6];
        }
        else
        {
            return false;
        }

        if (proto == ProtoTcp)
        {
            if (ipHdrLen + 20 > effectiveLen)
                return false;

            int tcpHdrLen = ((packet[ipHdrLen + 12] >> 4) & 0x0F) * 4;
            if (tcpHdrLen < 20 || ipHdrLen + tcpHdrLen > effectiveLen)
                return false;

            ushort srcPort = BinaryPrimitives.ReadUInt16BigEndian(packet.Slice(ipHdrLen, 2));
            ushort dstPort = BinaryPrimitives.ReadUInt16BigEndian(packet.Slice(ipHdrLen + 2, 2));
            int payloadOffset = ipHdrLen + tcpHdrLen;
            int payloadLen = effectiveLen - payloadOffset;

            info = new ParsedPacketInfo(
                true, isIPv6, ipHdrLen, proto,
                ipHdrLen, tcpHdrLen, payloadOffset, payloadLen,
                srcPort, dstPort);
            return true;
        }

        if (proto == ProtoUdp)
        {
            if (ipHdrLen + 8 > effectiveLen)
                return false;

            ushort srcPort = BinaryPrimitives.ReadUInt16BigEndian(packet.Slice(ipHdrLen, 2));
            ushort dstPort = BinaryPrimitives.ReadUInt16BigEndian(packet.Slice(ipHdrLen + 2, 2));
            int payloadOffset = ipHdrLen + 8;
            int payloadLen = effectiveLen - payloadOffset;

            info = new ParsedPacketInfo(
                true, isIPv6, ipHdrLen, proto,
                ipHdrLen, 8, payloadOffset, payloadLen,
                srcPort, dstPort);
            return true;
        }

        return false;
    }

    public static bool IsLinkLocalIpv6(ReadOnlySpan<byte> ip16)
    {
        return ip16.Length == 16 && ip16[0] == 0xFE && (ip16[1] & 0xC0) == 0x80;
    }

    public static bool IsPassiveDpiRst(ReadOnlySpan<byte> packet, in ParsedPacketInfo info)
    {
        if (!info.IsValid || info.IsIPv6 || info.Protocol != ProtoTcp)
            return false;

        if (info.SrcPort != 443 && info.SrcPort != 80)
            return false;

        // TCP RST bit (0x04)
        if ((packet[info.IpHeaderLength + 13] & 0x04) == 0)
            return false;

        ushort ipId = BinaryPrimitives.ReadUInt16BigEndian(packet.Slice(4, 2));
        return ipId == 0 || ipId == 1;
    }

    public static bool RewriteDnsOutboundV4(
        byte[] packet,
        ReadOnlySpan<byte> targetIpv4,
        ushort targetPort,
        out byte[] origDstIpv4,
        out ushort origDstPort)
    {
        origDstIpv4 = Array.Empty<byte>();
        origDstPort = 0;

        if (targetIpv4.Length != 4 || !TryParsePacket(packet, out var info) || info.IsIPv6 || info.Protocol != ProtoUdp)
            return false;

        origDstIpv4 = packet.AsSpan(16, 4).ToArray();
        origDstPort = info.DstPort;

        targetIpv4.CopyTo(packet.AsSpan(16, 4));
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(info.IpHeaderLength + 2, 2), targetPort);
        ZeroChecksums(packet, info);
        return true;
    }

    public static bool RewriteDnsInboundV4(
        byte[] packet,
        ReadOnlySpan<byte> origDstIpv4,
        ushort origDstPort)
    {
        if (origDstIpv4.Length != 4 || !TryParsePacket(packet, out var info) || info.IsIPv6 || info.Protocol != ProtoUdp)
            return false;

        origDstIpv4.CopyTo(packet.AsSpan(12, 4));
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(info.IpHeaderLength, 2), origDstPort);
        ZeroChecksums(packet, info);
        return true;
    }

    public static bool RewriteDnsOutboundV6(
        byte[] packet,
        ReadOnlySpan<byte> targetIpv6,
        ushort targetPort,
        ReadOnlySpan<byte> localGlobalIpv6,
        out byte[] origSrcIpv6,
        out byte[] origDstIpv6,
        out ushort origDstPort)
    {
        origSrcIpv6 = Array.Empty<byte>();
        origDstIpv6 = Array.Empty<byte>();
        origDstPort = 0;

        if (targetIpv6.Length != 16 || !TryParsePacket(packet, out var info) || !info.IsIPv6 || info.Protocol != ProtoUdp)
            return false;

        origSrcIpv6 = packet.AsSpan(8, 16).ToArray();
        origDstIpv6 = packet.AsSpan(24, 16).ToArray();
        origDstPort = info.DstPort;

        if (IsLinkLocalIpv6(origSrcIpv6))
        {
            if (localGlobalIpv6.Length != 16)
                return false;

            localGlobalIpv6.CopyTo(packet.AsSpan(8, 16));
        }

        targetIpv6.CopyTo(packet.AsSpan(24, 16));
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(42, 2), targetPort);
        ZeroChecksums(packet, info);
        return true;
    }

    public static bool RewriteDnsInboundV6(
        byte[] packet,
        ReadOnlySpan<byte> origSrcIpv6,
        ReadOnlySpan<byte> origDstIpv6,
        ushort origDstPort)
    {
        if (origSrcIpv6.Length != 16 || origDstIpv6.Length != 16 || !TryParsePacket(packet, out var info) || !info.IsIPv6 || info.Protocol != ProtoUdp)
            return false;

        origDstIpv6.CopyTo(packet.AsSpan(8, 16));
        origSrcIpv6.CopyTo(packet.AsSpan(24, 16));
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(40, 2), origDstPort);
        ZeroChecksums(packet, info);
        return true;
    }

    public static bool TryFindTlsSni(
        ReadOnlySpan<byte> tcpPayload,
        out int sniOffset,
        out int sniLength,
        out string? sniHost)
    {
        sniOffset = -1;
        sniLength = 0;
        sniHost = null;

        if (tcpPayload.Length < 44)
            return false;

        if (tcpPayload[0] != 0x16 || tcpPayload[1] != 0x03 || tcpPayload[2] > 0x04 || tcpPayload[5] != 0x01)
            return false;

        int pos = 43;
        if (pos >= tcpPayload.Length)
            return false;

        int sessionIdLen = tcpPayload[pos];
        pos += 1 + sessionIdLen;

        if (pos + 2 > tcpPayload.Length)
            return false;

        int cipherSuitesLen = BinaryPrimitives.ReadUInt16BigEndian(tcpPayload.Slice(pos, 2));
        pos += 2 + cipherSuitesLen;

        if (pos + 1 > tcpPayload.Length)
            return false;

        int compMethodsLen = tcpPayload[pos];
        pos += 1 + compMethodsLen;

        if (pos + 2 > tcpPayload.Length)
            return false;

        int extensionsLen = BinaryPrimitives.ReadUInt16BigEndian(tcpPayload.Slice(pos, 2));
        pos += 2;

        int extensionsEnd = Math.Min(tcpPayload.Length, pos + extensionsLen);
        while (pos + 4 <= extensionsEnd)
        {
            ushort extType = BinaryPrimitives.ReadUInt16BigEndian(tcpPayload.Slice(pos, 2));
            ushort extLen = BinaryPrimitives.ReadUInt16BigEndian(tcpPayload.Slice(pos + 2, 2));
            pos += 4;

            if (pos + extLen > extensionsEnd)
                break;

            if (extType == 0x0000 && extLen >= 5)
            {
                int nameListLen = BinaryPrimitives.ReadUInt16BigEndian(tcpPayload.Slice(pos, 2));
                int listEnd = Math.Min(pos + extLen, pos + 2 + nameListLen);
                int namePos = pos + 2;

                while (namePos + 3 <= listEnd)
                {
                    byte nameType = tcpPayload[namePos];
                    ushort nameLen = BinaryPrimitives.ReadUInt16BigEndian(tcpPayload.Slice(namePos + 1, 2));
                    namePos += 3;

                    if (namePos + nameLen > listEnd)
                        break;

                    if (nameType == 0x00 && nameLen > 0)
                    {
                        sniOffset = namePos;
                        sniLength = nameLen;
                        sniHost = Encoding.ASCII.GetString(tcpPayload.Slice(namePos, nameLen));
                        return true;
                    }

                    namePos += nameLen;
                }
            }

            pos += extLen;
        }

        return false;
    }

    public static List<GeneratedPacket> BuildSplitTcpPackets(
        ReadOnlySpan<byte> origPacket,
        in ParsedPacketInfo info,
        int splitPos,
        int sniOffset,
        int sniLength,
        DpiSettings settings)
    {
        var result = new List<GeneratedPacket>(4);

        if (!info.IsValid || info.Protocol != ProtoTcp || info.PayloadLength <= 1)
        {
            result.Add(new GeneratedPacket(origPacket.ToArray(), false));
            return result;
        }

        // 1. Optional Fake Packet
        bool shouldSendFake = settings.EnableFakePacket
                              && (settings.FakeTtl > 0 || settings.UseWrongSeq || settings.UseWrongChecksum);

        if (shouldSendFake)
        {
            byte[] fake = origPacket.ToArray();

            if (settings.FakeTtl > 0)
            {
                if (info.IsIPv6)
                    fake[7] = settings.FakeTtl;
                else
                    fake[8] = settings.FakeTtl;
            }

            if (settings.UseWrongSeq)
            {
                uint origSeq = BinaryPrimitives.ReadUInt32BigEndian(fake.AsSpan(info.IpHeaderLength + 4, 4));
                uint origAck = BinaryPrimitives.ReadUInt32BigEndian(fake.AsSpan(info.IpHeaderLength + 8, 4));
                BinaryPrimitives.WriteUInt32BigEndian(fake.AsSpan(info.IpHeaderLength + 4, 4), unchecked(origSeq - 0x10000u));
                BinaryPrimitives.WriteUInt32BigEndian(fake.AsSpan(info.IpHeaderLength + 8, 4), unchecked(origAck - 0x10000u));
            }

            if (sniOffset >= 0 && sniLength > 0 && info.PayloadOffset + sniOffset + sniLength <= fake.Length)
            {
                FillBenignHostname(fake.AsSpan(info.PayloadOffset + sniOffset, sniLength));
            }

            ZeroChecksums(fake, info);
            result.Add(new GeneratedPacket(fake, settings.UseWrongChecksum));
        }

        // 2. Real Payload Segments (2-way or 3-way double split)
        int cut1 = Math.Clamp(splitPos, 1, info.PayloadLength - 1);
        var realSegments = new List<GeneratedPacket>(3);

        int sniMid = (settings.DoubleSplitWithSni && sniOffset >= 0 && sniLength > 0)
            ? sniOffset + Math.Max(1, sniLength / 2)
            : -1;

        if (sniMid > cut1 && sniMid < info.PayloadLength)
        {
            realSegments.Add(new GeneratedPacket(CreateTcpSegment(origPacket, info, 0, cut1, 0, true), false));
            realSegments.Add(new GeneratedPacket(CreateTcpSegment(origPacket, info, cut1, sniMid - cut1, 1, true), false));
            realSegments.Add(new GeneratedPacket(CreateTcpSegment(origPacket, info, sniMid, info.PayloadLength - sniMid, 2, false), false));
        }
        else
        {
            realSegments.Add(new GeneratedPacket(CreateTcpSegment(origPacket, info, 0, cut1, 0, true), false));
            realSegments.Add(new GeneratedPacket(CreateTcpSegment(origPacket, info, cut1, info.PayloadLength - cut1, 1, false), false));
        }

        if (settings.ReverseSplitOrder)
            realSegments.Reverse();

        result.AddRange(realSegments);
        return result;
    }

    public static bool TryProcessHttpPacket(
        ReadOnlySpan<byte> origPacket,
        in ParsedPacketInfo info,
        DpiSettings settings,
        out List<GeneratedPacket> outPackets)
    {
        outPackets = null!;
        if (!info.IsValid || info.Protocol != ProtoTcp || info.PayloadLength < 16)
            return false;

        ReadOnlySpan<byte> payload = origPacket.Slice(info.PayloadOffset, info.PayloadLength);
        if (!StartsWithHttpMethod(payload))
            return false;

        int hostHeaderIdx = FindHttpHostHeader(payload);
        if (hostHeaderIdx < 0)
        {
            outPackets = BuildSplitTcpPackets(
                origPacket,
                info,
                2,
                -1,
                0,
                settings with { EnableFakePacket = false, DoubleSplitWithSni = false });
            return true;
        }

        byte[] modified = origPacket.ToArray();
        if (settings.EnableHttpHostObfuscation)
        {
            int hostWordOffset = info.PayloadOffset + hostHeaderIdx + 2;
            modified[hostWordOffset] = (byte)'h';
            modified[hostWordOffset + 1] = (byte)'o';
            modified[hostWordOffset + 2] = (byte)'S';
            modified[hostWordOffset + 3] = (byte)'t';
        }

        int splitPos = Math.Min(info.PayloadLength - 1, hostHeaderIdx + 8);
        outPackets = BuildSplitTcpPackets(
            modified,
            info,
            splitPos,
            -1,
            0,
            settings with { EnableFakePacket = false, DoubleSplitWithSni = false });
        return true;
    }

    private static byte[] CreateTcpSegment(
        ReadOnlySpan<byte> origPacket,
        in ParsedPacketInfo info,
        int payloadStart,
        int payloadLen,
        ushort ipIdIncrement,
        bool clearPsh)
    {
        int headerLen = info.PayloadOffset;
        int totalLen = headerLen + payloadLen;
        byte[] seg = new byte[totalLen];

        origPacket[..headerLen].CopyTo(seg);
        origPacket.Slice(headerLen + payloadStart, payloadLen).CopyTo(seg.AsSpan(headerLen));

        SetIpLength(seg, info.IsIPv6, totalLen);

        if (!info.IsIPv6 && ipIdIncrement > 0)
        {
            ushort ipId = BinaryPrimitives.ReadUInt16BigEndian(seg.AsSpan(4, 2));
            BinaryPrimitives.WriteUInt16BigEndian(seg.AsSpan(4, 2), unchecked((ushort)(ipId + ipIdIncrement)));
        }

        if (payloadStart > 0)
        {
            uint origSeq = BinaryPrimitives.ReadUInt32BigEndian(origPacket.Slice(info.IpHeaderLength + 4, 4));
            BinaryPrimitives.WriteUInt32BigEndian(seg.AsSpan(info.IpHeaderLength + 4, 4), unchecked(origSeq + (uint)payloadStart));
        }

        if (clearPsh)
        {
            seg[info.IpHeaderLength + 13] = (byte)(seg[info.IpHeaderLength + 13] & ~0x08);
        }

        ZeroChecksums(seg, info);
        return seg;
    }

    private static bool StartsWithHttpMethod(ReadOnlySpan<byte> payload)
    {
        foreach (byte[] method in HttpMethodPrefixes)
        {
            if (payload.Length >= method.Length && payload[..method.Length].SequenceEqual(method))
                return true;
        }
        return false;
    }

    private static int FindHttpHostHeader(ReadOnlySpan<byte> payload)
    {
        for (int i = 0; i <= payload.Length - 7; i++)
        {
            if (payload[i] == '\r' && payload[i + 1] == '\n'
                && (payload[i + 2] == 'H' || payload[i + 2] == 'h')
                && (payload[i + 3] == 'O' || payload[i + 3] == 'o')
                && (payload[i + 4] == 'S' || payload[i + 4] == 's')
                && (payload[i + 5] == 'T' || payload[i + 5] == 't')
                && payload[i + 6] == ':')
            {
                return i;
            }
        }
        return -1;
    }

    private static void FillBenignHostname(Span<byte> target)
    {
        const string google = "www.google.com";
        if (target.Length == google.Length)
        {
            Encoding.ASCII.GetBytes(google, target);
            return;
        }

        if (target.Length >= 8)
        {
            Encoding.ASCII.GetBytes("www.", target[..4]);
            target[4..^4].Fill((byte)'a');
            Encoding.ASCII.GetBytes(".com", target[^4..]);
            return;
        }

        target.Fill((byte)'a');
        if (target.Length >= 3)
        {
            target[^3] = (byte)'.';
            target[^2] = (byte)'c';
            target[^1] = (byte)'o';
        }
    }

    private static void SetIpLength(byte[] packet, bool isIPv6, int totalPacketLength)
    {
        if (isIPv6)
        {
            BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(4, 2), (ushort)(totalPacketLength - 40));
        }
        else
        {
            BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(2, 2), (ushort)totalPacketLength);
        }
    }

    private static void ZeroChecksums(byte[] packet, in ParsedPacketInfo info)
    {
        if (!info.IsIPv6)
        {
            packet[10] = 0;
            packet[11] = 0;
        }

        if (info.Protocol == ProtoTcp)
        {
            packet[info.IpHeaderLength + 16] = 0;
            packet[info.IpHeaderLength + 17] = 0;
        }
        else if (info.Protocol == ProtoUdp)
        {
            packet[info.IpHeaderLength + 6] = 0;
            packet[info.IpHeaderLength + 7] = 0;
        }
    }
}
