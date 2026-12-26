using Portfolio.Domain.Entities;

namespace Portfolio.Infrastructure.Persistence;

/// <summary>
/// The articles a database starts with. Seeded only while the Articles table is empty, so edits made in the admin
/// are never overwritten. Written in the RichText markup.
/// </summary>
public static partial class ArticleSeedData
{
    public const string PillarSlug = "enterprise-dotnet-9-desktop-architecture-ai-tooling";

    public static Article Pillar => new()
    {
        Slug = PillarSlug,
        Title = "Enterprise .NET 9 Desktop Architecture & AI Agent Tooling",
        Summary = "A comprehensive architectural blueprint for building high-performance, modular Windows desktop applications in .NET 9: multi-process isolation, Named Pipe IPC, embedded React WebViews, and native Claude GenAI pipeline orchestration.",
        Category = "Enterprise Architecture",
        TechStack = "C#, .NET 9, WinUI 3, WPF, WebView2, Claude API, Named Pipes",
        PublishedDate = new DateOnly(2026, 11, 1),
        IsPillar = true,
        PillarSlug = "",
        TargetKeyword = "Enterprise .NET 9 desktop architecture",
        Highlights = "Multi-process isolation separating long-lived background workers from UI render loops\nLow-latency IPC using JSON-RPC 2.0 over Windows Named Pipes\nEmbedding Evergreen WebView2 controls with React micro-frontends in WPF and WinUI 3\nClaude structured output pipelines with rigid schema validation and conversational refinement",
        Body = """"
            Modern enterprise software demands a delicate balance: the raw computational performance, hardware access, and OS integration of native Windows runtimes, paired with the rapid UI delivery and rich component ecosystems of modern web technologies.

            For teams shipping mission-critical desktop suites—such as CAD tools, specialized developer environments, or productivity add-ins inside Microsoft Office—monolithic desktop architectures are no longer viable. Memory leaks in third-party libraries crash host processes, legacy COM threading blocks UI rendering, and rigid build cycles delay feature releases.

            This guide describes the architecture I work with on .NET 9.

            ## Architectural Principles

            Enterprise desktop systems operating at scale succeed when three core architectural boundaries are maintained:

            - **Presentation-Only UI Layer:** The desktop chrome (WinUI 3 or WPF) and any embedded web views (WebView2) act purely as view layers. They maintain zero business logic and zero direct database access.
            - **Multi-Process Isolation:** Heavy background workloads, LLM inference pipelines, and integration drivers run out-of-process. An unexpected crash or native unmanaged memory leak in a plugin never brings down the primary workspace.
            - **Strictly Shared Contracts:** Inter-process communication operates on typed request-response and event-stream contracts, decoupled from the underlying transport mechanism.

            ## The Multi-Process Desktop Topology

            Rather than loading all features into a single heavy executable, the architecture divides responsibilities across three dedicated process tiers:

            ```
            +-------------------------------------------------------------------+
            |                     Host / Launcher Process                       |
            |      (WinUI 3 / WPF Shell, Licensing, Process Coordinator)        |
            +-------------------------------------------------------------------+
                                              |
                              JSON-RPC 2.0 Over Named Pipes
                                              |
                       +----------------------+----------------------+
                       |                                             |
                       v                                             v
            +------------------------------+      +-------------------------------+
            |   Enterprise Product Tier    |      |     GenAI & Worker Daemon     |
            | (.NET 9 + React in WebView2) |      |   (Claude API, Local Tools)   |
            +------------------------------+      +-------------------------------+
            ```

            ### 1. The Coordinator / Launcher
            Responsible for authentication, license entitlement validation, silent delta updates, and process lifetime management. It boots secondary applications and establishes authenticated communication channels.

            ### 2. The Product Hosts
            Domain-specific tools (such as Office add-in taskpanes or standalone diagnostic tools). Each host embeds Microsoft Edge WebView2, loading a Vite-bundled React/TypeScript single-page application communicating with its local .NET 9 host via type-safe message passing.

            ### 3. The GenAI & Agent Worker Daemon
            A headless background worker that manages API communication with LLM providers (Anthropic Claude), validates structured JSON outputs, maintains conversation trees, and exposes actions through standardized Model Context Protocol (MCP) tool endpoints.

            ## Low-Latency IPC: Why Named Pipes Win

            Desktop processes communicating locally have several transport options. In enterprise environments, local loopback HTTP (`localhost:PORT`) introduces severe security and operational vulnerabilities: port collision conflicts with other software, enterprise firewalls intercepting loopback traffic, and serialization overhead.

            Windows Named Pipes offer significant advantages:

            - **Zero Port Footprint:** Named pipes use OS kernel memory objects (`\\.\pipe\PipeName`), avoiding firewall alerts and port binding collisions.
            - **Access Control Lists (ACLs):** Windows security identifiers (SIDs) control who can connect. `PipeOptions.CurrentUserOnly` limits a pipe to the same user account.
            - **Low Overhead:** Local messages skip the TCP stack and HTTP framing.

            For the detailed implementation guide, read our cluster deep-dive:
            [How to Implement Low-Latency JSON-RPC 2.0 Over Named-Pipe IPC in WinUI 3](/article/low-latency-json-rpc-named-pipe-ipc-winui-3).

            ## Hybrid Web/Native Integration with WebView2

            While XAML and WinUI 3 provide exceptional performance for native controls, web technologies lead in rapid UI iteration, design-system sharing, and complex dynamic layouts.

            Embedding React inside .NET 9 via WebView2 requires a strictly typed bridge:

            ```csharp
            // C# Native Bridge Host
            public async Task InitializeWebViewAsync(CoreWebView2 webView)
            {
                await webView.AddScriptToExecuteOnDocumentCreatedAsync("""
                    window.chrome.webview.addEventListener('message', event => {
                        window.dispatchEvent(new CustomEvent('host-message', { detail: event.data }));
                    });
                """);

                webView.WebMessageReceived += (s, e) =>
                {
                    var envelope = JsonSerializer.Deserialize<BridgeMessage>(e.WebMessageAsJson);
                    _dispatcher.Dispatch(envelope);
                };
            }
            ```

            To learn how this pattern replaces legacy VSTO add-ins inside PowerPoint and Excel, explore:
            [Building Microsoft Office Add-Ins with .NET 9, WPF, and React WebViews](/article/office-add-ins-dotnet-9-wpf-react-webviews).

            ## Orchestrating GenAI Agent Workflows

            Integrating LLMs into production desktop tools requires moving past naive text generation to structured schema synthesis. When generating complex artifacts—such as project timelines, database schemas, or Unity level data—hallucinations must be caught before rendering.

            Our pipeline employs three verification rings:
            1. **JSON Schema Enforcement:** Requiring Claude to respond through strict tool-calling contracts.
            2. **Deterministic Heuristic Validation:** Pre-render sanity checks (e.g. verifying graph connectivity or time-range overlap).
            3. **Clarifying-Question Feedback Loops:** Prompting the user for ambiguous specifications before running generative passes.

            For the case study and code on automating level design with Claude in Unity (cutting production time 70–80%), see:
            [Automating Level Design: Integrating the Claude API for Asset Workflows in Unity](/article/automating-level-design-claude-api-unity).

            ## Summary & Architectural Checklist

            When architecting enterprise Windows desktop solutions in 2026:
            - Decouple your launcher, products, and AI tooling into isolated processes.
            - Standardize on JSON-RPC 2.0 over Named Pipes for high-throughput, secure communication.
            - Leverage React micro-frontends inside WebView2 for agile UI design while keeping heavy processing in .NET 9.
            - Guard AI workflows behind strict schema constraints and validation harnesses.
            """",
    };

    public static Article ClusterIpc => new()
    {
        Slug = "low-latency-json-rpc-named-pipe-ipc-winui-3",
        Title = "How to Implement Low-Latency JSON-RPC 2.0 Over Named-Pipe IPC in WinUI 3",
        Summary = "Step-by-step engineering tutorial implementing high-throughput JSON-RPC 2.0 over Windows Named Pipes in C# and WinUI 3, covering connection handling, cancellation tokens and UI-thread dispatching.",
        Category = "Desktop & Systems IPC",
        TechStack = "C#, .NET 9, WinUI 3, StreamJsonRpc, Named Pipes",
        PublishedDate = new DateOnly(2026, 11, 3),
        IsPillar = false,
        PillarSlug = PillarSlug,
        TargetKeyword = "WinUI 3 named pipe IPC JSON-RPC C#",
        Highlights = "No local network port to bind, and no firewall prompt\nDuplex bidirectional streaming using StreamJsonRpc and NamedPipeServerStream\nResilient error recovery: handling pipe disconnection, target restarts, and cancellation\nSTA thread dispatching: safely marshaling IPC callbacks into the WinUI 3 UI thread",
        Body = """"
            When decomposing a monolithic Windows application into multi-process architectures, inter-process communication (IPC) speed is critical. While HTTP loopback servers or gRPC are common for microservices, on Windows desktop they bring significant friction: port conflicts, firewall permissions, and serialization overhead.

            Windows Named Pipes paired with Microsoft's official `StreamJsonRpc` library provide an industrial-strength solution: low latency, duplex streaming, and no network configuration.

            ## Why StreamJsonRpc with Named Pipes?

            `StreamJsonRpc` is a battle-tested .NET library built by the Visual Studio team to coordinate processes in high-throughput environments. It handles:
            - JSON-RPC 2.0 message framing and protocol serialization.
            - Request/response matching across asynchronous streams.
            - Bidirectional remote method invocation (both server and client can call each other).
            - Native `CancellationToken` propagation across process boundaries.

            ## Implementing the Named Pipe Server

            Here is the core server architecture running inside your background service or coordinator daemon:

            ```csharp
            using System.IO.Pipes;
            using StreamJsonRpc;

            public sealed class RpcServer : IAsyncDisposable
            {
                private readonly string _pipeName;
                private readonly object _serviceTarget;
                private readonly CancellationTokenSource _cts = new();

                public RpcServer(string pipeName, object serviceTarget)
                {
                    _pipeName = pipeName;
                    _serviceTarget = serviceTarget;
                }

                public void Start() => Task.Run(() => ListenLoopAsync(_cts.Token));

                private async Task ListenLoopAsync(CancellationToken ct)
                {
                    while (!ct.IsCancellationRequested)
                    {
                        var pipe = new NamedPipeServerStream(
                            _pipeName,
                            PipeDirection.InOut,
                            NamedPipeServerStream.MaxAllowedServerInstances,
                            PipeTransmissionMode.Byte,
                            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

                        await pipe.WaitForConnectionAsync(ct);
                        _ = HandleConnectionAsync(pipe, ct);
                    }
                }

                private async Task HandleConnectionAsync(NamedPipeServerStream pipe, CancellationToken ct)
                {
                    await using var stream = pipe;
                    using var rpc = JsonRpc.Attach(stream, _serviceTarget);
                    try
                    {
                        await rpc.Completion;
                    }
                    catch (Exception ex) when (ex is IOException or ConnectionLostException)
                    {
                        // The client went away. The listen loop is already waiting for the next one.
                    }
                }

                public ValueTask DisposeAsync()
                {
                    _cts.Cancel();
                    _cts.Dispose();
                    return ValueTask.CompletedTask;
                }
            }
            ```

            ## Implementing the WinUI 3 Client

            On the WinUI 3 application side, the client connects to the named pipe and invokes remote methods as simple asynchronous C# contracts.

            ```csharp
            using System.IO.Pipes;
            using StreamJsonRpc;

            public interface IDiagnosticsContract
            {
                Task<DiagnosticsReport> RunDiagnosticsAsync(int processId, CancellationToken ct);
            }

            public sealed class RpcClient : IAsyncDisposable
            {
                private NamedPipeClientStream? _pipe;
                private JsonRpc? _rpc;

                public async Task<IDiagnosticsContract> ConnectAsync(string pipeName, CancellationToken ct)
                {
                    _pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut,
                        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await _pipe.ConnectAsync(3000, ct);

                    _rpc = new JsonRpc(_pipe);
                    var contract = _rpc.Attach<IDiagnosticsContract>();
                    _rpc.StartListening();
                    return contract;
                }

                public async ValueTask DisposeAsync()
                {
                    _rpc?.Dispose();
                    if (_pipe is not null) await _pipe.DisposeAsync();
                }
            }
            ```

            ## Marshaling to the WinUI 3 UI Thread

            A critical pitfall when handling incoming IPC notifications on WinUI 3 is thread affinity. `StreamJsonRpc` fires callbacks on background thread pool threads. Accessing UI elements directly throws a wrong-thread COM exception.

            Always marshal back to the WinUI `DispatcherQueue`:

            ```csharp
            public void OnProgressUpdated(int percentage)
            {
                // Dispatched onto the WinUI 3 UI thread
                _dispatcherQueue.TryEnqueue(() =>
                {
                    ProgressBar.Value = percentage;
                });
            }
            ```

            ## Measure It on Your Own Payloads

            Latency depends on message size, serializer and machine, so compare transports with the messages your application really sends:

            ```csharp
            await contract.RunDiagnosticsAsync(pid, ct);   // warm up first

            var clock = Stopwatch.StartNew();
            for (var i = 0; i < 1_000; i++) await contract.RunDiagnosticsAsync(pid, ct);
            Console.WriteLine($"{clock.Elapsed.TotalMilliseconds / 1_000:F3} ms per call");
            ```

            Whatever the numbers say, named pipes keep two practical advantages over loopback HTTP and gRPC over TCP: there is no port to collide with, and no certificate to manage.

            For the broader multi-process design pattern this fits into, see our pillar architecture:
            [Enterprise .NET 9 Desktop Architecture & AI Agent Tooling](/article/enterprise-dotnet-9-desktop-architecture-ai-tooling).
            """",
    };

    public static Article ClusterUnity => new()
    {
        Slug = "automating-level-design-claude-api-unity",
        Title = "Automating Level Design: Integrating the Claude API for Asset Workflows in Unity",
        Summary = "How an AI-assisted pipeline built on the Claude API and Unity editor tools cut level production for Fruit Ninja Adventure from 5–15 days to 1–5: structured output, curves in code, and checks before a designer sees it.",
        Category = "Unity & Generative AI",
        TechStack = "Unity, C#, Anthropic Claude API, Editor scripting",
        PublishedDate = new DateOnly(2026, 11, 5),
        IsPillar = false,
        PillarSlug = PillarSlug,
        TargetKeyword = "Unity level creation automation Claude API",
        Highlights = "Level production cut by 70–80%, from 5–15 days to 1–5\nThe model returns data in a fixed schema, never code\nSpawn timing and slice arcs are worked out by C# curves, not by the model\nLevels that can't be played are rejected before a designer opens them",
        Body = """"
            Building a level for *Fruit Ninja Adventure* used to take 5 to 15 days. Someone had to shape how fruit is thrown, how often bombs appear, how fast everything moves and how the difficulty builds, and every change to that meant another round of tuning.

            At UserWise I built an AI-assisted level creation pipeline on Anthropic's Claude API and custom Unity editor tools. It brought production down by **70–80%**, to **1–5 days** a level, and let designers do most of the work without an engineer.

            The code below is simplified to show the pattern. It is not the production source.

            ## Don't Ask the Model for a Level

            Free text is the wrong output for a game engine. One missing field and the level doesn't load. Three rules kept the model useful:

            - **Ask for data, not code.** The model fills in a fixed schema.
            - **Keep the exact numbers in C#.** The model chooses intent, such as "a calm opening, then a burst". Code turns that into timings and arcs.
            - **Check everything.** Output is a draft until validation passes.

            ## A Schema for Waves

            With Claude's tool use, the schema is part of the request:

            ```json
            {
              "name": "draft_level",
              "description": "Drafts the waves of a fruit-slicing level",
              "input_schema": {
                "type": "object",
                "properties": {
                  "difficulty": { "type": "integer", "minimum": 1, "maximum": 5 },
                  "waves": {
                    "type": "array",
                    "items": {
                      "type": "object",
                      "properties": {
                        "pacing": { "type": "string", "enum": ["Calm", "Steady", "Burst"] },
                        "fruitCount": { "type": "integer", "minimum": 1 },
                        "bombCount": { "type": "integer", "minimum": 0 },
                        "seconds": { "type": "number" }
                      },
                      "required": ["pacing", "fruitCount", "bombCount", "seconds"]
                    }
                  }
                },
                "required": ["difficulty", "waves"]
              }
            }
            ```

            ## An Editor Window for Designers

            Designers describe what they want inside Unity and get a level asset they can preview and adjust. `OnGUI` runs many times a second and must not wait, so the button starts a separate task:

            ```csharp
            #if UNITY_EDITOR
            using System;
            using System.Threading.Tasks;
            using UnityEditor;
            using UnityEngine;

            public class LevelDraftWindow : EditorWindow
            {
                private string _goal = "A calm opening that builds to one intense burst";
                private bool _busy;

                [MenuItem("Tools/Level Draft")]
                public static void ShowWindow() => GetWindow<LevelDraftWindow>("Level Draft");

                private void OnGUI()
                {
                    _goal = EditorGUILayout.TextField("Goal", _goal);
                    using (new EditorGUI.DisabledScope(_busy))
                    {
                        if (GUILayout.Button("Draft level")) _ = DraftAsync();
                    }
                }

                private async Task DraftAsync()
                {
                    _busy = true;
                    try
                    {
                        var draft = await LevelDraftClient.RequestAsync(_goal);
                        var level = LevelBuilder.Build(draft);   // curves turn waves into spawn times and arcs
                        Undo.RegisterCreatedObjectUndo(level, "Draft level");
                        Selection.activeObject = level;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                    finally
                    {
                        _busy = false;
                        Repaint();
                    }
                }
            }
            #endif
            ```

            Keep the API key out of the project. The request should go through a small backend, or read the key from the designer's own machine.

            ## Checks Before a Designer Looks

            The validator looks for levels that load correctly and still can't be played:

            - Fruit packed so closely that no slice can reach it all.
            - Bombs that overlap the only sensible path.
            - Timing that leaves the player waiting on something that never comes.

            A failed check is specific enough to send back as the next message, for example: "Wave 4 has 9 fruit in 1.2 seconds. Spread them out or use fewer."

            ## What Changed

            Designers moved from asking for levels to making them. Engineers stopped being the bottleneck and worked on the tools instead. The project went from design to production in three months.

            The model was the visible part, but the schema, the curves and the validator are what made its output usable.

            See how AI tooling fits into a larger desktop system:
            [Enterprise .NET 9 Desktop Architecture & AI Agent Tooling](/article/enterprise-dotnet-9-desktop-architecture-ai-tooling).
            """",
    };

    public static Article ClusterOffice => new()
    {
        Slug = "office-add-ins-dotnet-9-wpf-react-webviews",
        Title = "Building Microsoft Office Add-Ins with .NET 9, WPF, and React WebViews",
        Summary = "Architecting enterprise Microsoft Office add-ins that bypass legacy VSTO constraints by combining an isolated .NET 9 host, WPF presentation, and React/TypeScript web apps embedded via Edge WebView2.",
        Category = "Office Add-Ins & Hybrid Desktop",
        TechStack = "C#, .NET 9, WPF, React, TypeScript, WebView2, PowerPoint COM",
        PublishedDate = new DateOnly(2026, 11, 7),
        IsPillar = false,
        PillarSlug = PillarSlug,
        TargetKeyword = "Office add-in .NET 9 React WebView2",
        Highlights = "Bypassing legacy VSTO limitations while maintaining rich Office COM automation access\nType-safe bidirectional messaging bridge between React (Zustand) and .NET 9\nCOM STA threading protection: keeping PowerPoint and Excel responsive during heavy computation\nUnified design language: sharing web design systems across desktop add-ins and SaaS dashboards",
        Body = """"
            For enterprise teams automating Microsoft PowerPoint and Excel workflows, building add-ins has historically meant choosing between two suboptimal options:

            - **Legacy VSTO (Visual Studio Tools for Office):** Full access to Office COM APIs, but chained to archaic .NET Framework runtimes, brittle Windows Forms/WPF UIs, and painful deployment lifecycles.
            - **Modern Web Add-Ins (Office.js):** Cross-platform web UIs, but severely sandboxed with restricted access to heavy file system operations, local AI models, and deep Office object model features.

            At Lucen Software, while engineering the next generation of our Office Timeline suite, we established a hybrid third way: **an isolated .NET 9 desktop process running WPF and Microsoft Edge WebView2**, bridged to PowerPoint COM interfaces and modern React frontends.

            ## The Hybrid Add-In Stack

            ```
            +--------------------------------------------------------+
            |      Microsoft PowerPoint / Excel Host Process         |
            |           (COM Object Model & Native Chrome)           |
            +--------------------------------------------------------+
                                        |
                            Custom TaskPane Window
                                        |
            +--------------------------------------------------------+
            |            WPF Host Shell (.NET 9 Runtime)             |
            |     - Edge WebView2 Controller                         |
            |     - COM STA Thread Dispatcher                        |
            |     - GenAI Claude API Orchestrator                    |
            +--------------------------------------------------------+
                                        |
                           Bidirectional JSON Bridge
                                        |
            +--------------------------------------------------------+
            |          React 19 / TypeScript Micro-Frontend          |
            |           (Modern UI, Tailwind CSS, Zustand)           |
            +--------------------------------------------------------+
            ```

            ## Type-Safe React to C# Web Message Bridge

            Inside WebView2, user interactions in React post structured JSON messages to the C# WPF host.

            ### 1. TypeScript Contract
            ```typescript
            export interface HostBridgeAction<T = unknown> {
                type: 'INSERT_SHAPE' | 'GENERATE_AI_DIAGRAM' | 'EXPORT_DATA';
                payload: T;
            }

            export function sendToHost<T>(action: HostBridgeAction<T>): void {
                if (window.chrome?.webview) {
                    window.chrome.webview.postMessage(action);
                }
            }
            ```

            ### 2. C# Dispatcher & STA Threading Protection
            Because PowerPoint's COM object model requires calls to originate on a Single-Threaded Apartment (STA) thread, asynchronous operations in .NET 9 must never directly call into `PowerPoint.Application` from thread-pool threads:

            ```csharp
            public class AddInBridge
            {
                private readonly Microsoft.Office.Interop.PowerPoint.Application _powerPoint;
                private readonly SynchronizationContext _staContext;

                public AddInBridge(Microsoft.Office.Interop.PowerPoint.Application app)
                {
                    _powerPoint = app;
                    _staContext = SynchronizationContext.Current
                        ?? throw new InvalidOperationException("Create the bridge on the STA UI thread.");
                }

                public void HandleMessage(string json)
                {
                    using var doc = JsonDocument.Parse(json);
                    var type = doc.RootElement.GetProperty("type").GetString();

                    if (type == "INSERT_SHAPE")
                    {
                        var text = doc.RootElement.GetProperty("payload").GetProperty("text").GetString();

                        // Safely marshal into PowerPoint's STA thread
                        _staContext.Post(_ =>
                        {
                            var slide = _powerPoint.ActiveWindow.View.Slide;
                            var shape = slide.Shapes.AddShape(
                                MsoAutoShapeType.msoShapeRoundedRectangle, 100, 100, 200, 80);
                            shape.TextFrame.TextRange.Text = text;
                        }, null);
                    }
                }
            }
            ```

            ## Seamless Shared Component Libraries

            The crowning benefit of this architecture is UI code reuse. The exact same React timeline visualizer, theme switcher, and AI prompt controls running inside PowerPoint's native taskpane can be shared with web SaaS applications and standalone browser tools without rewriting a single component.

            Learn more about the full desktop topology this pattern anchors:
            [Enterprise .NET 9 Desktop Architecture & AI Agent Tooling](/article/enterprise-dotnet-9-desktop-architecture-ai-tooling).
            """",
    };

    /// <summary>Fresh instances in list order: the pillar leads, and the home page shows it with the next three.</summary>
    public static List<Article> All()
    {
        List<Article> all =
        [
            Pillar, Island, CookieFreeStats, ObservableProperties,
            ClusterIpc, ClusterUnity, ClusterOffice,
            SubclassDropdown, FreeHosting, AgentWorkflow,
        ];
        for (var i = 0; i < all.Count; i++) all[i].SortOrder = i + 1;
        return all;
    }
}
