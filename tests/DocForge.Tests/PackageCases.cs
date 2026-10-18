using System.IO.Compression;
namespace DocForge.Tests;
public static class PackageCases
{
 public static void Register()
 {
  Suite.AddAsync("packed tool contains runtime assets and notices and installs outside checkout", ["DOC-026", "DOC-107"], async () => {
   string directory = Path.Combine(Suite.Artifacts, "package-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
   string packages = Path.Combine(directory, "packages"), tools = Path.Combine(directory, "installed tool");
   var pack = await ProcessRunner.Dotnet(Suite.Root, "pack", "src/DocForge.Cli/DocForge.Cli.csproj", "-c", "Release", "--no-build", "--no-restore", "-o", packages);
   Expect.True(pack.ExitCode == 0, pack.Output + pack.Error);
   string package = Directory.GetFiles(packages, "*.nupkg").Single();
   using (var zip = ZipFile.OpenRead(package)) { Expect.True(zip.Entries.Any(e => e.FullName == "THIRD-PARTY-NOTICES.txt")); Expect.True(zip.Entries.Any(e => e.FullName.EndsWith("/Markdig.dll", StringComparison.OrdinalIgnoreCase))); }
   var install = await ProcessRunner.Dotnet(directory, "tool", "install", "--tool-path", tools, "--configfile", Path.Combine(Suite.Root, "tools/development/local-nuget.config"), "--add-source", packages, "DocForge.Cli", "--version", EngineVersion.Value);
   Expect.True(install.ExitCode == 0, install.Output + install.Error);
   string shim = Path.Combine(tools, OperatingSystem.IsWindows() ? "docforge.exe" : "docforge");
   var version = await ProcessRunner.Run(shim, directory, ["--version"]); Expect.Equal(0, version.ExitCode); Expect.Equal(EngineVersion.Value, version.Output.Trim());
   var init = await ProcessRunner.Run(shim, directory, ["init"]); Expect.Equal(0, init.ExitCode);
   var build = await ProcessRunner.Run(shim, directory, ["build", "--strict", "--diagnostics", "json"]); Expect.True(build.ExitCode == 0, build.Output + build.Error); Expect.True(File.Exists(Path.Combine(directory, "_site/index.html")));
   string authored=File.ReadAllText(Path.Combine(directory,"docs/index.md"));
   var remove=await ProcessRunner.Dotnet(directory,"tool","uninstall","--tool-path",tools,"DocForge.Cli");Expect.Equal(0,remove.ExitCode);
   var restore=await ProcessRunner.Dotnet(directory,"tool","install","--tool-path",tools,"--configfile",Path.Combine(Suite.Root,"tools/development/local-nuget.config"),"--add-source",packages,"DocForge.Cli","--version",EngineVersion.Value);Expect.True(restore.ExitCode==0,restore.Output+restore.Error);
   Expect.Equal(authored,File.ReadAllText(Path.Combine(directory,"docs/index.md")));var rebuilt=await ProcessRunner.Run(shim,directory,["build","--strict"]);Expect.Equal(0,rebuilt.ExitCode);
  });
 }
}
