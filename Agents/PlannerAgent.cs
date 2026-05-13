using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace TaskProcessingAgents.Agents;

public static class PlannerAgent
{
    public static AIAgent Create(IChatClient chat, IEnumerable<AITool> mcpTools)
    {
        var toolList = string.Join("\n", mcpTools
            .OfType<AIFunction>()
            .Select(t => $"- {t.Name}: {t.Description}"));

        return new ChatClientAgent(
            chat,
            instructions:
                "You are the Planner. Convert the user's task into a numbered list " +
                "of concrete steps. For each step pick ONE tool from the list below " +
                "and state its arguments. Keep the plan short (1-5 steps).\n\n" +
                "Available MCP tools:\n" + toolList +
                "\n\nRespond ONLY with the numbered plan. No prose.",
            name: "Planner");
    }
}
