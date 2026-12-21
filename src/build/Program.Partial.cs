using System.IO;
using System.Linq;
using System.Threading.Tasks;
using static Bullseye.Targets;
using static SimpleExec.Command;

namespace build
{
    partial class Program
    {
        /// <summary>When set, build targets this project instead of the default (.). Used by IdentityServer4 to skip test projects.</summary>
        protected static string BuildTarget { get; set; }

        private const string packOutput = "./artifacts";
        private const string packOutputCopy = "../../nuget";

        private static class Targets
        {
            public const string CleanBuildOutput = "clean-build-output";
            public const string CleanPackOutput = "clean-pack-output";
            public const string Build = "build";
            public const string Test = "test";
            public const string Pack = "pack";
            public const string CopyPackOutput = "copy-pack-output";
        }

        static async Task Main(string[] args)
        {
            Target(Targets.CleanBuildOutput, () =>
            {
                //Run("dotnet", "clean -c Release -v m --nologo", echoPrefix: Prefix);
            });

            Target(Targets.Build, [Targets.CleanBuildOutput], () =>
            {
                var buildArg = string.IsNullOrEmpty(BuildTarget) ? "" : BuildTarget + " ";
                Run("dotnet", $"build {buildArg}-c Release --nologo", echoPrefix: Prefix);
            });

            Target(Targets.Test, [Targets.Build], () =>
            {
                Run("dotnet", $"test -c Release --no-build", echoPrefix: Prefix);
            });

            Target(Targets.CleanPackOutput, () =>
            {
                if (Directory.Exists(packOutput))
                {
                    Directory.Delete(packOutput, true);
                }
            });

            Target(Targets.Pack, [Targets.Build, Targets.CleanPackOutput], () =>
            {
                var project = Directory.GetFiles("./src", "*.csproj", SearchOption.TopDirectoryOnly).OrderBy(_ => _).First();

                Run("dotnet", $"pack {project} -c Release -o \"{Directory.CreateDirectory(packOutput).FullName}\" --no-build --nologo", echoPrefix: Prefix);
            });

            Target(Targets.CopyPackOutput, [Targets.Pack], () =>
            {
                Directory.CreateDirectory(packOutputCopy);

                foreach (var file in Directory.GetFiles(packOutput))
                {
                    File.Copy(file, Path.Combine(packOutputCopy, Path.GetFileName(file)), true);
                }
            });

            Target("quick", [Targets.CopyPackOutput]);

            Target("default", [Targets.Test, Targets.CopyPackOutput]);

            await RunTargetsAndExitAsync(args, ex => ex is SimpleExec.ExitCodeException, () => Prefix);
        }
    }
}
