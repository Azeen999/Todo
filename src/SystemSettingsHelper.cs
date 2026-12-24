using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PaperTodo;

public static class SystemSettingsHelper
{
    private const string RegistryRunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupApprovedRunPath =
        @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string AppKeyName = "Todo";
    private const string LegacyAppKeyName = "PaperTodo";
    private const string DesktopShortcutFileName = "Todo.lnk";
    private const string LegacyDesktopShortcutFileName = "PaperTodo.lnk";

    public static bool IsStartupEnabled()
    {
        try
        {
            var processPath = Environment.ProcessPath ?? "";
            if (string.IsNullOrEmpty(processPath))
            {
                return false;
            }

            using var runKey = Registry.CurrentUser.OpenSubKey(RegistryRunPath, false);
            using var approvalKey = Registry.CurrentUser.OpenSubKey(StartupApprovedRunPath, false);
            return IsStartupEnabled(
                runKey?.GetValue(AppKeyName),
                approvalKey?.GetValue(AppKeyName),
                processPath);
        }
        catch
        {
            // Ignored, fallback to false
        }
        return false;
    }

    public static bool ToggleStartup(bool enable)
    {
        try
        {
            var processPath = Environment.ProcessPath;
            if (enable && string.IsNullOrEmpty(processPath))
            {
                return false;
            }

            using var runKey = Registry.CurrentUser.CreateSubKey(RegistryRunPath, true);
            if (runKey == null)
            {
                return false;
            }

            if (!enable)
            {
                runKey.DeleteValue(AppKeyName, false);
                runKey.DeleteValue(LegacyAppKeyName, false);
                return runKey.GetValue(AppKeyName) == null;
            }

            // Re-register the current executable first. Clean up legacy key if present.
            runKey.DeleteValue(LegacyAppKeyName, false);
            runKey.SetValue(AppKeyName, $"\"{processPath}\"", RegistryValueKind.String);
            using var approvalKey = Registry.CurrentUser.OpenSubKey(StartupApprovedRunPath, true);
            var approvalValue = approvalKey?.GetValue(AppKeyName);
            if (approvalValue != null && !StartupApprovalAllowsLaunch(approvalValue))
            {
                approvalKey!.DeleteValue(AppKeyName, false);
            }

            // Read both layers back instead of treating a successful registry call as proof that
            // Windows now sees the startup item as enabled.
            approvalValue = approvalKey?.GetValue(AppKeyName);
            return IsStartupEnabled(runKey.GetValue(AppKeyName), approvalValue, processPath!);
        }
        catch
        {
            // Permission exceptions in locked down environments
        }
        return false;
    }

    internal static bool IsStartupEnabled(object? runValue, object? approvalValue, string processPath)
    {
        if (string.IsNullOrEmpty(processPath))
        {
            return false;
        }

        var value = runValue?.ToString();
        var pathMatches = !string.IsNullOrEmpty(value) &&
            (value == processPath || value == $"\"{processPath}\"");
        return pathMatches && StartupApprovalAllowsLaunch(approvalValue);
    }

    internal static bool StartupApprovalAllowsLaunch(object? approvalValue)
    {
        if (approvalValue == null)
        {
            return true;
        }

        if (approvalValue is not byte[] data || data.Length < 12)
        {
            return false;
        }

        // StartupApproved is an undocumented Explorer-owned binary value. The first DWORD
        // is the approval state (0x00/0x02/0x06 enabled, 0x03/0x07 disabled). The trailing
        // FILETIME is history, not the state: a re-enabled 0x06 record can retain it, and
        // a disabled 0x03 record can have no timestamp. Unknown states fail closed.
        return data[1] == 0 && data[2] == 0 && data[3] == 0 &&
            data[0] is 0x00 or 0x02 or 0x06;
    }

    private static string DesktopShortcutPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), DesktopShortcutFileName);

    private static string LegacyDesktopShortcutPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), LegacyDesktopShortcutFileName);

    public static bool IsDesktopShortcutEnabled()
    {
        try
        {
            return File.Exists(DesktopShortcutPath);
        }
        catch
        {
            return false;
        }
    }

    public static bool ToggleDesktopShortcut(bool enable)
    {
        try
        {
            if (!enable)
            {
                if (File.Exists(DesktopShortcutPath))
                {
                    File.Delete(DesktopShortcutPath);
                }
                if (File.Exists(LegacyDesktopShortcutPath))
                {
                    File.Delete(LegacyDesktopShortcutPath);
                }
                return !File.Exists(DesktopShortcutPath);
            }

            var processPath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(processPath))
            {
                return false;
            }

            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                return false;
            }

            object? shell = null;
            object? shortcut = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                if (shell == null)
                {
                    return false;
                }

                shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { DesktopShortcutPath });
                if (shortcut == null)
                {
                    return false;
                }

                var shortcutType = shortcut.GetType();
                shortcutType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { processPath });
                var workDir = Path.GetDirectoryName(processPath) ?? "";
                shortcutType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
                shortcutType.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { $"{processPath},0" });
                shortcutType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, shortcut, null);

                if (File.Exists(LegacyDesktopShortcutPath))
                {
                    File.Delete(LegacyDesktopShortcutPath);
                }
            }
            finally
            {
                if (shortcut != null && Marshal.IsComObject(shortcut))
                {
                    Marshal.FinalReleaseComObject(shortcut);
                }
                if (shell != null && Marshal.IsComObject(shell))
                {
                    Marshal.FinalReleaseComObject(shell);
                }
            }

            return File.Exists(DesktopShortcutPath);
        }
        catch
        {
            return false;
        }
    }
}
