// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Runtime.InteropServices;
using System.Text;

namespace NetProfileNext.Core;

public sealed record WirelessConnection(Guid InterfaceId, string Description, string Ssid);

/// <summary>
/// Connected wireless networks (Native Wifi API). Since Windows 11 24H2 the SSID is only returned if the location
/// services and the location access of desktop apps are enabled, otherwise <see cref="AccessDenied"/> is set.
/// </summary>
public static class Wlan
{
    [DllImport("wlanapi.dll")]
    private static extern int WlanOpenHandle(int clientVersion, IntPtr reserved, out int negotiatedVersion, out IntPtr handle);

    [DllImport("wlanapi.dll")]
    private static extern int WlanCloseHandle(IntPtr handle, IntPtr reserved);

    [DllImport("wlanapi.dll")]
    private static extern int WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr interfaceList);

    [DllImport("wlanapi.dll")]
    private static extern int WlanQueryInterface(IntPtr handle, ref Guid interfaceGuid, int opCode, IntPtr reserved,
        out int dataSize, out IntPtr data, out int opcodeValueType);

    [DllImport("wlanapi.dll")]
    private static extern void WlanFreeMemory(IntPtr memory);

    private const int OpcodeCurrentConnection = 7, StateConnected = 1, ErrorAccessDenied = 5;
    // Offsets in WLAN_INTERFACE_INFO_LIST / WLAN_INTERFACE_INFO / WLAN_CONNECTION_ATTRIBUTES
    private const int ListHeaderSize = 8, InterfaceInfoSize = 532, DescriptionOffset = 16, StateOffset = 528;
    private const int SsidLengthOffset = 520, SsidOffset = 524;

    /// <summary>True if Windows denied access to the SSID of a connected network (missing location access).</summary>
    public static bool AccessDenied { get; private set; }

    public static List<WirelessConnection> GetConnections()
    {
        var result = new List<WirelessConnection>();
        AccessDenied = false;
        if (WlanOpenHandle(2, IntPtr.Zero, out _, out IntPtr handle) != 0)
            return result; // WLAN AutoConfig service not running (no wireless adapter)
        try
        {
            if (WlanEnumInterfaces(handle, IntPtr.Zero, out IntPtr list) != 0)
                return result;
            try
            {
                int count = Marshal.ReadInt32(list);
                for (int i = 0; i < count; i++)
                {
                    IntPtr info = list + ListHeaderSize + i * InterfaceInfoSize;
                    if (Marshal.ReadInt32(info, StateOffset) != StateConnected)
                        continue;
                    var guid = Marshal.PtrToStructure<Guid>(info);
                    string description = Marshal.PtrToStringUni(info + DescriptionOffset) ?? "";
                    int error = WlanQueryInterface(handle, ref guid, OpcodeCurrentConnection, IntPtr.Zero, out _, out IntPtr data, out _);
                    if (error == ErrorAccessDenied)
                    {
                        AccessDenied = true;
                        continue;
                    }
                    if (error != 0)
                        continue;
                    try
                    {
                        int length = Math.Min(Marshal.ReadInt32(data, SsidLengthOffset), 32);
                        var bytes = new byte[length];
                        Marshal.Copy(data + SsidOffset, bytes, 0, length);
                        result.Add(new WirelessConnection(guid, description, Encoding.UTF8.GetString(bytes)));
                    }
                    finally
                    {
                        WlanFreeMemory(data);
                    }
                }
            }
            finally
            {
                WlanFreeMemory(list);
            }
        }
        finally
        {
            WlanCloseHandle(handle, IntPtr.Zero);
        }
        return result;
    }
}