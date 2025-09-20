using System.ComponentModel.Design.Serialization;
using System.Diagnostics;
using Buildalyzer;
using Buildalyzer.Workspaces;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchLife.Tests
{
    public class UnitTest1
    {
        [Fact]
        public async Task Test1()
        {
            // workaround for lack of slnx format.
            var projectPaths = Directory.EnumerateFiles(@"C:\Users\pratt\source\repos\eShop", "*.csproj", SearchOption.AllDirectories);

            var manager = new AnalyzerManager();

            var enums = new HashSet<string>();
            var classes = new HashSet<string>();

            foreach (var projectPath in projectPaths)
            {
                manager.GetProject(projectPath);
            }

            var workspace = manager.GetWorkspace();
            var containers = await GetContainers(workspace);

            foreach(var container in containers)
            {
                Debug.WriteLine(container.Value.ToString());
            }

            foreach (var project in workspace.CurrentSolution.Projects)
            {
                foreach (var document in project.Documents)
                {
                    var root = await document.GetSyntaxRootAsync();
                    var model = await document.GetSemanticModelAsync();

                    var classDeclarations = root.DescendantNodes().OfType<ClassDeclarationSyntax>();

                    foreach (var classDeclaration in classDeclarations)
                    {
                        var classSymbol = model.GetDeclaredSymbol(classDeclaration);
                        var containingNameSpace = classSymbol.ContainingNamespace.ToString();
                        var name = classSymbol.Name;
                        classes.Add($"{containingNameSpace}.{name}");
                    }

                    var enumDeclarations = root.DescendantNodes().OfType<EnumDeclarationSyntax>();
                    foreach (var enumDeclaration in enumDeclarations)
                    {
                        var enumSymbol = model.GetDeclaredSymbol(enumDeclaration);
                        var containingNameSpace = enumSymbol.ContainingNamespace.ToString();
                        var name = enumSymbol.Name;

                        enums.Add($"{containingNameSpace}.{name}");
                    }
                }
            }

            foreach (var c in classes)
            {
                Debug.WriteLine(c);
            }

            foreach (var e in enums)
            {
                Debug.WriteLine(e);
            }
        }

        private static async Task<Dictionary<ProjectId, Container>> GetContainers(AdhocWorkspace workspace)
        {
            var containers = new Dictionary<ProjectId, Container>();
            foreach (var project in workspace.CurrentSolution.Projects)
            {
                var compilation = await project.GetCompilationAsync();
                
                // todo: warn?
                if (compilation == null) continue;

                if (compilation.Options.OutputKind == OutputKind.ConsoleApplication)
                {
                    containers.Add(project.Id, new Container(project.Name, "console"));
                }
                else if (compilation.Options.OutputKind == OutputKind.WindowsApplication)
                {
                    containers.Add(project.Id, new Container(project.Name, "windows"));
                }
            }

            // build dependencies between applications (via project references).
            foreach (var project in workspace.CurrentSolution.Projects)
            {
                if (!containers.TryGetValue(project.Id, out var container)) continue;

                var projectReferences = project.ProjectReferences;

               
                foreach (var projectReference in projectReferences)
                {
                    if (containers.TryGetValue(projectReference.ProjectId, out var dependency))
                    {
                        container.AddDependency(dependency);
                    }
                }
            }

            return containers;
        }
    }
}