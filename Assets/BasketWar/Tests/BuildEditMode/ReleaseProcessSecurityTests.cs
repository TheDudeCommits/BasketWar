using System;
using System.IO;
using System.Linq;
using BasketWar.Build.Editor;
using NUnit.Framework;

namespace BasketWar.Tests.Build.EditMode
{
    public sealed class ReleaseProcessSecurityTests
    {
        [Test]
        public void CreateProcessStartInfo_PreservesArgumentsWithoutShellParsing()
        {
            string workingDirectory = Path.GetTempPath();
            string pathWithShellSyntax =
                Path.Combine(workingDirectory, "BasketWar artifact; $(not-a-command).app");

            var startInfo = BasketWarReleasePipeline.CreateProcessStartInfo(
                BasketWarReleasePipeline.ProcessTool.File,
                new[] { "-b", pathWithShellSyntax },
                workingDirectory);

            Assert.That(startInfo.FileName, Is.EqualTo("/usr/bin/file"));
            Assert.That(startInfo.UseShellExecute, Is.False);
            Assert.That(startInfo.Arguments, Is.Empty);
            CollectionAssert.AreEqual(
                new[] { "-b", pathWithShellSyntax },
                startInfo.ArgumentList.ToArray());
        }

        [Test]
        public void CreateProcessStartInfo_RejectsControlCharacters()
        {
            string maliciousPath =
                Path.Combine(Path.GetTempPath(), "BasketWar.app") + "\n--help";

            Assert.Throws<ArgumentException>(
                () => BasketWarReleasePipeline.CreateProcessStartInfo(
                    BasketWarReleasePipeline.ProcessTool.File,
                    new[] { "-b", maliciousPath },
                    Path.GetTempPath()));
        }

        [Test]
        public void CreateProcessStartInfo_RejectsControlCharactersInWorkingDirectory()
        {
            string maliciousWorkingDirectory = Path.GetTempPath() + "\n--help";

            Assert.Throws<ArgumentException>(
                () => BasketWarReleasePipeline.CreateProcessStartInfo(
                    BasketWarReleasePipeline.ProcessTool.File,
                    new[] { "-b", Path.Combine(Path.GetTempPath(), "BasketWar.app") },
                    maliciousWorkingDirectory));
        }

        [Test]
        public void CreateProcessStartInfo_RejectsUnexpectedOptions()
        {
            Assert.Throws<ArgumentException>(
                () => BasketWarReleasePipeline.CreateProcessStartInfo(
                    BasketWarReleasePipeline.ProcessTool.File,
                    new[] { "--help", Path.Combine(Path.GetTempPath(), "BasketWar.app") },
                    Path.GetTempPath()));
        }

        [Test]
        public void CreateProcessStartInfo_RejectsRelativePathArguments()
        {
            Assert.Throws<ArgumentException>(
                () => BasketWarReleasePipeline.CreateProcessStartInfo(
                    BasketWarReleasePipeline.ProcessTool.Lipo,
                    new[] { "-archs", "relative/BasketWar" },
                    Path.GetTempPath()));
        }

        [Test]
        public void CreateProcessStartInfo_RejectsUnknownExecutables()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BasketWarReleasePipeline.CreateProcessStartInfo(
                    (BasketWarReleasePipeline.ProcessTool)int.MaxValue,
                    Array.Empty<string>(),
                    Path.GetTempPath()));
        }

        [Test]
        public void CreateProcessStartInfo_AllowsOnlyApprovedDittoPackageShape()
        {
            string root = Path.GetTempPath();
            string appPath = Path.Combine(root, "BasketWar.app");
            string zipPath = Path.Combine(root, "BasketWar.zip");

            var startInfo = BasketWarReleasePipeline.CreateProcessStartInfo(
                BasketWarReleasePipeline.ProcessTool.Ditto,
                new[] { "-c", "-k", "--norsrc", "--keepParent", appPath, zipPath },
                root);

            CollectionAssert.AreEqual(
                new[] { "-c", "-k", "--norsrc", "--keepParent", appPath, zipPath },
                startInfo.ArgumentList.ToArray());
        }

        [Test]
        public void PackageVerificationDirectory_UsesTrustedRootAndCanBeDeleted()
        {
            string verificationRoot =
                BasketWarReleasePipeline.CreatePackageVerificationDirectory();

            try
            {
                Assert.That(
                    verificationRoot,
                    Does.StartWith("/private/tmp/BasketWar-PackageVerify-"));
                Assert.That(Directory.Exists(verificationRoot), Is.True);
            }
            finally
            {
                BasketWarReleasePipeline.DeletePackageVerificationDirectory(
                    verificationRoot);
            }

            Assert.That(Directory.Exists(verificationRoot), Is.False);
        }

        [TestCase("/private/tmp")]
        [TestCase("/private/tmp/BasketWar-PackageVerify-not-a-guid")]
        [TestCase("/private/tmp/BasketWar-PackageVerify-0123456789abcdef0123456789abcdef/child")]
        [TestCase("/tmp/BasketWar-PackageVerify-0123456789abcdef0123456789abcdef")]
        public void DeletePackageVerificationDirectory_RejectsUntrustedPaths(string path)
        {
            Assert.Throws<InvalidOperationException>(
                () => BasketWarReleasePipeline.DeletePackageVerificationDirectory(path));
        }
    }
}
