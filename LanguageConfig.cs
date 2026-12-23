using System.Text.Json;

namespace Veneer;

public static class LanguageConfig
{
    public record Config(string[] imports, string[] libraries);

    public enum Keys
    {
        C, Cplusplus, Csharp,
        Java,
        Javascript, Typescript,
        Go, Python,
        Rust,
        Veneer
    }

    public static Keys StringToKey(string s)
    {
        switch (s.ToUpper().Trim().Replace("\"", ""))
        {
            case "C":
                return Keys.C;
            case "CPLUSPLUS":
            case "C++":
            case "CPP":
                return Keys.Cplusplus;
            case "CSHARP":
            case "C#":
                return Keys.Csharp;
            case "JAVA":
                return Keys.Java;
            case "JAVASCRIPT":
                return Keys.Javascript;
            case "TYPESCRIPT":
                return Keys.Typescript;
            case "GO":
            case "GOLANG":
                return Keys.Go;
            case "PYTHON":
                return Keys.Python;
            case "RUST":
                return Keys.Rust;
            default:
                return Keys.Veneer;
        }        
    }

    private static Dictionary<string, Config> GetRawConfig(string? path)
    {
        Dictionary<string, Config> configs = new(
            (File.Exists(path) 
                ? JsonSerializer.Deserialize<Dictionary<string, Config>>(File.ReadAllText(path)) 
                : null) ?? new Dictionary<string, Config>(), 
            StringComparer.OrdinalIgnoreCase);
        return configs;
    }

    public static Dictionary<Keys, Config>? DeserializeConfig(string? path)
    {
        var rawConfig = GetRawConfig(path);
        Dictionary<Keys, Config> configs = new();
        
        foreach (string key in rawConfig.Keys)
        {
            Keys parsedKey = StringToKey(key);
            if (configs.TryGetValue(parsedKey, out Config? config))
            {
                configs[parsedKey] = new Config(
                    libraries: config.libraries.Concat(rawConfig[key].libraries).ToArray(), 
                    imports: config.imports.Concat(rawConfig[key].imports).ToArray());
            }
            else
            {
                configs[parsedKey] = rawConfig[key];
            }
        }

        return configs;
    }
}