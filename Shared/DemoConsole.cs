using System.Text;

namespace Shared
{
    public static class DemoConsole
    {
        static DemoConsole() => Console.OutputEncoding = Encoding.UTF8;

        public static void Title(string title)
        {
            var line = new string('═', title.Length + 4);
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"\n╔{line}╗");
            Console.WriteLine($"║  {title}  ║");
            Console.WriteLine($"╚{line}╝\n");
            Console.ResetColor();
        }

        public static void Section(string title)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"▶ {title}");
            Console.WriteLine(new string('─', 40));
            Console.ResetColor();
        }

        public static void Info(string label, object? value) =>
            Console.WriteLine($"  {label,-16}: {value}");

        public static void Step(string verb, string message)
        {
            WriteInline("  ⚙  ", ConsoleColor.Cyan);
            WriteInline(verb, ConsoleColor.White);
            Console.WriteLine($" {message}");
        }

        public static void Success(string message) => Write($"  ✔  {message}", ConsoleColor.Green);
        public static void Failure(string message) => Write($"  ✘  {message}", ConsoleColor.Red);
        public static void Note(string message) => Write($"  ℹ  {message}", ConsoleColor.DarkGray);

        public static void Table(string[] headers, IEnumerable<string[]> rows)
        {
            var data = rows.ToList();
            var widths = headers
                .Select((h, i) => Math.Max(h.Length, data.Select(r => r[i].Length).DefaultIfEmpty(0).Max()) + 2)
                .ToArray();

            Console.WriteLine("  " + string.Concat(headers.Select((h, i) => h.PadRight(widths[i]))));
            Console.WriteLine("  " + new string('-', widths.Sum()));

            foreach (var row in data)
                Console.WriteLine("  " + string.Concat(row.Select((c, i) => c.PadRight(widths[i]))));

            Console.WriteLine();
        }

        public static string Mask(string value, int keep = 3) =>
            value.Length <= keep * 2 ? new string('*', value.Length)
                                     : $"{value[..keep]}{new string('*', 5)}{value[^keep..]}";

        private static void Write(string text, ConsoleColor color)
        {
            Console.ForegroundColor = color;
            Console.WriteLine(text);
            Console.ResetColor();
        }

        private static void WriteInline(string text, ConsoleColor color)
        {
            Console.ForegroundColor = color;
            Console.Write(text);
            Console.ResetColor();
        }

        public static void WaitForExit()
        {
            Console.WriteLine("\nPress Enter to exit...");
            Console.ReadLine();
        }
    }
}
