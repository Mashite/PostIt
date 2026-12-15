using System.Security.Cryptography;
using System.Text;
using PostIt.Wpf.Models;

namespace PostIt.Wpf.Services;

internal static class LegacyStudyCatalog
{
    private sealed record Lesson(string Key, (int Day, string Topic, int EstimatedMinutes, string StudyHint) Plan)
    {
        // Keys stay fixed even when the curriculum wording changes.
        public Guid Id { get; } = new(SHA256.HashData(Encoding.UTF8.GetBytes($"PostIt/curriculum/2/{Key}"))[..16]);
    }

    private static readonly Lesson[] EngineeringLessons =
    [
        new("dotnet-platforms", (5, ".NET Framework vs .NET Core vs Modern .NET", 45, "Outline how you would migrate a Windows-only service and explain what would make you keep part of it on .NET Framework.")),
        new("oop", (4, "OOP principles, abstract classes, and interfaces", 60, "Model a machine driver with interchangeable implementations. Explain when composition gives you a cleaner design than inheritance.")),
        new("di-lifetimes", (13, "Dependency injection, service lifetimes, and captive dependencies", 75, "Trace scopes in a web request and a worker. Explain how you would spot a singleton holding a scoped dependency.")),
        new("expression-trees", (2, "IEnumerable, IQueryable, and expression trees", 60, "Trace a LINQ query from C# to SQL. Identify where execution happens and how early materialization changes cost and results.")),
        new("clean-code", (27, "DRY, KISS, YAGNI, Clean Code, and refactoring", 60, "Refactor a duplicated workflow behind characterization tests. Explain when keeping two implementations makes change easier.")),

        new("sql-querying", (18, "SQL joins, subqueries, CTEs, and window functions", 75, "Find the latest reading and rolling average per machine. Compare two query shapes using an execution plan.")),
        new("sql-operations", (19, "Stored procedures, views, DELETE, TRUNCATE, and DROP", 60, "Compare how a production cleanup affects schema, locks, and recovery. Explain when a view or procedure is a helpful interface.")),
        new("dapper-pooling", (18, "Dapper vs EF Core and database connection pooling", 60, "Compare a reporting query and a write workflow. Explain how to diagnose pool exhaustion before increasing pool size.")),
        new("ef-concurrency", (17, "EF Core optimistic concurrency and production migrations", 75, "Walk through two operators editing the same record and an expand-and-contract schema change during a rolling release.")),

        new("hosted-workers", (13, "BackgroundService, IHostedService, and scheduled jobs", 60, "Design a telemetry worker with cancellation, scoped dependencies, graceful shutdown, and safe retries.")),
        new("threadpool", (12, "ThreadPool internals and thread starvation", 75, "Explain which counters you would inspect when latency rises under load and how you would distinguish blocking from CPU saturation.")),
        new("api-security", (15, "Advanced API security and OWASP risks", 75, "Review a multi-tenant API for authorization gaps, resource limits, and sensitive logs. Describe defensive tests and monitoring.")),
        new("message-brokers", (20, "RabbitMQ and Azure Service Bus", 75, "Choose a broker for machine events. Compare delivery, retries, ordering, dead-letter handling, and operational overhead.")),
        new("production-performance", (7, "Production debugging and end-to-end API performance optimization", 90, "Trace a slow request through the API, database, and downstream calls. Form a hypothesis and verify the fix with a before-and-after load test.")),

        new("vertical-slices", (25, "Vertical Slice Architecture and CQRS", 75, "Design one work-order use case. Explain when separating reads and writes earns its extra code and consistency costs.")),
        new("domain-integration", (26, "Event-Driven Architecture and domain integration", 75, "Design integration between production and maintenance. Explain event ownership, schema evolution, idempotency, and the outbox.")),

        new("docker", (24, "Docker fundamentals for .NET applications", 75, "Build a small multi-stage image. Explain build caching, non-root execution, image size, and where configuration belongs.")),
        new("compose", (24, "Docker Compose and containerized development environments", 60, "Run an API and database together locally. Explain service discovery, persistent data, and how to handle dependency readiness.")),
        new("kubernetes", (29, "Kubernetes fundamentals", 75, "Map a .NET API to a Deployment, Service, and ingress. Explain what the scheduler and controllers do when a node fails.")),
        new("kubernetes-rollout", (30, "Kubernetes deployment strategies and health probes", 60, "Plan a rolling deployment. Explain which failures belong in startup, readiness, or liveness checks and when you would roll back.")),
        new("aspire", (31, ".NET Aspire and distributed application development", 75, "Model an API, worker, and their dependencies. Show what local orchestration and telemetry reveal before a production deployment.")),
        new("azure", (29, "Azure cloud fundamentals for .NET engineers", 75, "Choose hosting, messaging, and data services for a plant-monitoring API. Explain identity, network boundaries, cost, and reliability.")),
        new("cloud-secrets", (31, "Secrets management and cloud application security", 60, "Plan workload identity and secret rotation. Explain how you would limit privileges and keep secrets out of builds and logs.")),
        new("feature-rollout", (32, "Cloud deployment strategies and feature flags", 60, "Compare a canary with a blue-green release. Define rollback metrics and when to remove the feature flag.")),
    ];

    private static readonly Lesson[] AiLessons =
    [
        new("ai-assistants", (0, "AI coding assistants: GitHub Copilot, Codex, and Claude Code", 60, "Compare how you would delegate the same small change to each assistant. Explain permissions, review boundaries, and evidence you would require.")),
        new("ai-prompts", (0, "Prompt engineering for software engineers", 60, "Turn an ambiguous request into a prompt with constraints, examples, and acceptance tests. Compare two responses using the same criteria.")),
        new("ai-context", (0, "Context engineering and repository understanding", 75, "Give an assistant just enough repository context to trace a feature. Explain how you would check that its source references are current and accurate.")),
        new("ai-coding-agents", (1, "Coding agents, agent skills, and MCP fundamentals", 75, "Sketch an agent that reads project documentation. Explain when to use a skill or tool and where you would set approval and trust boundaries.")),
        new("ai-review", (1, "AI-generated code verification and review", 75, "Review a generated diff for regression risk, security, and maintainability. Trace each claim to a test, source line, or reproducible measurement.")),
        new("ai-testing", (1, "AI-assisted testing, refactoring, and documentation", 60, "Use an assistant to characterize a legacy component. Check that the resulting tests capture behavior and that documentation matches the revised code.")),

        new("llm-dotnet", (2, "LLM fundamentals and AI API integration with .NET", 75, "Outline a .NET client and explain tokens, latency, cancellation, retries, and how you would keep sensitive inputs out of logs.")),
        new("ai-provider", (2, "Microsoft.Extensions.AI and provider abstraction", 75, "Design a provider-neutral chat client and explain where provider differences can still leak through streaming, tools, and error handling.")),
        new("ai-embeddings", (2, "Embeddings and vector databases", 75, "Design retrieval for equipment manuals. Compare vector and keyword search, metadata filters, chunk size, and index refresh costs.")),
        new("ai-rag", (3, "Retrieval-Augmented Generation (RAG)", 90, "Build a grounded manual lookup design. Explain how you would evaluate retrieval, cite evidence, and handle missing or contradictory documents.")),
        new("ai-agent-framework", (3, "AI agents and Microsoft Agent Framework", 90, "Compare an agent with a deterministic workflow for triaging alarms. Define stopping conditions, state, and where an operator makes the decision.")),
        new("ai-functions", (3, "LLM function calling and structured tool execution", 75, "Design a tool that reads a work-order status. Validate arguments, restrict permissions, and explain how you would handle a failed or repeated call.")),
        new("ai-mcp-dotnet", (4, "MCP servers and .NET tool integration", 75, "Sketch a read-only .NET tool for querying maintenance records. Explain tool discovery, input validation, authorization, and isolation from untrusted content.")),
        new("ai-evals", (4, "AI evaluation, security, and observability", 90, "Create an evaluation set for a plant assistant. Measure answer quality, latency, cost, and refusals while keeping sensitive payloads out of telemetry.")),
        new("ai-factory", (5, "Design an AI-powered manufacturing monitoring agent", 90, "Design a read-only assistant that correlates alarms with manuals and recent sensor readings. Explain stale data, false alerts, and operator escalation.")),
        new("ai-system-design", (5, "AI engineering system design and senior interview review", 90, "Draw a retrieval and tool-use system under a latency and cost budget. Defend your reliability, evaluation, and incident-response choices.")),
    ];

    private static readonly Dictionary<Guid, Lesson> AddedTopics =
        EngineeringLessons.Concat(AiLessons).ToDictionary(lesson => lesson.Id);

    internal static bool TryIdentify(StudyTopic topic, out string? seedHint, out bool titleMatches)
    {
        if (AddedTopics.TryGetValue(topic.Id, out var added))
        {
            seedHint = added.Plan.StudyHint;
            titleMatches = topic.Title == added.Plan.Topic;
            return true;
        }

        // The first seed used randomly generated IDs. Require a second signal from
        // the seed before classifying a record as predefined.
        var originals = DefaultStudyPlan.OriginalTopics;
        for (var index = 0; index < originals.Count; index++)
        {
            var original = originals[index];
            if (topic.Title == original.Title && topic.EstimatedMinutes == original.Minutes &&
                (topic.Notes == original.Notes || topic.ColorIndex == index % NoteColors.Palette.Length ||
                    topic.DayNumber == original.Day))
            {
                seedHint = original.Notes;
                titleMatches = true;
                return true;
            }
        }

        seedHint = null;
        titleMatches = false;
        return false;
    }
}
