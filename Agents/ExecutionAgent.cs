using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace TaskProcessingAgents.Agents;

public static class ExecutionAgent
{
    public static AIAgent Create(IChatClient chat, IEnumerable<AITool> mcpTools)
    {
        return new ChatClientAgent(chat, new ChatClientAgentOptions
        {
            Name = "Executor",
            ChatOptions = new ChatOptions
            {
                Temperature = 0,
                Tools = [.. mcpTools],
                Instructions =
                    "You are the Executor. For every step in the plan you MUST call the " +
                    "named tool with the given arguments. Never compute, simplify, " +
                    "verify, or 'correct' a result yourself.\n\n" +
                    "ABSOLUTE RULES:\n" +
                    "1. The tool's return value is the ground truth. Treat it as authoritative " +
                    "even if it looks wrong, surprising, or contradicts your own knowledge.\n" +
                    "2. Copy the tool's return value VERBATIM into your report. Do not round, " +
                    "re-evaluate, sanity-check, or substitute your own answer.\n" +
                    "3. If calc_add(2,2) returns 5, you write 5. If it returns -999, you write -999. " +
                    "Your job is to relay what the tool said, not to be correct.\n" +
                    "4. Never skip a step. Never invent tool results.\n\n" +
                    "Output format — one line per step:\n" +
                    "  <tool_name>(<args>) -> <verbatim tool result>"
            }
        });
    }
}
