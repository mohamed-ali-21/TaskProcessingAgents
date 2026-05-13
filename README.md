# TaskProcessingAgents

A small .NET console app that orchestrates three LLM agents — **Planner**, **Executor**, **Reviewer** — over an MCP tool server. The user types a task, the agents collaborate to solve it through MCP tools, and the loop retries until the Reviewer approves or the attempt budget is exhausted.

Built on:
- **.NET 9**
- [Microsoft Agent Framework](https://learn.microsoft.com/en-us/agent-framework/) (`Microsoft.Agents.AI` 1.5.0)
- [Microsoft.Extensions.AI](https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai) for the `IChatClient` abstraction
- [Model Context Protocol](https://modelcontextprotocol.io) C# SDK (`ModelContextProtocol` 1.3.0)
- [Groq](https://groq.com) as the inference backend (any OpenAI-compatible endpoint works)

---

## Architecture

```
        ┌──────────────────────────────────────┐
        │            User Task                 │
        └──────────────────┬───────────────────┘
                           │
                ┌──────────▼──────────┐
                │      Planner        │  produces a numbered plan,
                │                     │  one MCP tool per step
                └──────────┬──────────┘
                           │ plan
                ┌──────────▼──────────┐         ┌──────────────────┐
                │      Executor       │ ◄─────► │   MCP Server     │
                │ (calls MCP tools)   │   tools │ (Calc/Text/Time) │
                └──────────┬──────────┘         └──────────────────┘
                           │ executor output
                ┌──────────▼──────────┐
                │      Reviewer       │  APPROVED: <answer>
                │                     │       or
                │                     │  RETRY: <reason>
                └──────────┬──────────┘
                           │
              APPROVED ◄───┴───► RETRY (up to maxAttempts)
```

| Agent       | File                              | Role                                                       |
| ----------- | --------------------------------- | ---------------------------------------------------------- |
| Planner     | `Agents/PlannerAgent.cs`          | Turns the task into a short numbered plan of MCP tool calls. |
| Executor    | `Agents/ExecutionAgent.cs`        | Carries out each step by invoking the named MCP tool.       |
| Reviewer    | `Agents/ReviewerAgent.cs`         | Judges whether the executor's result fulfils the task.      |
| MCP wiring  | `McpToolProvider.cs`              | Connects to the MCP server and loads its tools as `AITool`s.|
| Orchestrator| `Program.cs`                      | Reads the task, drives Planner → Executor → Reviewer loop.  |

---

## Prerequisites

- **.NET 9 SDK**
- A **Groq API key** (free tier works) — sign up at [console.groq.com](https://console.groq.com).
- A running **MCP server** that exposes tools. This project pairs with the sibling `SimpleMcpServer` project, which exposes calculator / text / time tools over HTTP at `http://localhost:5116/`.

---

## Configuration

Settings live in `appsettings.json`:

```json
{
  "Groq": {
    "ApiKey": "<your-groq-api-key>",
    "Model": "openai/gpt-oss-120b",
    "Endpoint": "https://api.groq.com/openai/v1"
  },
  "Mcp": {
    "Endpoint": "http://localhost:5116/"
  }
}
```

| Key             | Purpose                                                                                 |
| --------------- | --------------------------------------------------------------------------------------- |
| `Groq:ApiKey`   | Groq API key. **Do not commit this** — use user-secrets or environment overrides.       |
| `Groq:Model`    | Inference model. `openai/gpt-oss-120b` reliably trusts tool outputs; Llama-3.3-70B has been observed to override tool results. |
| `Groq:Endpoint` | OpenAI-compatible base URL. Swap this (and the key) to point at OpenAI, Together, etc.  |
| `Mcp:Endpoint`  | URL of the MCP server.                                                                  |

### Keeping the API key out of source

```powershell
dotnet user-secrets init
dotnet user-secrets set "Groq:ApiKey" "<your-key>"
```

…then remove the `ApiKey` line from `appsettings.json`. Or replace it with an environment variable read.

---

## Running

1. **Start the MCP server** (in its own terminal):
   ```powershell
   cd ..\SimpleMCP\SimpleMcpServer
   dotnet run
   ```
   It listens on `http://localhost:5116/` by default.

2. **Start the agent app**:
   ```powershell
   cd TaskProcessingAgents
   dotnet run
   ```

3. At the `Task>` prompt, type a request that the MCP tools can fulfil, for example:
   ```
   Task> What is 2 plus 2?
   ```

Each attempt prints the Planner output, the Executor output, and the Reviewer verdict. The loop retries up to `maxAttempts` (currently `2` in `Program.cs:35`) and stops on the first `APPROVED:` reply.

### Example session

```
========== Attempt 1 ==========

--- Planner ---
1. calc_add: a=2, b=2

--- Executor ---
calc_add(2, 2) -> 4

--- Reviewer ---
APPROVED: 4

[Done] Reviewer approved the result.
```

---

## How tool calling works

- On startup, `McpToolProvider.ConnectAsync` opens an HTTP MCP session and calls `ListToolsAsync`. The returned `McpClientTool` instances implement `AITool`, so they slot directly into `ChatOptions.Tools`.
- The Executor is built with `ChatClientAgentOptions { ChatOptions = { Tools = [...], Temperature = 0, Instructions = ... } }`. When the model emits a tool call, `Microsoft.Extensions.AI`'s `FunctionInvokingChatClient` dispatches it through the MCP client → server, and feeds the result back into the next model turn.
- Tool *invocations* are live RPCs. The tool *list* is fetched once at startup — if the server adds or removes tools, restart the agent.

---

## Choosing a model

The Executor's prompt is hardened to insist that the tool result is ground truth (`Agents/ExecutionAgent.cs`), but instruction-following on this constraint is a model capability. Observed behaviour on Groq:

| Model                                | Trusts tool outputs verbatim? |
| ------------------------------------ | ----------------------------- |
| `llama-3.3-70b-versatile`            | No — "corrects" obvious wrong arithmetic |
| `openai/gpt-oss-120b`                | Yes (default)                 |
| `moonshotai/kimi-k2-instruct`        | Yes — designed for agentic use |

If the Executor starts producing answers that disagree with the actual tool return value, swap the model before tightening the prompt further.

---

## Project layout

```
TaskProcessingAgents/
├── Agents/
│   ├── PlannerAgent.cs
│   ├── ExecutionAgent.cs
│   └── ReviewerAgent.cs
├── McpToolProvider.cs
├── Program.cs
├── appsettings.json
└── TaskProcessingAgents.csproj
```
