namespace PolyModLauncher.Linux;

public static class SteamConfig
{
    private sealed record Section(int Start, int BodyStart, int BodyEnd);

    private static readonly string[] SteamSectionPath = { "InstallConfigStore", "Software", "Valve", "Steam" };

    public static bool UsesTool(string config, string appId, string toolName)
    {
        Section? mapping = FindSection(config, FindSteamSection(config), "CompatToolMapping");
        if (mapping is null)
            return false;

        Section? game = FindSection(config, mapping, appId);
        if (game is null)
            return false;

        string gameConfig = config.Substring(game.BodyStart, game.BodyEnd - game.BodyStart);
        return gameConfig.Contains($"\"{toolName}\"", StringComparison.Ordinal);
    }

    public static string SetTool(string config, string appId, string toolName)
    {
        string gameConfig =
            $"\n\t\t\t\t\t\"{appId}\"\n" +
            "\t\t\t\t\t{\n" +
            $"\t\t\t\t\t\t\"name\"\t\t\"{toolName}\"\n" +
            "\t\t\t\t\t\t\"config\"\t\t\"\"\n" +
            "\t\t\t\t\t\t\"priority\"\t\t\"250\"\n" +
            "\t\t\t\t\t}";

        Section steam = FindSteamSection(config);
        Section? mapping = FindSection(config, steam, "CompatToolMapping");
        if (mapping is null)
        {
            string newMapping = "\n\t\t\t\t\"CompatToolMapping\"\n\t\t\t\t{" + gameConfig + "\n\t\t\t\t}";
            return config.Insert(steam.BodyStart, newMapping);
        }

        Section? oldGame = FindSection(config, mapping, appId);
        if (oldGame is not null)
            config = config.Remove(oldGame.Start, oldGame.BodyEnd + 1 - oldGame.Start);

        return config.Insert(mapping.BodyStart, gameConfig);
    }

    private static Section FindSteamSection(string config)
    {
        Section section = new(0, 0, config.Length);
        foreach (string name in SteamSectionPath)
        {
            section = FindSection(config, section, name)
                ?? throw new InvalidOperationException("Couldn't read the Steam settings in config.vdf.");
        }

        return section;
    }

    private static Section? FindSection(string text, Section parent, string name)
    {
        string lastText = "";
        int lastTextStart = 0;
        int position = parent.BodyStart;

        while (position < parent.BodyEnd)
        {
            if (text[position] == '"')
            {
                int end = FindClosingQuote(text, position);
                lastText = text.Substring(position + 1, end - position - 1);
                lastTextStart = position;
                position = end;
            }
            else if (text[position] == '{')
            {
                int end = FindClosingBrace(text, position);
                if (string.Equals(lastText, name, StringComparison.OrdinalIgnoreCase))
                    return new Section(lastTextStart, position + 1, end);

                position = end;
            }

            position++;
        }

        return null;
    }

    private static int FindClosingBrace(string text, int start)
    {
        int depth = 0;

        for (int position = start; position < text.Length; position++)
        {
            if (text[position] == '"')
                position = FindClosingQuote(text, position);
            else if (text[position] == '{')
                depth++;
            else if (text[position] == '}')
                depth--;

            if (depth == 0)
                return position;
        }

        throw new InvalidOperationException("Couldn't read the Steam settings in config.vdf.");
    }

    private static int FindClosingQuote(string text, int start)
    {
        for (int position = start + 1; position < text.Length; position++)
        {
            if (text[position] == '\\')
                position++;
            else if (text[position] == '"')
                return position;
        }

        throw new InvalidOperationException("Couldn't read the Steam settings in config.vdf.");
    }
}
