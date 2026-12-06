using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Management.Automation;
using System.Management.Automation.Language;
using System.Management.Automation.Runspaces;

public static class OffscreenHost
{
    public static int Main(string[] args)
    {
        string shellDirectory = @"C:\Program Files\PowerShell\7";
        Environment.SetEnvironmentVariable("PSModulePath", Path.Combine(shellDirectory, "Modules"));
        Environment.SetEnvironmentVariable("PSModuleAnalysisCachePath", Path.Combine(AppContext.BaseDirectory, "module-analysis-" + Guid.NewGuid().ToString("N")));
        AssemblyLoadContext.Default.Resolving += (context, name) => {
            string candidate = Path.Combine(shellDirectory, name.Name + ".dll");
            return File.Exists(candidate) ? context.LoadFromAssemblyPath(candidate) : null;
        };
        return Run(args);
    }

    private static int Run(string[] args)
    {
        string directory = args[0];
        int errors = 0;
        foreach (string file in Directory.GetFiles(directory).Where(file => file.EndsWith(".ps1") || file.EndsWith(".psm1")))
        {
            Token[] tokens;
            ParseError[] parseErrors;
            Parser.ParseFile(file, out tokens, out parseErrors);
            Console.WriteLine("Syntax " + Path.GetFileName(file) + " errors=" + parseErrors.Length);
            foreach (ParseError error in parseErrors) Console.WriteLine(error.ToString());
            errors += parseErrors.Length;
        }
        if (errors != 0 || args.Length < 2 || args[1] != "--run-injected-tests") return errors == 0 ? 0 : 1;
        AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "Deployment.Native.dll"));
        Console.WriteLine("Opening isolated offscreen runspace.");
        using (Runspace runspace = RunspaceFactory.CreateRunspace(InitialSessionState.CreateDefault2()))
        {
            Console.WriteLine("Runspace constructed.");
            runspace.Open();
            Console.WriteLine("Runspace opened.");
            using (PowerShell shell = PowerShell.Create())
            {
                shell.Runspace = runspace;
                shell.AddCommand(Path.Combine(directory, "Test-DeploymentGuards.ps1"));
                foreach (PSObject result in shell.Invoke()) Console.WriteLine(result);
                foreach (ErrorRecord error in shell.Streams.Error) Console.Error.WriteLine(error.ToString());
                return shell.HadErrors ? 1 : 0;
            }
        }
    }
}
