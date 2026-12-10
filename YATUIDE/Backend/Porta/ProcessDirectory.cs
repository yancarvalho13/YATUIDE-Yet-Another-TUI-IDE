using System.Runtime.InteropServices;
using System.Text;

namespace YATUIDE.Backend.Porta;

internal static class ProcessDirectory
{
    // Darwin's proc_vnodepathinfo contains two vnode_info_path records.
    private const int VnodeInfoSize = 152;
    private const int MaximumPathSize = 1024;
    private const int VnodePathInfoSize = 2 * (VnodeInfoSize + MaximumPathSize);
    private const int ProcessVnodePathInfo = 9;

    public static string? Read(int processId)
    {
        if (OperatingSystem.IsLinux())
            return ReadProcLink(processId);

        return OperatingSystem.IsMacOS() ? ReadDarwinPath(processId) : null;
    }

    private static string? ReadProcLink(int processId)
    {
        try
        {
            return File.ResolveLinkTarget($"/proc/{processId}/cwd", returnFinalTarget: false)?.FullName;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? ReadDarwinPath(int processId)
    {
        var buffer = new byte[VnodePathInfoSize];
        int read = proc_pidinfo(processId, ProcessVnodePathInfo, 0, buffer, buffer.Length);
        if (read != buffer.Length)
            return null;

        var path = buffer.AsSpan(VnodeInfoSize, MaximumPathSize);
        int length = path.IndexOf((byte)0);
        return length > 0 ? Encoding.UTF8.GetString(path[..length]) : null;
    }

    [DllImport("/usr/lib/libproc.dylib")]
    private static extern int proc_pidinfo(int processId, int flavor, ulong argument, [Out] byte[] buffer, int size);
}
