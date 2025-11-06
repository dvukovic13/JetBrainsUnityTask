
class Program
{
    static void Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.WriteLine("Usage: tool.exe <unity_project_path> <output_folder>");
            return;
        }

        string projectPath = args[0];
        string outputPath = args[1];
        Directory.CreateDirectory(outputPath);

        // Dump scene hierarchies
        SceneAnalyzer.ProcessScenes(projectPath, outputPath);

        // Dump unused scripts
        ScriptAnalyzer.FindUnusedScripts(projectPath, outputPath);

        Console.WriteLine("Done!");
    }
}
