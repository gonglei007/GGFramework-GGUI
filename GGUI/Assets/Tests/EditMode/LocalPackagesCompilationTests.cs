using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace GGUI.Tests.EditMode
{
    public class LocalPackagesCompilationTests
    {
        [Test]
        public void VendoredEditorScriptsAreCompiledOnlyInEditor()
        {
            string[] editorSources = CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Single(assembly => assembly.name == "LocalPackages.Editor")
                .sourceFiles.Select(Normalize).ToArray();
            Assert.That(editorSources, Has.Some.EndsWith("/NGUI/Scripts/Editor/NGUIContextMenu.cs"));
            Assert.That(editorSources, Has.Some.EndsWith("/NGUI/Examples/Scripts/InventorySystem/Editor/InvDatabaseInspector.cs"));
            Assert.That(editorSources, Has.Some.EndsWith("/LoxodonFramework/Editor/Bundles/Build/BundleBuilder.cs"));
            Assert.That(editorSources, Has.Some.Contains("/CodeStage/AdvancedFPSCounter/Scripts/Editor/"));

            var player = CompilationPipeline.GetAssemblies(AssembliesType.Player);
            Assert.That(player.Select(assembly => assembly.name), Does.Contain("LocalPackages"));
            Assert.That(player.Select(assembly => assembly.name), Does.Not.Contain("LocalPackages.Editor"));
            var leakedSources = player.SelectMany(assembly => assembly.sourceFiles).Select(Normalize)
                .Where(path => path.Contains("Assets/LocalPackages/", StringComparison.Ordinal) &&
                               path.Contains("/Editor/", StringComparison.Ordinal));
            Assert.That(leakedSources, Is.Empty);
        }

        private static string Normalize(string path) => path.Replace('\\', '/');
    }
}
