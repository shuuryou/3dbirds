using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Birds3D.Tools;

// PROCESS_MEMORY_COUNTERS_EX. Query only this process. Refreshing Process properties can
// enumerate the entire system and pause the render loop for longer than a frame.
[StructLayout(LayoutKind.Sequential)]
internal partial struct ProcessMemory
{
    uint _size;
    uint _pageFaultCount;
    nuint _peakWorkingSet;
    nuint _workingSet;
    nuint _peakPagedPool;
    nuint _pagedPool;
    nuint _peakNonPagedPool;
    nuint _nonPagedPool;
    nuint _pageFile;
    nuint _peakPageFile;
    nuint _privateUsage;

    public readonly double ResidentMiB => _workingSet / 1048576d;
    public readonly double PrivateMiB => _privateUsage / 1048576d;

    public static ProcessMemory Read()
    {
        uint size = (uint)Marshal.SizeOf<ProcessMemory>();
        if (K32GetProcessMemoryInfo(GetCurrentProcess(), out var counters, size) == 0)
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        return counters;
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint GetCurrentProcess();

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial int K32GetProcessMemoryInfo(nint process, out ProcessMemory counters, uint size);
}

