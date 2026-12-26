using Portfolio.Domain.Entities;

namespace Portfolio.Infrastructure.Persistence;

/// <summary>Articles about things built for this site and in open source, written from that code.</summary>
public static partial class ArticleSeedData
{
    public static Article Island => new()
    {
        Slug = "threejs-island-generated-in-code",
        Title = "Building a 3D Island for My Portfolio Without a Single Asset File",
        Summary = "The island at /world has no 3D models, textures or audio files. The terrain is a function, the trees are merged primitives, and the surf is filtered noise. Here is how it fits together.",
        Category = "three.js & WebGL",
        TechStack = "three.js, JavaScript, WebGL, GLSL, Web Audio, Vite",
        PublishedDate = new DateOnly(2026, 12, 26),
        TargetKeyword = "three.js procedural island",
        Highlights = "The coastline, height and surface type are plain functions that everything else samples\nSeeded randomness keeps the island identical on every visit\nOne shared wind shader moves the plants and parts the grass around you\nAll sound is synthesized live with Web Audio",
        Body = """"
            My portfolio has a page where you can walk around a small island, fish off a pier, sit by a campfire and climb a hill past the milestones of my career. You can [visit it here](/world/).

            I gave myself one rule: no asset files. No models, no textures, no recordings. Everything is generated in JavaScript when the page loads. The whole thing, three.js included, is one script of about 800 KB, or roughly 220 KB compressed.

            The rule sounds like a stunt, but it turned out to make the project simpler. There is no asset pipeline, and every object can be changed by editing a number.

            ## The island is a function

            The most useful decision was to define the shape once, as a function of position:

            ```js
            /** Raw inland-ness: 1 at the centre, 0 on the coast, negative out at sea. */
            function mask(x, z) {
                const e = Math.sqrt((x / ISLAND.rx) ** 2 + (z / ISLAND.rz) ** 2);
                const wobble = (fbm(x * 0.018 + 4, z * 0.018 - 2, 3) - 0.5) * 0.22;
                const cape = Math.exp(-((x - CAPE.x) ** 2 + (z - CAPE.z) ** 2) / (2 * CAPE.r ** 2)) * 0.3;
                return 1 - e + wobble + cape;
            }
            ```

            It is an ellipse with a noisy edge and one bump for the lighthouse headland. A second function, `heightAt(x, z)`, turns that into metres above the sea: a beach, a gentle interior, cliffs in the north and a hill with a flat top.

            Everything else asks those functions questions:

            - The terrain mesh samples the height at each vertex.
            - The player stands at the height under their feet.
            - Grass grows only where `isMeadow` says it may: not on the beach, a path or a steep slope.
            - Footsteps ask `surfaceKind` whether they are on sand, wood, rock or grass.
            - The pier finds its own spot by searching outward for the coastline.

            Because there is one definition, moving the hill moves the path, the grass and the lookout with it. Nothing floats, because nothing holds its own copy of the ground.

            ## Random, but the same every time

            Shell spots, planted flowers and the map all depend on the island staying put between visits. So nothing that shapes the world uses `Math.random`. It uses a tiny seeded generator, mulberry32, plus value noise built on an integer hash.

            `Math.random` is still allowed where repetition would be worse than change, such as the melody.

            ## One draw call per kind of plant

            Each kind of tree is built from cylinders, cones and slightly squashed icosahedrons, coloured per vertex and merged into one geometry. An `InstancedMesh` then draws every copy together.

            Movement comes from a function that patches three.js's standard material with `onBeforeCompile`. It sways each vertex by its height squared, so trunks stay planted and the tips move:

            ```glsl
            float tip = clamp(position.y / uHeight, 0.0, 1.0); tip *= tip;
            float ph = base.x * 0.21 + base.y * 0.17;
            wpos.x += (sin(uTime * 1.6 + ph) * 0.45 + gust * 0.7) * uSway * tip;
            ```

            The same shader receives the player's position and pushes nearby grass away. It is a few lines, and it does more to make the place feel real than anything else I added.

            One detail that matters: if you patch materials this way, set `customProgramCacheKey` too. Otherwise three.js can treat two differently patched materials as the same program.

            ## A sea that knows how deep it is

            The water is a sum of five Gerstner waves computed on the GPU, on a radial grid that follows the camera, dense underfoot and sparse near the horizon.

            The shader also needs to know where the shore is, to calm the waves in the shallows, tint them turquoise and draw foam. Reading the depth buffer is the usual answer. Here I already had `heightAt`, so at load I bake the depth into a 256 by 256 texture, and the shader looks it up.

            ## Sound from noise

            Surf, wind and fire are all the same four seconds of soft noise, looped through different filters. The surf gets louder as you approach the water, using a coarse distance-to-shore grid. Crickets are a high tone chopped by a fast pulse. The music picks chords and a few notes from a scale, with a different set at night.

            ## Keeping it usable

            - Quality adjusts itself: if the first seconds run below about 42 frames per second, it drops a level.
            - If WebGL is missing, the visitor is sent to the normal site.
            - If the system asks for reduced motion, the waves are calmer and the opening camera flight is skipped.
            - The project gallery and career trail come from the same API and database as the rest of the site, so the island never goes out of date.

            ## What I would tell someone starting one

            Write the ground as a function before you write any mesh. The mesh, the plants, the footsteps and the sea are then all small, because each one only has to ask.
            """",
    };

    public static Article CookieFreeStats => new()
    {
        Slug = "cookie-free-visitor-analytics-aspnet-core",
        Title = "Visitor Analytics Without Cookies or Stored IPs in ASP.NET Core",
        Summary = "How this site counts visitors with no cookies, no third-party script and no stored visitor IP addresses: a daily in-memory salt, one small endpoint, and a clear list of what it cannot tell me.",
        Category = "Backend & Privacy",
        TechStack = "C#, ASP.NET Core, PostgreSQL, EF Core, JavaScript",
        PublishedDate = new DateOnly(2026, 12, 26),
        TargetKeyword = "cookie-free analytics ASP.NET Core",
        Highlights = "Visitors are counted with a keyed hash whose secret lives only in memory and changes daily\nCountry comes from the browser time zone, not from the IP address\nDo Not Track and Global Privacy Control are honoured in the browser and again on the server\nThe trade-off is stated openly: no returning-visitor numbers across days",
        Body = """"
            I wanted to know which projects people open and where they come from. I did not want a cookie banner, a third-party script, or a table of visitors' IP addresses that I would then have to protect.

            So the site has its own small analytics. This is how it works, and what it gives up.

            ## The problem with counting people

            Page views are easy. Unique visitors are harder, because you need to recognise the same person twice without keeping something that identifies them.

            Hashing the IP address is the common shortcut, and on its own it is weak. There are only about four billion IPv4 addresses, so anyone holding the table can hash all of them and look for matches.

            ## A salt that nobody keeps

            The fix is to key the hash with a random secret, and then lose the secret:

            ```csharp
            public string Hash(string? clientIp, string? userAgent)
            {
                var salt = SaltForToday();
                var input = Encoding.UTF8.GetBytes($"{clientIp}\n{userAgent}");
                return Convert.ToHexStringLower(HMACSHA256.HashData(salt, input))[..HashLength];
            }
            ```

            `SaltForToday` returns 32 random bytes held only in the process's memory. When the UTC date changes they are replaced and the old ones are gone. After that nobody can test a guessed address against yesterday's rows, including me with full access to the database.

            The date check happens inside a lock, with the clock read under the same lock. Otherwise a request that read the time just before midnight could finish after one that read it just after, and switch the day back.

            ## The endpoint

            The page sends one small JSON report with `sendBeacon`: the path, the referrer, the time zone, the language and the screen width. The endpoint accepts anonymous posts from the internet, so it is strict:

            - It takes only JSON, only from the same origin, and only up to a small size limit, checked while reading rather than trusted from the header.
            - It is rate limited per client address.
            - It drops known bots and my own signed-in visits.
            - It answers `204 No Content` when it chooses to ignore a report, so a caller learns nothing from the reply.

            Unlike a page view, a sign-in attempt on the admin account does record the address, because that log exists to spot attacks. The privacy page is the right place to be exact about differences like that.

            ## Country without a GeoIP database

            Browsers report an IANA time zone such as `Asia/Karachi`, and the tz database maps zones to countries. I embedded that table, along with the older names that browsers still send, such as `Asia/Calcutta`. When there is no usable zone, the language tag's region is the fallback.

            It is approximate. It is also free, needs no lookups, and never touches the address.

            ## Opting out has to work twice

            If the browser sends Do Not Track or Global Privacy Control, the script sends nothing. The server checks the same headers and ignores the report anyway. There are two clients, the site and the [3D island](/world/), and a rule enforced in one place cannot be forgotten in the other.

            ## What I gave up

            - **No returning visitors across days.** Someone who comes back tomorrow is a new visitor. That is the point of the design.
            - **Some double counting.** A server restart picks a new salt, and a phone that moves from Wi-Fi to mobile data has a new address.
            - **Some merging.** Two people behind one office connection with the same browser version count as one.

            For a portfolio these errors do not change any decision I would make. Everything older than 180 days is deleted by a daily background job.

            ## Was it worth writing?

            For a business site I would look at an existing privacy-friendly product first. Here it was a good trade: a few small classes, all covered by tests, and a [privacy page](/privacy) I can write in plain words because I know exactly what is stored.
            """",
    };

    public static Article ObservableProperties => new()
    {
        Slug = "unity-observable-properties-zero-allocation",
        Title = "Thread-Safe Observable Properties in Unity Without Per-Update Allocations",
        Summary = "The design behind my open-source observable property package for Unity: a cached delegate, a ring buffer, one notification per frame, and the edge cases I still want to fix.",
        Category = "Unity",
        TechStack = "Unity, C#",
        PublishedDate = new DateOnly(2026, 12, 26),
        TargetKeyword = "Unity observable property zero allocation",
        Highlights = "Set a value from any thread and get the callback on the main thread\nMany changes in one frame become one notification with the latest value\nNo allocation per update, thanks to one cached delegate and pre-allocated buffers\nAn honest list of the limits, including one bug in unsubscribing during a notification",
        Body = """"
            A health bar that reads `player.Health` in `Update()` does the same work every frame to notice a change that happens twice a minute. Plain C# events fix that and bring two new problems: a destroyed listener that forgot to unsubscribe, and callbacks that arrive on whichever thread raised them.

            I wrote a small package for this, [Observable Properties for Unity](https://github.com/ShoaibRiaz007/Observable-Properties-System-for-Unity). Using it looks like this:

            ```csharp
            public class PlayerController : MonoBehaviour
            {
                public ObservableInt Health = new(100);
            }

            public class PlayerUI : MonoBehaviour
            {
                [SerializeField] private PlayerController player;

                private void Start() => player.Health.Subscribe(this, OnHealthChanged);
                private void OnDestroy() => player.Health.Unsubscribe(this);

                private void OnHealthChanged(int health) { /* update the bar */ }
            }
            ```

            The interesting part is what happens between setting the value and that callback.

            ## One notification per frame

            Setting a value stores it under a lock, then marks the property as queued:

            ```csharp
            internal bool TryMarkEnqueued() => Interlocked.Exchange(ref _isEnqueued, 1) == 0;
            ```

            Only the caller that flips the flag from 0 to 1 adds the property to the queue. If ten changes happen before the queue is drained, nine of them just update the value. In `LateUpdate` a central dispatcher drains the queue on the main thread and each subscriber is called once, with the latest value.

            The order at the other end matters. The dispatcher clears the flag before it reads the value. If it were the other way round, a change landing between the two steps would be stored but never announced.

            ## Where the allocations went

            Three things in the obvious version create garbage on every update:

            - **The delegate.** Passing `DispatchNotifications` as an `Action` allocates a new delegate each time. The property creates one in its constructor and reuses it.
            - **The queue.** A growing collection reallocates. The dispatcher uses two fixed arrays of 16,384 slots as ring buffers. The size is a power of two, so wrapping is a bit mask.
            - **The subscriber list.** Subscribers live in a plain array walked by index, so there is no enumerator.

            Subscribing can still allocate, when that array grows. And your callback can allocate as much as it likes: `text.text = $"HP {health}"` builds a string every time. The package includes a stress test scene so you can check with the Profiler in your own project.

            ## Destroyed listeners

            Unity overloads `==` so that a destroyed object compares equal to `null`, while the C# reference is still there. The dispatcher checks for exactly that case and removes the subscriber instead of calling it. Unsubscribing in `OnDestroy` is still the better habit. This is a safety net.

            ## What I would fix next

            Reading the code again for this article, I found things I want to change:

            - **Unsubscribing during a notification can skip a neighbour.** Removing an entry shifts the later ones down while the loop is still moving up, so the next subscriber misses that one notification. It needs a deferred removal or a snapshot.
            - **The queue does not check for overflow.** More than 16,384 properties waiting at once would overwrite older entries.
            - **Reading and then writing is not one step.** In `Health.Value -= 15` the read and the write are each safe, but another thread can write in between. A compare-and-update method would fix that. Until then, keep read-modify-write on one thread.

            ## Installing it

            The package sits in a subfolder of the repository, so the Package Manager needs the path as well:

            ```
            https://github.com/ShoaibRiaz007/Observable-Properties-System-for-Unity.git?path=/ObservablePropertiesPackage
            ```

            It is MIT licensed. If you only need events on the main thread and a handful of subscribers, a plain C# event is simpler and good enough. This earns its place when values change often, or change on other threads.
            """",
    };

    public static Article SubclassDropdown => new()
    {
        Slug = "unity-serializereference-subclass-dropdown",
        Title = "Adding the Missing Subclass Dropdown to Unity's [SerializeReference]",
        Summary = "Unity can serialize a field typed as an interface, but its inspector has no way to choose the concrete class. A small attribute and property drawer add one, and there are a few traps to know about.",
        Category = "Unity",
        TechStack = "Unity, C#, Editor scripting, UI Toolkit",
        PublishedDate = new DateOnly(2026, 12, 26),
        TargetKeyword = "Unity SerializeReference dropdown",
        Highlights = "One attribute turns an interface field into a searchable type picker\nThe drawer is a single file built on PropertyDrawer and SearchWindow\nType scans are cached so the inspector stays quick\nKnown limits: other assemblies, lists and parameterless constructors",
        Body = """"
            Say a chest can hold different kinds of reward. In code that is an interface:

            ```csharp
            public interface IRandom { object GetRandom(); }

            [System.Serializable]
            public class RandomInt : IRandom
            {
                [SerializeField] private int from, to;
                public object GetRandom() => UnityEngine.Random.Range(from, to);
            }
            ```

            `[SerializeReference]` lets Unity store an `IRandom` field and remember which class is inside it. What the inspector does not give you is a way to pick that class. The field shows up empty, and you end up writing a custom editor for each type.

            I got tired of that and wrote [one attribute](https://github.com/ShoaibRiaz007/Unity-Editor-Subclass-Selecto) to cover every case:

            ```csharp
            [SerializeReference, IsSubClass] private IRandom _chestReward;
            ```

            The field gets a small button that opens a searchable list of every class that fits. Choose one, and its own fields appear below, ready to fill in.

            ## How the drawer works

            A `PropertyDrawer` for the attribute does three things.

            First, it finds the candidates: every concrete class in the base type's assembly that can be assigned to the field.

            ```csharp
            subclasses = Assembly.GetAssembly(baseType)
                .GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && baseType.IsAssignableFrom(t))
                .ToList();
            typeCache[baseType] = subclasses;
            ```

            Scanning an assembly is slow enough to notice, so the result is kept in a dictionary by base type. Compiling scripts reloads the domain and clears it, which is exactly when it needs to be rebuilt.

            Second, it shows them in Unity's `SearchWindow`, the same popup used by the graph tools, so typing to filter comes for free.

            Third, it assigns the choice through the serialized property:

            ```csharp
            property.serializedObject.Update();
            property.managedReferenceValue = Activator.CreateInstance(selectedType);
            property.serializedObject.ApplyModifiedProperties();
            ```

            Going through `SerializedProperty`, rather than setting the field directly, means Unity records the change for undo and marks the scene as modified.

            ## The traps

            If you use it, or write your own, these are worth knowing:

            - **Only one assembly is searched.** If the interface is in one assembly definition and the classes in another, they won't be listed. `TypeCache.GetTypesDerivedFrom` searches all of them and is the change I would make first.
            - **Lists need extra work.** For a `List<IRandom>`, the drawer sees the list type rather than the element type, and finds nothing. The element type has to be unwrapped.
            - **Classes need a parameterless constructor**, because `Activator.CreateInstance` calls it.
            - **Choosing a type replaces the value.** The old instance and its settings go. Undo brings them back.
            - **Renaming a class breaks saved references**, since Unity stores the type name. Add `[MovedFrom]` when you rename one.

            ## When it is worth it

            This suits small pieces of behaviour that designers combine: rewards, conditions, effects, steps in an ability. When the same configuration is shared by many objects, a `ScriptableObject` asset is usually the better choice, because it lives in one place and can be referenced from anywhere.
            """",
    };

    public static Article FreeHosting => new()
    {
        Slug = "aspnet-core-free-hosting-render-neon",
        Title = "Running This .NET 10 Site on Free Hosting Without Slow First Visits",
        Summary = "This portfolio runs on free tiers of Render, Neon and Cloudinary. The work was in avoiding cold starts, keeping the database idle, and losing nothing when the server is replaced.",
        Category = "Backend & DevOps",
        TechStack = "ASP.NET Core, .NET 10, PostgreSQL, Docker, GitHub Actions, Render, Neon",
        PublishedDate = new DateOnly(2026, 12, 26),
        TargetKeyword = "ASP.NET Core free hosting Render Neon",
        Highlights = "A long-running scheduled job works around late GitHub schedules\nThe health check never touches the database\nPages are cached and evicted by tag when the admin saves\nMigrations run under a Postgres advisory lock",
        Body = """"
            This site is an ASP.NET Core application with an admin panel, a PostgreSQL database and a 3D page. It runs on free plans: Render for the app, Neon for the database, Cloudinary for images.

            Free plans are fine for a portfolio as long as you design for their limits. These are the ones that mattered.

            ## Limit 1: the app goes to sleep

            After 15 idle minutes Render stops a free instance, and the next visitor waits while it starts. On a portfolio, that visitor may be the one who matters.

            The usual answer is a scheduled ping. I put one in GitHub Actions and found the catch: scheduled workflows start late, sometimes by hours on a quiet repository. A ping every ten minutes is no use when it doesn't run every ten minutes.

            So the job doesn't depend on the schedule being punctual. Each run stays alive for almost six hours, just under the job limit, and does its own waiting:

            ```bash
            end=$((SECONDS + 5 * 3600 + 45 * 60))
            while :; do
              curl --fail --silent --max-time 90 --retry 3 "$SITE_URL/health" > /dev/null
              [ "$SECONDS" -ge "$end" ] && break
              sleep 600
            done
            ```

            The schedule still fires every half hour, but a concurrency group makes a new run wait until the current one ends:

            ```yaml
            concurrency:
              group: keep-alive
              cancel-in-progress: false
            ```

            Now one late start anywhere in a six-hour window is enough to keep the chain going. The job runs in a public repository, where standard runners are free.

            ## Limit 2: the database is metered

            Neon suspends an idle database and counts the time it is awake. A keep-alive that queries the database would use up the allowance to serve nobody.

            So `/health` returns a fixed string and touches nothing:

            ```csharp
            app.MapGet("/health", () => Results.Text("ok"));
            ```

            It answers "is the web server up", which is all the host and the ping need to know.

            For real visits, public pages are cached for ten minutes with ASP.NET Core's output cache, all under one tag. When I save something in the admin, that tag is evicted, so an edit shows immediately and most page views never reach the database.

            ## Limit 3: the disk is temporary

            A free instance has no persistent disk. Anything written to it is gone after the next deploy. Uploads therefore go to Cloudinary, behind an `IFileStorage` interface with a local-disk version for development.

            That fallback deserves care. If the production settings are missing, uploads appear to work and then disappear later. An app like this should complain loudly at startup instead.

            ## Starting safely

            The app applies its own migrations at startup. That is convenient with one instance and risky during a deploy, when the old and new versions overlap and two copies could migrate at once.

            A Postgres advisory lock solves it in one line of SQL:

            ```sql
            SELECT pg_advisory_lock(@key)
            ```

            The second instance waits until the first has finished. The lock belongs to the connection, so a crash releases it.

            ## What it costs

            Money: nothing beyond the domain. Attention: a little. GitHub pauses schedules after 60 days without repository activity, and free plans change.

            For a client's product I would pay for an always-on instance and delete the keep-alive workflow. For a personal site, these limits pushed me toward caching, a cheap health check and storage outside the server, which are good habits on any plan.

            ## Build your own

            The whole site is open source under the MIT license: [ShoaibRiaz007/shoaibriaz.com on GitHub](https://github.com/ShoaibRiaz007/shoaibriaz.com). You can fork it and run your own copy on the same free plans:

            1. Fork the repository, and create a free PostgreSQL database at Neon.
            2. Create a web service on Render from your fork. The repository has the `Dockerfile` and `render.yaml` it needs.
            3. Set `DATABASE_URL` and `Admin__Password` in Render. The app creates its tables on the first start.
            4. Add the three Cloudinary settings if you want uploads to survive a deploy.
            5. In your fork, set the repository variable `SITE_URL` to your own address and enable the **Keep alive** workflow under Actions.

            A new database starts with my profile, projects and articles, so you can see how everything fits together. Replace them with your own in the admin before you share the link. The [README](https://github.com/ShoaibRiaz007/shoaibriaz.com#readme) covers running it locally and every setting.
            """",
    };

    /// <summary>Seeded hidden: it describes how the owner's team works, so the owner reviews it first.</summary>
    public static Article AgentWorkflow => new()
    {
        Slug = "leading-a-team-with-ai-coding-agents",
        Title = "Leading a Team That Works With AI Coding Agents: Prove the Cause First",
        Summary = "What changed when AI agents became part of how my team fixes bugs: shared written conventions, a root cause proven before any code changes, and the smallest fix that addresses it.",
        Category = "Engineering Leadership",
        TechStack = "C#, .NET, Claude",
        PublishedDate = new DateOnly(2026, 12, 26),
        TargetKeyword = "AI coding agents team workflow",
        IsPublished = false,
        Highlights = "One set of written conventions for engineers and agents\nNo code changes until the root cause is proven\nA confidence gate that stops weak investigations early\nThe smallest fix that addresses the proven cause",
        Body = """"
            I lead an engineering team that works with AI coding agents every day. The agents are fast. That is useful, and it is also the risk: a fast wrong fix costs more than a slow right one, because someone has to notice it, understand it and undo it.

            Most of what I changed was not about prompts. It was about process.

            ## Write the conventions down once

            Teams carry a lot of unwritten knowledge: which layer may call which, where shared code belongs, what a good test looks like here. People pick it up over months. An agent starts from nothing each time.

            We moved ours into shared `CLAUDE.md` files in the repository. Engineers and agents read the same text, so there is one source of truth instead of a wiki for people and a prompt for machines. When a review comment comes up a second time, it is a sign that a line is missing from the file.

            ## Separate finding from fixing

            Given a bug report and access to the code, an agent will usually produce a change. Often it is plausible. Plausible is the problem.

            So we split the work in two. The first step only investigates and may not edit anything. Its result is a short brief:

            - What triggers the bug, with the exact place in the code that proves it.
            - What is known, what is assumed and what is still unknown, listed separately.
            - How confident the investigation is, and why.

            The second step implements, and works from that brief.

            ## Let the process say no

            If confidence is low, the work stops there and goes back for more investigation or to a person. This gate matters more than any other rule. Without a permitted way to say "I don't know yet", you get a guess written in a confident tone, from people as well as from agents.

            ## Keep the fix small

            The fix addresses the proven cause and nothing else. Tidying nearby code goes in its own change. Small changes are easier to review, and review is where the time goes once writing code is quick.

            ## Measure what you can't review by reading

            Some of our features generate output with a language model, and no reviewer can judge that from a diff. For those we built evaluation harnesses that score the output against known cases and hold back a release if quality drops.

            ## What stays with people

            Priorities, architecture boundaries and the decision to ship. An agent can prepare all three. Someone still has to own them, and on my team that is written down too.
            """",
    };
}
