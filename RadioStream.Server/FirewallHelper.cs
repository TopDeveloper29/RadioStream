using System;
using System.Diagnostics;

namespace RadioStream.Server;

public static class FirewallHelper
{
    public static void AddInboundPortRuleIfMissing(
        string ruleName,
        int port,
        string protocol = "TCP")
    {
        if (FirewallRuleExists(ruleName))
        {
            return;
        }

        var arguments =
            $"advfirewall firewall add rule " +
            $"name=\"{ruleName}\" " +
            $"dir=in action=allow protocol={protocol} localport={port}";

        ExecuteNetsh(arguments);
    }

    private static bool FirewallRuleExists(string ruleName)
    {
        var arguments =
            $"advfirewall firewall show rule name=\"{ruleName}\"";

        var output = ExecuteNetsh(arguments, captureOutput: true);

        // If rule does not exist, netsh returns:
        // "No rules match the specified criteria."
        return !output.Contains("No rules match", StringComparison.OrdinalIgnoreCase);
    }

    private static string ExecuteNetsh(string arguments, bool captureOutput = false)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = arguments,
                RedirectStandardOutput = captureOutput,
                RedirectStandardError = captureOutput,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();

        string output = captureOutput ? process.StandardOutput.ReadToEnd() : string.Empty;

        process.WaitForExit();

        return output;
    }
}

