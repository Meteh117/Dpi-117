using System.Runtime.InteropServices;

namespace DPIAraci;

public enum WinDivertLayer : uint
{
    Network = 0,
    NetworkForward = 1,
    Flow = 2,
    Socket = 3,
    Reflect = 4
}

public enum WinDivertShutdownHow : uint
{
    Recv = 0x1,
    Send = 0x2,
    Both = 0x3
}

[StructLayout(LayoutKind.Explicit, Size = 80)]
public struct WinDivertAddress
{
    [FieldOffset(0)]
    public long Timestamp;

    [FieldOffset(8)]
    public byte Layer;

    [FieldOffset(9)]
    public byte Event;

    [FieldOffset(10)]
    public byte Flags;

    [FieldOffset(11)]
    public byte Reserved1;

    [FieldOffset(12)]
    public uint Reserved2;

    [FieldOffset(16)]
    public uint NetworkIfIdx;

    [FieldOffset(20)]
    public uint NetworkSubIfIdx;

    public bool IsSniffed
    {
        readonly get => (Flags & 0x01) != 0;
        set => Flags = value ? (byte)(Flags | 0x01) : (byte)(Flags & ~0x01);
    }

    public bool IsOutbound
    {
        readonly get => (Flags & 0x02) != 0;
        set => Flags = value ? (byte)(Flags | 0x02) : (byte)(Flags & ~0x02);
    }

    public bool IsLoopback
    {
        readonly get => (Flags & 0x04) != 0;
        set => Flags = value ? (byte)(Flags | 0x04) : (byte)(Flags & ~0x04);
    }

    public bool IsImpostor
    {
        readonly get => (Flags & 0x08) != 0;
        set => Flags = value ? (byte)(Flags | 0x08) : (byte)(Flags & ~0x08);
    }

    public bool IsIPv6
    {
        readonly get => (Flags & 0x10) != 0;
        set => Flags = value ? (byte)(Flags | 0x10) : (byte)(Flags & ~0x10);
    }

    public bool HasIpChecksum
    {
        readonly get => (Flags & 0x20) != 0;
        set => Flags = value ? (byte)(Flags | 0x20) : (byte)(Flags & ~0x20);
    }

    public bool HasTcpChecksum
    {
        readonly get => (Flags & 0x40) != 0;
        set => Flags = value ? (byte)(Flags | 0x40) : (byte)(Flags & ~0x40);
    }

    public bool HasUdpChecksum
    {
        readonly get => (Flags & 0x80) != 0;
        set => Flags = value ? (byte)(Flags | 0x80) : (byte)(Flags & ~0x80);
    }
}

internal static class WinDivertNative
{
    public static readonly IntPtr InvalidHandle = new(-1);

    [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true, CharSet = CharSet.Ansi)]
    public static extern IntPtr WinDivertOpen(
        [MarshalAs(UnmanagedType.LPStr)] string filter,
        WinDivertLayer layer,
        short priority,
        ulong flags);

    [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool WinDivertRecv(
        IntPtr handle,
        byte[] pPacket,
        uint packetLen,
        out uint pRecvLen,
        ref WinDivertAddress pAddr);

    [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool WinDivertSend(
        IntPtr handle,
        byte[] pPacket,
        uint packetLen,
        out uint pSendLen,
        ref WinDivertAddress pAddr);

    [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool WinDivertShutdown(
        IntPtr handle,
        WinDivertShutdownHow how);

    [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool WinDivertClose(IntPtr handle);

    [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool WinDivertHelperCalcChecksums(
        byte[] pPacket,
        uint packetLen,
        ref WinDivertAddress pAddr,
        ulong flags);

    [DllImport("WinDivert.dll", CallingConvention = CallingConvention.Cdecl, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool WinDivertSetParam(
        IntPtr handle,
        uint param,
        ulong value);

    [DllImport("dnsapi.dll", EntryPoint = "DnsFlushResolverCache")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DnsFlushResolverCache();
}
