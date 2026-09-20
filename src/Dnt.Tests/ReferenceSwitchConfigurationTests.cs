using Dnt.Commands.Packages.Switcher;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Dnt.Tests
{
    public class ReferenceSwitchConfigurationTests
    {
        [Fact]
        public void Load_FromSaved_IsEquivalent()
        {
            string tempFileName = Path.GetTempFileName();
            try
            {
                ReferenceSwitcherConfiguration initialConfig = new()
                {
                    Path = tempFileName,
                    Solution = "MySolution.slnx",
                    SolutionFolder = "src",
                    Mappings = new Dictionary<string, List<string>>
                    {
                        { "PackageA", new List<string> { "ProjectOne", "ProjectTwo" } },
                        { "PackageB", new List<string> { "ProjectThree" } }
                    },
                    Restore =
                    [
                        new RestoreProjectInformation
                        {
                            Name = "ConsumerOne",
                            Packages =
                            [
                                new SwitchedPackage { PackageName = "PackageA", PackageVersion = "1.0.0" }
                            ]
                        },
                        new RestoreProjectInformation
                        {
                            Name = "ConsumerTwo",
                            Packages =
                            [
                                new SwitchedPackage { PackageName = "PackageA", PackageVersion = "1.0.0" },
                                new SwitchedPackage { PackageName = "PackageB", PackageVersion = "1.0.0" },
                            ]
                        },
                    ],
                    RemoveProjects = true
                };

                initialConfig.Save();

                ReferenceSwitcherConfiguration loadedConfig = ReferenceSwitcherConfiguration.Load(tempFileName, null);
                Assert.Equivalent(initialConfig, loadedConfig);
            }
            finally
            {
                if (File.Exists(tempFileName))
                {
                    File.Delete(tempFileName);
                }
            }
        }
       
        [Fact]
        public void Save_PreservesComments()
        {
            const string existingFileContent = """
                    // This is the config file for DNT. How to use: DNT switch-to-projects / DNT switch-to-packages
                    // Do not remove these comments.

                    {
                      "solution": "MySolution.slnx",
                      "solutionFolder": null,
                      "mappings": {
                        "Package-Projects": [
                          "..\\DNT-Package-Projects\\Project-One\\Project-One.csproj",
                          "..\\DNT-Package-Projects\\Project-Two\\Project-Two.csproj",
                          "..\\DNT-Package-Projects\\Project-Three\\Project-Three.csproj"
                        ]
                      },
                    }

                    // Do not remove this one either
                    """;

            string tempFileName = Path.GetTempFileName();

            try
            {
                File.WriteAllText(tempFileName, existingFileContent);

                ReferenceSwitcherConfiguration loadedConfig = ReferenceSwitcherConfiguration.Load(tempFileName, null);

                // Adding a new mapping to test that the comments are preserved, even when there are changes.
                loadedConfig.Mappings.Add("New-Package", ["..\\DNT-New-Package-Projects\\Project-One.csproj"]);
                loadedConfig.Save();

                string[] existingLines = existingFileContent.Split([Environment.NewLine], StringSplitOptions.None);
                string[] savedLines = File.ReadAllLines(tempFileName);

                Assert.Equal(existingLines.Take(3), savedLines.Take(3));
                Assert.Equal(existingLines.TakeLast(2), savedLines.TakeLast(2));
            }
            finally
            {
                if (File.Exists(tempFileName))
                {
                    File.Delete(tempFileName);
                }
            }
        }
    }
}