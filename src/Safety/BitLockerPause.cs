// ArchTweaker: BitLocker pause (3.48): before a change to the boot settings, offer to pause BitLocker for one restart.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;

namespace ArchTweaker
{
    // A change to the boot configuration (bcdedit) can make BitLocker ask for the recovery key at the next start,
    // because the TPM no longer sees the boot settings it sealed the key to. Pausing the key protectors for one restart
    // avoids that: Windows turns them back on by itself after the restart. Uses WMI (Win32_EncryptableVolume), so it
    // works in every display language; manage-bde prints localized text.
    public static class BitLockerPause
    {
        // the tweaks in this batch that edit the boot settings in the direction they are going
        public static bool TouchesBoot(Tweak t, bool apply)
        {
            var cmds = apply ? t.ApplyCmds : t.RevertCmds;
            return cmds.Any(c => c.Any(p => p != null && p.IndexOf("bcdedit", StringComparison.OrdinalIgnoreCase) >= 0));
        }
        public static bool TouchesBoot(IEnumerable<KeyValuePair<Tweak, bool>> work) { return work.Any(kv => TouchesBoot(kv.Key, kv.Value)); }

        static ManagementObject SystemVolume()
        {
            string drive = (Environment.GetEnvironmentVariable("SystemDrive") ?? "C:").TrimEnd('\\');
            using (var s = new ManagementObjectSearcher(@"root\CIMV2\Security\MicrosoftVolumeEncryption", "SELECT * FROM Win32_EncryptableVolume WHERE DriveLetter='" + drive.Replace("'", "") + "'"))
                foreach (ManagementObject v in s.Get()) return v;
            return null;
        }

        // true = BitLocker protects the system drive now (protectors on). False when it is off, paused, or not on this PC.
        public static bool ProtectionOn()
        {
            try
            {
                using (var v = SystemVolume())
                {
                    if (v == null) return false;
                    var r = v.InvokeMethod("GetProtectionStatus", null, null);
                    return r != null && Convert.ToInt32(r["ProtectionStatus"]) == 1;
                }
            }
            catch (Exception ex) { Log.W("BitLocker status: {0}", ex.Message); return false; }
        }

        // Pauses the protectors until one restart is done. Returns null when it worked, else the reason.
        public static string PauseOneRestart()
        {
            try
            {
                using (var v = SystemVolume())
                {
                    if (v == null) return "no encryptable system volume";
                    var p = v.GetMethodParameters("DisableKeyProtectors");
                    p["DisableCount"] = 1u;
                    var r = v.InvokeMethod("DisableKeyProtectors", p, null);
                    uint code = r == null ? 1u : Convert.ToUInt32(r["ReturnValue"]);
                    if (code != 0) return "error 0x" + code.ToString("X8");
                    Log.W("BitLocker paused for one restart before a boot-setting change.");
                    return null;
                }
            }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
