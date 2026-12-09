namespace LabHomework; //кфг для настройки 

public static class Config
{
    public static Dictionary<string, string>? Read(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var result = new Dictionary<string, string>();
        foreach (var line in File.ReadAllLines(path))
        {
            var text = line.Trim();
            if (text == "" || text.StartsWith("#") || !text.Contains('='))
            {
                continue;
            }

            var index = text.IndexOf('=');
            result[text[..index].Trim()] = text[(index + 1)..].Trim();
        }

        return result;
    }
}
