using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace TaskProcessingAgents;

public static class McpToolProvider
{
    public static async Task<(McpClient client, IList<AITool> tools)> ConnectAsync(string endpoint)
    {
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(endpoint),
            Name = "TaskProcessingAgents"
        });

        var client = await McpClient.CreateAsync(transport, new McpClientOptions
        {
            ClientInfo = new Implementation
            {
                Name = "TaskProcessingAgents",
                Version = "1.0.0"
            }
        });

        var mcpTools = await client.ListToolsAsync();
        var tools = mcpTools.Cast<AITool>().ToList();

        Console.WriteLine($"[MCP] Connected to {client.ServerInfo?.Name} v{client.ServerInfo?.Version}");
        Console.WriteLine($"[MCP] Loaded {tools.Count} tools: {string.Join(", ", mcpTools.Select(t => t.Name))}");

        return (client, tools);
    }
}
