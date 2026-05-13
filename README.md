# TaskProcessingAgents
A small .NET console app that orchestrates three LLM agents — **Planner**, **Executor**, **Reviewer** — over an MCP tool server. The user types a task, the agents collaborate to solve it through MCP tools, and the loop retries until the Reviewer approves or the attempt budget is exhausted.
