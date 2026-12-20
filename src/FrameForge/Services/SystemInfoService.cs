using System.Runtime.InteropServices;

namespace FrameForge.Services;

public sealed class SystemInfoService
{
    public SystemSnapshot GetSnapshot()
    {
        var memory = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        if (!GlobalMemoryStatusEx(ref memory))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());

        return new SystemSnapshot(
            Environment.OSVersion.VersionString,
            Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "Unknown processor",
            Environment.ProcessorCount,
            memory.TotalPhys / 1024d / 1024d / 1024d,
            memory.AvailPhys / 1024d / 1024d / 1024d);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus buffer);

    public sealed record SystemSnapshot(string Windows, string Cpu, int LogicalProcessors, double TotalRamGb, double AvailableRamGb);
}
