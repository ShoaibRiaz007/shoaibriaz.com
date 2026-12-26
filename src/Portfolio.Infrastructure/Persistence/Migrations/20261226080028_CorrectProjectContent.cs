using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Corrects project text and covers in databases that already hold them. Each text change replaces one exact
    /// phrase of the original seed, so anything reworded in the admin is left as it is.
    /// </summary>
    public partial class CorrectProjectContent : Migration
    {
        private static readonly (string Slug, string Column, string Old, string New)[] Phrases =
        [
            ("fruit-ninja-adventure-ai-level-pipeline", "Summary",
                "reduced level production turnaround from 15 days to 1–5 days through procedural curve balancing and designer tools in C#.",
                "cut level production from 5–15 days to 1–5, combining the Claude API, procedural curve balancing and designer tools in C#."),
            ("fruit-ninja-adventure-ai-level-pipeline", "Solution",
                "Developed custom Unity Editor tooling in C# with",
                "Used the Claude API to draft level data from a designer's goals, constrained to a fixed JSON schema.\nDeveloped custom Unity Editor tooling in C# with"),
            ("fruit-ninja-adventure-ai-level-pipeline", "TechStack",
                "Unity, C#, Editor Scripting,",
                "Unity, C#, Claude API, Editor Scripting,"),
            ("desktop-launcher-ipc-platform", "Challenge",
                "required sub-millisecond, secure inter-process communication",
                "required fast, secure inter-process communication"),
            ("desktop-launcher-ipc-platform", "Outcome",
                "Eliminated Office application freezes and memory bloat by offloading",
                "Keeps slow work out of the Office process by moving"),
            ("desktop-launcher-ipc-platform", "Outcome",
                "licensing and lifecycle coordination to an isolated desktop launcher process.",
                "licensing and lifecycle coordination into a separate launcher process."),
            ("desktop-launcher-ipc-platform", "Outcome",
                "Delivered zero-latency IPC messaging with 100% crash recovery and seamless background auto-updating across thousands of enterprise users.",
                "Add-ins reconnect to the launcher after a crash or restart, and updates install in the background."),
            ("observable-properties-system-for-unity", "Outcome",
                "Open-sourced on GitHub with comprehensive test coverage.",
                "Open-sourced on GitHub under the MIT license, with a stress-test sample for the Unity Profiler."),
            ("observable-properties-system-for-unity", "Solution",
                "Developed custom Unity Editor PropertyDrawers for real-time value inspection and live debugging in the inspector.",
                "Added ready-made serializable types for common primitives and Unity structs, so values show in the inspector."),
            ("observable-properties-system-for-unity", "Highlights",
                "Custom Unity Inspector drawers for live runtime inspection and state debugging",
                "Serializable types for common primitives and Unity structs"),
            ("observable-properties-system-for-unity", "TechStack",
                "Memory Optimization, Custom Inspectors",
                "Memory Optimization"),
            ("unity-editor-subclass-selector", "Solution",
                "Created a searchable, categorized dropdown popup allowing developers to instantiate instances with default or cloned state.",
                "Created a searchable dropdown that creates an instance of the chosen class."),
        ];

        // Files written to the host's temporary disk before uploads went to Cloudinary. They are gone.
        private static readonly string[] LostCovers =
        [
            "/uploads/2c817990397642bcafb7ed372c0beac7.jpg", "/uploads/0b8e6851c0ea4a0ba6935fcdaf4a66d5.jpg",
            "/uploads/ad023a9505d54df095357e553320e64b.jpg", "/uploads/9f28566051f44e0da181a109516cedb9.jpg",
            "/uploads/50f6d51b4c574c0084d0eaa5cf49c7b3.jpg", "/uploads/2de4e0b34232441195405f9849586bf9.jpg",
        ];

        private static string Sql(string value) => "'" + value.Replace("'", "''") + "'";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var (slug, column, old, @new) in Phrases)
                migrationBuilder.Sql($"""UPDATE "Projects" SET "{column}" = replace("{column}", {Sql(old)}, {Sql(@new)}) WHERE "Slug" = {Sql(slug)};""");

            // The gallery rows go too: they show as broken images, and uploading the same file again would match the old
            // row and bring the dead address back.
            foreach (var url in LostCovers)
            {
                migrationBuilder.Sql($"""UPDATE "Projects" SET "ImageUrl" = '' WHERE "ImageUrl" = {Sql(url)};""");
                migrationBuilder.Sql($"""DELETE FROM "ProjectMedia" WHERE "Url" = {Sql(url)};""");
            }

            // The launcher showed the diagram project's cover. Its own generated art tells the two apart.
            migrationBuilder.Sql("""
                UPDATE "Projects" SET "ImageUrl" = ''
                WHERE "Slug" = 'desktop-launcher-ipc-platform' AND "ImageUrl" <> ''
                  AND "ImageUrl" = (SELECT "ImageUrl" FROM "Projects" WHERE "Slug" = 'ai-diagram-generation-powerpoint');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content corrections aren't undone.
        }
    }
}
