using System.ClientModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using TaskProcessingAgents;
using TaskProcessingAgents.Agents;

var config = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

var apiKey   = config["Groq:ApiKey"]   ?? throw new("Missing Groq:ApiKey");
var model    = config["Groq:Model"]    ?? "llama-3.3-70b-versatile";
var groqUrl  = config["Groq:Endpoint"] ?? "https://api.groq.com/openai/v1";
var mcpUrl   = config["Mcp:Endpoint"]  ?? "http://localhost:5116/";

var (mcpClient, mcpTools) = await McpToolProvider.ConnectAsync(mcpUrl);
await using var _ = mcpClient;

var openAi = new OpenAIClient(
    new ApiKeyCredential(apiKey),
    new OpenAIClientOptions { Endpoint = new Uri(groqUrl) });

IChatClient chat = openAi.GetChatClient(model).AsIChatClient();

var planner  = PlannerAgent.Create(chat, mcpTools);
var executor = ExecutionAgent.Create(chat, mcpTools);
var reviewer = ReviewerAgent.Create(chat);

Console.Write("Task> ");
var userTask = Console.ReadLine();
if (string.IsNullOrWhiteSpace(userTask)) return;

const int maxAttempts = 2;
string executorOutput = "";
string plan = "";

for (var attempt = 1; attempt <= maxAttempts; attempt++)
{
    Console.WriteLine($"\n========== Attempt {attempt} ==========");

    Console.WriteLine("\n--- Planner ---");
    plan = (await planner.RunAsync(userTask)).Text;
    Console.WriteLine(plan);

    Console.WriteLine("\n--- Executor ---");
    executorOutput = (await executor.RunAsync(
        $"Plan to run:\n{plan}\n\nOriginal task: {userTask}")).Text;
    Console.WriteLine(executorOutput);

    Console.WriteLine("\n--- Reviewer ---");
    var review = (await reviewer.RunAsync(
        $"Original task: {userTask}\n\nPlan:\n{plan}\n\nExecutor result:\n{executorOutput}")).Text;
    Console.WriteLine(review);

    if (review.TrimStart().StartsWith("APPROVED", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("\n[Done] Reviewer approved the result.");
        return;
    }

    Console.WriteLine("[Info] Reviewer requested a retry.");
}

Console.WriteLine("\n[Stop] Max attempts reached without approval.");
