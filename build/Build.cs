using System;
using System.Linq;
using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using NukeExtensions;
using Serilog;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

class Build : NukeBuild
{
    public static int Main() => IsLocalBuild ?
        Execute<Build>(x => x.CopyPackagesToNuGetCache) :
        Execute<Build>(x => x.CreateNugetPackages);

    [NuGetPackage("CycloneDX", "CycloneDX.dll", Framework = "net10.0")] readonly Tool CycloneDx = null!;

    [Parameter("Configuration to build - Default is 'Release'")]
    readonly Configuration Configuration = Configuration.Release;
    [Parameter]
    readonly AbsolutePath Output = RootDirectory / "artifacts" / "packages";

    readonly AbsolutePath SolutionFile = RootDirectory / "Avalonia.Headless.Integrations.slnx";

    // Base version of the nightly packages. Release versions come from a release/* branch or tag name.
    static readonly Version BaseVersion = new(12, 3, 999);

    // Until 12.3, Avalonia.Headless.XUnit and Avalonia.Headless.NUnit were built in the Avalonia repository,
    // whose nightlies go up to 12.3.999-cibuild01xxxxx-alpha on the same feed.
    // Offset this repository's run number so its nightlies sort above them.
    const int CiBuildNumberOffset = 200000;

    Target OutputParameters => _ => _
        .Executes(() =>
        {
            Log.Information("Configuration: {Configuration}", Configuration);
            Log.Information("Output: {AbsolutePath}", Output);
            Log.Information("Version: {GetVersion}", GetVersion());
        });

    Target Compile => _ => _
        .DependsOn(OutputParameters)
        .Executes(() => DotNetBuild(c => c
            .SetProjectFile(SolutionFile)
            .SetVersion(GetVersion())
            .SetConfiguration(Configuration)
        ));

    Target RunTests => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            // Test projects are Microsoft.Testing.Platform executables, which Nuke's DotNetTest
            // doesn't support yet (https://github.com/nuke-build/nuke/issues/1584).
            foreach (var testProject in (RootDirectory / "tests").GlobFiles("*/*.csproj"))
            {
                DotNetRun(c => c
                    .SetProjectFile(testProject)
                    .SetConfiguration(Configuration)
                    .EnableNoBuild()
                    .EnableNoRestore()
                    .SetProcessAdditionalArguments(
                        "--",
                        "--report-trx",
                        "--results-directory", RootDirectory / "artifacts" / "test-results"));
            }
        });

    Target CreateNugetPackages => _ => _
        .DependsOn(OutputParameters)
        .DependsOn(Compile)
        .DependsOn(RunTests)
        .Executes(() =>
        {
            Output.CreateOrCleanDirectory();

            foreach (var srcProject in (RootDirectory / "src").GlobFiles("*/*.csproj"))
            {
                DotNetPack(c => c
                    .SetProject(srcProject)
                    .SetNoBuild(true)
                    .SetNoRestore(true)
                    .SetContinuousIntegrationBuild(!IsLocalBuild)
                    .SetVersion(GetVersion())
                    .SetConfiguration(Configuration)
                    .SetOutputDirectory(Output)
                );
            }
        });

    // Generates a per-package CycloneDX SBOM and embeds it into each .nupkg,
    // so it must run after packing and before the packages are published.
    Target CreateSbom => _ => _
        .DependsOn(CreateNugetPackages)
        .TriggeredBy(CreateNugetPackages)
        .Executes(() => SbomGenerator.Generate(
            CycloneDx,
            RootDirectory,
            Output,
            RootDirectory / "artifacts" / "sbom"));

    Target CopyPackagesToNuGetCache => _ => _
        .DependsOn(CreateNugetPackages)
        // CreateSbom embeds the SBOM into each .nupkg, so copy to the cache only afterwards.
        .After(CreateSbom)
        .Executes(() => NugetCache.InstallLibraryToNuGetCache(
            Output.GlobFiles("*.nupkg"),
            RootDirectory,
            GetVersion()));

    string GetVersion()
    {
        var runNumber = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
        if (int.TryParse(runNumber, out var run))
            runNumber = (CiBuildNumberOffset + run).ToString();

        return VersionResolver.GetVersion(
                BaseVersion,
                isPackingToLocalCache: RunningTargets.Concat(ScheduledTargets)
                    .Any(t => t.Name == nameof(CopyPackagesToNuGetCache)),
                refName: Environment.GetEnvironmentVariable("GITHUB_REF_NAME"),
                runNumber: runNumber)
            .ToString();
    }
}
