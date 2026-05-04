using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace StandaloneMcpServer.Tools;

[McpServerToolType]
public class SystemInfoTool
{
    [McpServerTool, Description("Returns basic system information for testing the standalone MCP server.")]
    public string GetSystemInfo()
    {
        return JsonSerializer.Serialize(new
        {
            OS = Environment.OSVersion.ToString(),
            MachineName = Environment.MachineName,
            DotNetVersion = Environment.Version.ToString(),
            ServerTime = DateTime.UtcNow
        }, new JsonSerializerOptions { WriteIndented = true });
    }
}
