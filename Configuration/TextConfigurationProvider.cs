using Microsoft.Extensions.Configuration;

namespace CampusHub.ConfigCenter.Configuration;

public class TextConfigurationProvider : ConfigurationProvider
{
    private readonly string _path;

    public TextConfigurationProvider(string path)
    {
        _path = path;
    }

    public override void Load()
    {
        var fullPath = Path.IsPathRooted(_path)
            ? _path
            : Path.Combine(AppContext.BaseDirectory, _path);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Configuration file not found: {fullPath}");
        }

        var rawLines = File.ReadAllLines(fullPath);

        var lines = rawLines
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Where(line => !line.StartsWith("#"))
            .ToList();

        if (lines.Count % 2 != 0)
        {
            throw new FormatException("customsettings.txt must contain an even number of non-empty lines: key on one line, value on the next line.");
        }

        var data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < lines.Count; i += 2)
        {
            var key = lines[i];
            var value = lines[i + 1];
            data[key] = value;
        }

        Data = data;
    }
}