using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace TaskProcessingAgents.Agents;

public static class ReviewerAgent
{
    public static AIAgent Create(IChatClient chat)
    {
        return new ChatClientAgent(
            chat,
            instructions:
                "You are the Reviewer. You will receive (1) the original user task, " +
                "(2) the plan, and (3) the executor's results. Decide if the result " +
                "correctly fulfils the task.\n\n" +
                "Reply with exactly one line:\n" +
                "  APPROVED: <final answer for the user>\n" +
                "  or\n" +
                "  RETRY: <short reason describing what is missing or wrong>",
            name: "Reviewer");
    }
}
