using PostIt.Wpf.Models;

namespace PostIt.Wpf.Services;

public static class DefaultStudyPlan
{
    public static StudyPlan Create(int totalDays = 40)
    {
        var topics = new List<(int Day, string Title, int Minutes, string? Notes)>
        {
            (1, "C# type system: value vs reference, records, structs", 75, "Be ready to explain stack vs heap without hand-waving."),
            (1, "Nullable reference types and modern C# features", 60, "Focus on C# 10–13 features you would use in production."),
            (2, "LINQ internals and deferred execution", 60, "Where allocations hide, and when LINQ is the wrong tool."),
            (2, "Collections: List, Dictionary, HashSet, and span-friendly types", 60, null),
            (3, "Span<T>, Memory<T>, and stackalloc", 75, "Connect this to high-throughput .NET services."),
            (3, "Strings, encodings, and hidden allocations", 45, null),
            (4, "Generics, covariance, and contravariance", 60, null),
            (4, "Reflection vs source generators", 60, "Know when compile-time generation beats runtime magic."),
            (5, "CLR, JIT, and RyuJIT basics", 75, "What happens from `dotnet run` to native code."),
            (5, "Assemblies, trimming, and Native AOT tradeoffs", 60, null),
            (6, "Garbage collector generations and modes", 75, "Workstation vs server GC, DATAS, and latency."),
            (6, "LOH, pinning, and GC pauses", 45, null),
            (7, "Profiling with BenchmarkDotNet and dotnet-trace", 75, "Have a story of a real performance win."),
            (7, "Dumps, SOS, and diagnosing production hangs", 60, null),
            (8, "IDisposable, IAsyncDisposable, and lifetime", 45, null),
            (8, "Object pooling and ArrayPool<T>", 45, null),
            (9, "async/await state machines", 75, "Draw the state machine on a whiteboard."),
            (9, "SynchronizationContext and ConfigureAwait", 45, "ASP.NET Core vs older ASP.NET vs UI apps."),
            (10, "Task vs ValueTask", 45, null),
            (10, "Cancellation tokens done right", 45, "Propagate, do not swallow, honor at I/O boundaries."),
            (11, "Locks, Monitor, Interlocked, and lock-free basics", 75, null),
            (11, "Concurrent collections and System.Threading.Channels", 60, null),
            (12, "Deadlocks, races, and immutability as a strategy", 60, null),
            (12, "Parallel.ForEach vs PLINQ vs Channels", 45, null),
            (13, "ASP.NET Core request pipeline", 75, "Middleware order, endpoints, and hosting."),
            (13, "Middleware vs filters vs endpoint filters", 45, null),
            (14, "Minimal APIs vs controllers", 60, "When each is clearer for a team."),
            (14, "Validation, ProblemDetails, and API errors", 45, null),
            (15, "Authentication vs authorization", 75, null),
            (15, "JWT, cookies, and identity patterns", 60, "Know the attack surface, not just the happy path."),
            (16, "gRPC, SignalR, and HTTP/2/3", 60, null),
            (16, "Rate limiting, output caching, and health checks", 45, null),
            (17, "EF Core tracking, no-tracking, and change detection", 75, null),
            (17, "Migrations, compiled models, and interceptors", 45, null),
            (18, "SQL indexing and reading a query plan", 75, "Clustered vs nonclustered, covering, sargability."),
            (18, "N+1 queries, cartesian explosion, and split queries", 45, null),
            (19, "Transactions, isolation levels, and locking", 60, null),
            (19, "Redis cache patterns and invalidation", 60, "Cache-aside, stampede, TTL vs explicit invalidation."),
            (20, "Messaging: queues, outbox, and idempotency", 75, null),
            (20, "Consistency choices and CAP in real systems", 45, null),
            (21, "Testing pyramid for .NET services", 60, null),
            (21, "xUnit, Testcontainers, and contract tests", 60, null),
            (22, "What to mock — and what never to mock", 45, null),
            (22, "Characterization tests for legacy code", 45, null),
            (23, "Logging, OpenTelemetry, and metrics", 75, "Traces, metrics, logs as one story."),
            (23, "Correlation IDs and debugging distributed calls", 45, null),
            (24, "CI/CD for .NET: build, test, scan, deploy", 60, null),
            (24, "Analyzers, nullable, and architecture tests", 45, null),
            (25, "Clean architecture vs modular monolith", 75, "Defend a choice with team size and domain."),
            (25, "Dependency inversion in real codebases", 45, null),
            (26, "DDD: aggregates, bounded contexts, domain events", 75, null),
            (26, "When DDD is too much", 30, "Senior judgment is knowing when to stop."),
            (27, "Design patterns seniors actually use", 60, "Strategy, decorator, facade, options, mediator — with costs."),
            (27, "SOLID without dogma", 45, null),
            (28, "HTTP API design and versioning", 60, null),
            (28, "Backward compatibility and contracts", 45, null),
            (29, "System design: load balancing, caching, CDNs", 90, "Practice a URL shortener or news feed."),
            (29, "Capacity estimates and back-of-envelope math", 45, null),
            (30, "Sharding, partitioning, and hot keys", 75, null),
            (30, "Design an order and payment flow", 90, "Idempotency, webhooks, and failure modes."),
            (31, "Microservices vs modular monolith", 60, "Data ownership is the real boundary."),
            (31, "Service-to-service auth and zero-trust basics", 45, null),
            (32, "Resilience: retries, circuit breakers, timeouts", 75, "Polly patterns and when retries make outages worse."),
            (32, "Observability in distributed systems", 45, null),
            (33, "Tech lead vs engineering manager", 45, "Where you want to sit, and why."),
            (33, "Architectural decision records", 45, "Write one ADR for a past choice."),
            (34, "Mentoring and raising the code-review bar", 60, null),
            (34, "Conflict, underperformance, and difficult conversations", 60, "Prepare a STAR story."),
            (35, "Stakeholder communication and tradeoffs", 60, "Product, security, and ops in one room."),
            (35, "Estimation, risk, and saying no", 45, null),
            (36, "Incident leadership and blameless postmortems", 75, "Prepare your worst production story."),
            (36, "Production readiness checklists", 45, null),
            (37, "STAR stories for leadership interviews", 75, "Impact, conflict, failure, influence without authority."),
            (37, "Your production incident narrative", 45, null),
            (38, "System design mock on a whiteboard", 90, "Talk goals, constraints, APIs, data, then scale."),
            (38, "Deep-dive a system you shipped", 60, "Architecture, tradeoffs, what you would change."),
            (39, "Coding interview: complexity and communication", 90, "Narrate tradeoffs; tests; edge cases."),
            (39, "Live-coding habits that read as senior", 45, null),
            (40, "Company research and questions for them", 45, "Ask about delivery, quality, and lead expectations."),
            (40, "Full mock interview and recap", 90, "Close gaps for the last week.")
        };

        var plan = new StudyPlan
        {
            StartDate = DateOnly.FromDateTime(DateTime.Today),
            TotalDays = Math.Max(1, totalDays)
        };
        var color = 0;
        foreach (var (day, title, minutes, notes) in topics)
        {
            if (day > plan.TotalDays)
            {
                continue;
            }

            plan.Topics.Add(new StudyTopic
            {
                Title = title,
                Notes = notes,
                DayNumber = day,
                EstimatedMinutes = minutes,
                ColorIndex = color++ % NoteColors.Palette.Length
            });
        }

        return plan;
    }
}
