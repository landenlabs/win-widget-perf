// Copyright (c) 2026 LanDen Labs - Dennis Lang
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace WinWidgetPerf.Services;

public enum AdminState
{
    /// <summary>Standard user — no admin rights available.</summary>
    None,
    /// <summary>User is in the local Administrators group (e.g. via Make Me Admin) but this process is not elevated.</summary>
    CanElevate,
    /// <summary>This process is running elevated.</summary>
    Elevated
}

/// <summary>
/// Cheap check of the user's admin status. The process token is fixed at launch, so
/// "can elevate" is read live from the local Administrators group membership (one local
/// SAM call, ~1 ms). Results are cached so multiple widgets share one lookup.
/// </summary>
public static class AdminStatusService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(25);
    private static AdminState _cached;
    private static DateTime _cachedAt = DateTime.MinValue;

    /// <summary>Fixed for the life of the process.</summary>
    public static bool IsProcessElevated { get; } = ComputeIsElevated();

    public static AdminState GetState()
    {
        if (IsProcessElevated) return AdminState.Elevated;

        var now = DateTime.UtcNow;
        if (now - _cachedAt < CacheTtl) return _cached;

        _cached = IsUserInLocalAdmins() ? AdminState.CanElevate : AdminState.None;
        _cachedAt = now;
        return _cached;
    }

    private static bool ComputeIsElevated()
    {
        try
        {
            using var id = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    private static bool IsUserInLocalAdmins()
    {
        try
        {
            using var id = WindowsIdentity.GetCurrent();
            var mySids = new HashSet<SecurityIdentifier>();
            if (id.User != null) mySids.Add(id.User);
            if (id.Groups != null)
                foreach (var g in id.Groups)
                    if (g is SecurityIdentifier s) mySids.Add(s);

            // Group name is localized; resolve it from the well-known SID S-1-5-32-544.
            var adminSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            string groupName = ((NTAccount)adminSid.Translate(typeof(NTAccount))).Value.Split('\\')[^1];

            int rc = NetLocalGroupGetMembers(null, groupName, 0, out IntPtr buf,
                                             MAX_PREFERRED_LENGTH, out int read, out _, IntPtr.Zero);
            if (rc != 0 || buf == IntPtr.Zero) return false;
            try
            {
                int size = Marshal.SizeOf<LOCALGROUP_MEMBERS_INFO_0>();
                for (int i = 0; i < read; i++)
                {
                    var m = Marshal.PtrToStructure<LOCALGROUP_MEMBERS_INFO_0>(buf + i * size);
                    if (m.lgrmi0_sid != IntPtr.Zero && mySids.Contains(new SecurityIdentifier(m.lgrmi0_sid)))
                        return true;
                }
                return false;
            }
            finally { NetApiBufferFree(buf); }
        }
        catch { return false; }
    }

    private const int MAX_PREFERRED_LENGTH = -1;

    [StructLayout(LayoutKind.Sequential)]
    private struct LOCALGROUP_MEMBERS_INFO_0 { public IntPtr lgrmi0_sid; }

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    private static extern int NetLocalGroupGetMembers(string? servername, string localgroupname, int level,
        out IntPtr bufptr, int prefmaxlen, out int entriesread, out int totalentries, IntPtr resumehandle);

    [DllImport("netapi32.dll")]
    private static extern int NetApiBufferFree(IntPtr buffer);
}
