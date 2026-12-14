using System.Runtime.InteropServices;

namespace LapAudit.Windows.Native;

/// <summary>
/// Minimal read-only P/Invoke surface. Only calls the requirements explicitly need belong
/// here; anything that writes system state is out of scope (NFR-005).
/// </summary>
public static partial class NativeMethods
{
    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial uint GetSystemFirmwareTable(
        uint firmwareTableProviderSignature,
        uint firmwareTableId,
        [Out] byte[]? buffer,
        uint bufferSize);

    private const uint Rsmb = 0x52534D42; // 'RSMB' — raw SMBIOS table
    private const uint FirmwareTableId = 0x0000;

    /// <summary>
    /// Reads the SMBIOS raw table. Null when the firmware table is unavailable, which is
    /// common on virtual machines and on some OEM configurations.
    /// </summary>
    public static byte[]? TryGetSmbiosTable()
    {
        try
        {
            var size = GetSystemFirmwareTable(Rsmb, FirmwareTableId, null, 0);
            if (size == 0)
            {
                return null;
            }

            var buffer = new byte[size];
            var written = GetSystemFirmwareTable(Rsmb, FirmwareTableId, buffer, size);
            return written == 0 ? null : buffer;
        }
        catch (DllNotFoundException)
        {
            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Best-effort system UUID decoded from the SMBIOS type-1 structure.</summary>
    public static string? TryReadSystemUuid()
    {
        var table = TryGetSmbiosTable();
        if (table is null || table.Length < 8)
        {
            return null;
        }

        var length = BitConverter.ToInt32(table, 4);
        if (length <= 0 || 8 + length > table.Length)
        {
            return null;
        }

        var end = 8 + length;
        var offset = 8;
        while (offset + 4 <= end)
        {
            var type = table[offset];
            var structLength = table[offset + 1];
            if (structLength < 4 || offset + structLength > table.Length)
            {
                return null;
            }

            if (type == 1 && structLength >= 0x19)
            {
                var uuid = table.AsSpan(offset + 0x08, 16).ToArray();

                // The first three fields are stored little-endian per the SMBIOS spec.
                (uuid[0], uuid[1], uuid[2], uuid[3]) = (uuid[3], uuid[2], uuid[1], uuid[0]);
                (uuid[4], uuid[5]) = (uuid[5], uuid[4]);
                (uuid[6], uuid[7]) = (uuid[7], uuid[6]);

                if (Array.TrueForAll(uuid, b => b == 0) || Array.TrueForAll(uuid, b => b == 0xFF))
                {
                    return null;
                }

                return new Guid(uuid).ToString("D");
            }

            if (type == 127)
            {
                return null;
            }

            offset += structLength;
            while (offset + 1 < table.Length && (table[offset] != 0 || table[offset + 1] != 0))
            {
                offset++;
            }

            offset += 2;
        }

        return null;
    }

    /// <summary>Windows computer name, used as a fallback label when nothing else identifies the machine.</summary>
    public static string TryReadMachineName()
    {
        try
        {
            return Environment.MachineName;
        }
        catch (InvalidOperationException)
        {
            return "unknown";
        }
    }
}
