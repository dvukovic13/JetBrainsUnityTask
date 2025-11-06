
public static class ScriptAnalyzer
{
    public static void FindUnusedScripts(string projectPath, string outputPath)
    {
        var scriptGuids = new Dictionary<string, string>(); // scriptPath → guid
        var guidUsed = new HashSet<string>();

        // Load all scripts
        foreach (var script in Directory.GetFiles(projectPath, "*.cs", SearchOption.AllDirectories))
        {
            string meta = script + ".meta";
            if (!File.Exists(meta)) continue;

            string guid = ExtractGuid(meta);
            scriptGuids[script] = guid;
        }

        // Search for GUID usage in all project files
        foreach (var file in Directory.GetFiles(projectPath, "*.*", SearchOption.AllDirectories))
        {
            if (file.EndsWith(".cs") || file.EndsWith(".meta"))
                continue;

            string text = File.ReadAllText(file);

            foreach (var guid in scriptGuids.Values)
            {
                if (text.Contains(guid))
                    guidUsed.Add(guid);
            }
        }

        // Dump unused
        using var writer = new StreamWriter(Path.Combine(outputPath, "UnusedScripts.csv"));

        foreach (var kv in scriptGuids)
        {
            if (!guidUsed.Contains(kv.Value))
                writer.WriteLine($"{Path.GetFileName(kv.Key)};{kv.Key}");
        }
    }

    private static string ExtractGuid(string metaPath)
    {
        foreach (var line in File.ReadLines(metaPath))
        {
            if (line.StartsWith("guid:"))
                return line.Substring(5).Trim();
        }
        return null;
    }
}
