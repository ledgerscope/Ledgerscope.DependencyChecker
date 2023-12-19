using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Ledgerscope.DependencyChecker
{
	[Generator]
	public class DependencyGenerator : IIncrementalGenerator
	{
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            context.RegisterPostInitializationOutput((i) => i.AddSource("Dependency.g.cs", attributeText));

            var references = context.MetadataReferencesProvider.Collect();

            context.RegisterSourceOutput(references, (spc, allReferences) =>
            {
                StringBuilder sb = new StringBuilder($@"
namespace NuGetDependencies
{{
    using System;
    using System.Collections.Generic;

    internal partial class NuGetDependency
    {{
        public static IEnumerable<NuGetDependency> AllDependencies
        {{
            get
            {{
");

                HashSet<string> includedIds = new HashSet<string>();

                //XNamespace nugetNamespace = XNamespace.Get("http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd");
                foreach (MetadataReference item in allReferences)
                {
                    FileInfo fileInfo = new FileInfo(item.Display);
                    DirectoryInfo directory = fileInfo.Directory;

                    while ((directory = directory.Parent) != null)
                    {
                        List<FileInfo> files = directory.EnumerateFiles("*.nuspec").ToList();
                        if (files.Any())
                        {
                            FileInfo file = files.First();
                            XElement xmlFile = XElement.Load(file.FullName);
                            XNamespace nugetNamespace = xmlFile.GetDefaultNamespace();

                            xmlFile = xmlFile.Element(nugetNamespace + "metadata");
                            string title = xmlFile.Element(nugetNamespace + "id")?.Value;

                            if (includedIds.Add(title))
                            {
                                string license = xmlFile.Element(nugetNamespace + "license")?.Value;
                                string licenseUrl = xmlFile.Element(nugetNamespace + "licenseUrl")?.Value;
                                string copyright = xmlFile.Element(nugetNamespace + "copyright")?.Value;

                                sb.AppendLine($@"yield return new NuGetDependency(""{title}"",""{license}"",""{licenseUrl}"",""{copyright}"");");
                            }

                            break;
                        }
                    }
                }

                sb.Append("} } } }");

                spc.AddSource($"Dependencies.g.cs", SourceText.From(sb.ToString(), Encoding.UTF8));
            });
        }

        private const string attributeText = @"
using System;
namespace NuGetDependencies
{
    internal partial class NuGetDependency
    {
        public string Name {get; }
        public string License {get; }
        public string LicenseUrl {get; }
        public string Copyright {get; }

        public NuGetDependency(string name, string license, string licenseUrl, string copyright)
        {
            Name = name;
            License = license;
            LicenseUrl = licenseUrl;
            Copyright = copyright;
        }
    }
}
";
	}
}
