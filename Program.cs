using CommandLine;

namespace Veneer;

internal abstract class Program
{
    static void Main(string[] args)
    {
        Parser.Default.ParseArguments<Options>(args)    
            .WithParsed(RunOptions)
            .WithNotParsed(HandleParserError);
    }

    static void RunOptions(Options opts)
    {
        if (Directory.Exists(opts.BuildDirectory))
            Directory.Delete(opts.BuildDirectory, true);
        Directory.CreateDirectory(opts.BuildDirectory ?? throw new InvalidOperationException());

        string[] validExtensions = [".v", ".veneer"];
        string[] files = Directory.GetFiles(opts.SourceDirectory ?? throw new InvalidOperationException())
            .Where(file => validExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
            .ToArray();
        string tempSourceDir = Path.Combine(Path.GetTempPath(), "veneer-code-" + Guid.NewGuid());
        string tempDllBuildDir = Path.Combine(Path.GetTempPath(), "veneer-build-foreign-code-" + Guid.NewGuid());
        Directory.CreateDirectory(tempSourceDir);
        Directory.CreateDirectory(tempDllBuildDir);
        
        Dictionary<LanguageConfig.Keys, LanguageConfig.Config>? configs = LanguageConfig.DeserializeConfig(opts.ConfigFile);
        configs ??= new Dictionary<LanguageConfig.Keys, LanguageConfig.Config>();

        bool implementJavaScript = false;
        bool implementPython = false;
        foreach (string file in files)
        {
            List<Tokens.Token> tokens = Lexer.LexText(File.ReadAllText(file));
            Transpiler transpiler = new Transpiler(tokens, tempDllBuildDir, configs, opts.Verbose);
            string result = transpiler.Transpile();
            string name = Path.GetFileNameWithoutExtension(file);
            File.WriteAllText(Path.Combine(tempSourceDir, $"{name}.cs"), result);
            
            if (transpiler._usedJavaScript)
                implementJavaScript = true;
            if (transpiler._usedPython)
                implementPython = true;
            
            if (opts.Verbose)
                Console.WriteLine($"Transpiler for {name}: {result}");
        }

        (string content, string name)[] VeneerImports()
        {
            string[] imports = configs.TryGetValue(LanguageConfig.Keys.Veneer, out var config) ? config.imports : [];
            List<(string content, string name)> modules = new();

            foreach (string import in imports)
            {
                if (File.Exists(import))
                {
                    modules.Add((File.ReadAllText(import), Path.GetFileNameWithoutExtension(import)));
                    continue;
                }

                try
                {
                    using HttpClient client = new HttpClient();
                    using HttpResponseMessage response = client.GetAsync(import).GetAwaiter().GetResult();
                    response.EnsureSuccessStatusCode();
                    string content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    string name = Path.GetFileNameWithoutExtension(new Uri(import).AbsolutePath);
                    modules.Add((content, name));
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                }
            }
            
            return modules.ToArray();
        }

        foreach ((string content, string name) module in VeneerImports())
        {
            List<Tokens.Token> tokens = Lexer.LexText(module.content);
            Transpiler transpiler = new Transpiler(tokens, tempDllBuildDir, configs, opts.Verbose);
            string result = transpiler.Transpile();
            string name = Path.GetFileNameWithoutExtension(module.name);
            File.WriteAllText(Path.Combine(tempSourceDir, $"{name}.cs"), result);
            
            if (transpiler._usedJavaScript)
                implementJavaScript = true;
            if (transpiler._usedPython)
                implementPython = true;
            
            if (opts.Verbose)
                Console.WriteLine($"Transpiler for {name}: {result}");
        }

        string[] csharpLibraries = configs.TryGetValue(LanguageConfig.Keys.Csharp, out LanguageConfig.Config? config) ? config.libraries : [];
        string? executablePath = Compiler.CompileFolder(
            sourceFolder: tempSourceDir, 
            buildDirectory: Path.GetFullPath(opts.BuildDirectory), 
            dllDirectory: Path.GetFullPath(tempDllBuildDir),
            projectName: opts.ExecutableName,
            runtimeIdentifier: opts.RuntimeIdentifier,
            verbose: opts.Verbose,
            justInTime: opts.JustInTime,
            unsafeContext: opts.Unsafe,
            config: !string.IsNullOrEmpty(opts.ConfigFile) ? Path.GetFullPath(opts.ConfigFile) : null,
            libraries: csharpLibraries,
            implementPython: implementPython,
            implementJavaScript: implementJavaScript);
        
        Directory.Delete(tempSourceDir, true);
        Directory.Delete(tempDllBuildDir, true);
        
        if (opts.Verbose)
            Console.WriteLine($"Executable path: {executablePath}");
    }

    static void HandleParserError(IEnumerable<Error> errs)
    {
        Console.WriteLine("Parser Error");
        foreach (Error err in errs)
        {
            Console.WriteLine(err.Tag);
        }
        Environment.Exit(1);
    }
}