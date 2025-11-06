using System.Text.RegularExpressions;

public static class SceneAnalyzer
{
    public static void ProcessScenes(string projectPath, string outputPath)
    {
        foreach (var scene in Directory.GetFiles(projectPath, "*.unity", SearchOption.AllDirectories))
        {
            DumpSceneHierarchy(scene, outputPath);
        }
    }

    private static void DumpSceneHierarchy(string scenePath, string outputPath)
    {
        string[] lines = File.ReadAllLines(scenePath);

        var gameObjects = new Dictionary<long, string>();          // GameObjectID -> Name
        var transformToGameObject = new Dictionary<long, long>();  // TransformID -> GameObjectID
        var parents = new Dictionary<long, long>();                // TransformID -> Parent TransformID
        var children = new Dictionary<long, List<long>>();         // TransformID -> Child TransformIDs

        long currentID = 0;
        bool isGameObject = false;
        bool isTransform = false;
        bool readingComponents = false;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();

            // Block header: --- !u!1 &12345
            var matchHeader = Regex.Match(line, @"--- !u!(\d+) &(\d+)");
            if (matchHeader.Success)
            {
                int type = int.Parse(matchHeader.Groups[1].Value);
                currentID = long.Parse(matchHeader.Groups[2].Value);
                isGameObject = type == 1;
                isTransform = type == 4;
                readingComponents = false;
                continue;
            }

            if (isGameObject)
            {
                if (line.StartsWith("m_Name:"))
                {
                    string name = line.Substring("m_Name:".Length).Trim();
                    gameObjects[currentID] = name;
                }

                if (line.StartsWith("m_Component:"))
                {
                    readingComponents = true;
                    continue;
                }

                if (readingComponents)
                {
                    if (line.StartsWith("- component:"))
                    {
                        var m = Regex.Match(line, @"fileID:\s*(\d+)");
                        if (m.Success)
                        {
                            long transformID = long.Parse(m.Groups[1].Value);
                            // Map TransformID -> GameObjectID
                            transformToGameObject[transformID] = currentID;
                        }
                    }
                    else
                    {
                        readingComponents = false; // End of component list
                    }
                }
            }

            if (isTransform)
            {
                // Transform parent
                if (line.StartsWith("m_Father:"))
                {
                    long parentID = long.Parse(ExtractID(line));
                    parents[currentID] = parentID;
                }

                // Transform children
                if (line.StartsWith("- {fileID:"))
                {
                    long childID = long.Parse(ExtractID(line));
                    if (!children.ContainsKey(currentID))
                        children[currentID] = new List<long>();
                    children[currentID].Add(childID);
                }
            }
        }

        // Build hierarchy and print
        string outputFile = Path.Combine(outputPath, Path.GetFileName(scenePath) + ".dump");
        using var writer = new StreamWriter(outputFile);

        var rootTransforms = new List<long>();

        // Build root transform list in scene file order
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            var matchHeader = Regex.Match(line, @"--- !u!(\d+) &(\d+)");
            if (!matchHeader.Success) continue;

            int type = int.Parse(matchHeader.Groups[1].Value);
            long currId = long.Parse(matchHeader.Groups[2].Value);

            if (type == 4) // Transform
            {
                if (!parents.TryGetValue(currId, out var parentID) || parentID == 0)
                {
                    rootTransforms.Add(currId);
                }
            }
        }

        // Print roots in order
        var printed = new HashSet<long>();
        foreach (var rootID in rootTransforms)
        {
            PrintObject(writer, rootID, 0, gameObjects, children, transformToGameObject, printed);
        }
    }

    private static void PrintObject(StreamWriter w, long transformID, int indent,
        Dictionary<long, string> gameObjects,
        Dictionary<long, List<long>> children,
        Dictionary<long, long> transformToGameObject,
        HashSet<long> printed)
    {
        if (!transformToGameObject.TryGetValue(transformID, out var gameObjectID))
            return;

        if (!printed.Add(gameObjectID))
            return; // Already printed

        string indentStr = string.Concat(Enumerable.Repeat("--", indent));
        w.WriteLine($"{indentStr}{gameObjects[gameObjectID]}");
        Console.WriteLine($"{indentStr}{gameObjects[gameObjectID]}");

        if (children.TryGetValue(transformID, out var kids))
        {
            foreach (var child in kids)
            {
                PrintObject(w, child, indent + 1, gameObjects, children, transformToGameObject, printed);
            }
        }
    }

    private static string ExtractID(string line)
    {
        var m = Regex.Match(line, @"fileID:\s*(\d+)");
        return m.Groups[1].Value;
    }
}
