using ArchStudio.Models;

namespace ArchStudio.Services;

public record ScaffoldResult(string RelativePath, bool Success, string? Error = null);

public enum PreviewAction
{
    Create,
    Overwrite,
    Skip,
    Inject
}

public record ScaffoldPreviewItem(
    string RelativePath,
    PreviewAction Action,
    string Content,
    string? ExistingContent = null,
    string? Error = null);

public class CodeGenerator
{
    private readonly TemplateEngine _engine;
    private readonly FileManager _fileManager;

    public CodeGenerator(TemplateEngine engine, FileManager fileManager)
    {
        _engine = engine;
        _fileManager = fileManager;
    }

    public (List<EntityModel> Sorted, bool HasCircularDependency) SortByForeignKeyDependencies(IEnumerable<EntityModel> entities)
    {
        var list = entities
            .Where(e => !string.IsNullOrWhiteSpace(e.EntityName))
            .ToList();

        var byName = list.ToDictionary(e => e.EntityName, StringComparer.OrdinalIgnoreCase);
        var state = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); // 0=unvisited, 1=visiting, 2=visited
        var result = new List<EntityModel>();
        bool hasCycle = false;

        void Visit(EntityModel entity)
        {
            if (state.TryGetValue(entity.EntityName, out var s))
            {
                if (s == 1) hasCycle = true;
                return;
            }

            state[entity.EntityName] = 1;

            foreach (var prop in entity.Properties.Where(p => p.IsNavigationProperty && !p.DataType.Contains("<")))
            {
                var targetName = prop.DataType.TrimEnd('?');
                if (byName.TryGetValue(targetName, out var dep) && !string.Equals(dep.EntityName, entity.EntityName, StringComparison.OrdinalIgnoreCase))
                {
                    Visit(dep);
                }
            }

            state[entity.EntityName] = 2;
            result.Add(entity);
        }

        foreach (var e in list)
            Visit(e);

        return (result, hasCycle);
    }

    public async Task<List<ScaffoldPreviewItem>> GeneratePreviewAsync(
        string workspacePath,
        string rootNamespace,
        EntityModel entity,
        ScaffoldOptions options,
        bool overwriteExisting = false,
        IEnumerable<EnumModel>? enums = null)
    {
        var items = new List<ScaffoldPreviewItem>();
        bool hasWebUIProject = Directory.Exists(
            Path.Combine(workspacePath, "src", "Presentation", $"{rootNamespace}.WebUI"));
        bool hasTestsFolder = Directory.Exists(Path.Combine(workspacePath, "tests"));

        var tasks = BuildTaskList(entity, rootNamespace, options, hasWebUIProject, hasTestsFolder);

        foreach (var (templatePath, outputRelativePath) in tasks)
        {
            var exists = _fileManager.FileExists(workspacePath, outputRelativePath);
            var fullPath = Path.Combine(workspacePath, outputRelativePath.Replace('/', Path.DirectorySeparatorChar));
            string? existingContent = exists && File.Exists(fullPath)
                ? await File.ReadAllTextAsync(fullPath)
                : null;

            string rendered;
            try
            {
                rendered = await _engine.RenderAsync(templatePath, entity, rootNamespace, options, enums);
            }
            catch (Exception ex)
            {
                items.Add(new ScaffoldPreviewItem(
                    outputRelativePath,
                    exists && !overwriteExisting ? PreviewAction.Skip : (exists ? PreviewAction.Overwrite : PreviewAction.Create),
                    string.Empty,
                    existingContent,
                    $"Template error: {ex.Message}"));
                continue;
            }

            var action = !exists
                ? PreviewAction.Create
                : (overwriteExisting ? PreviewAction.Overwrite : PreviewAction.Skip);

            items.Add(new ScaffoldPreviewItem(outputRelativePath, action, rendered, existingContent));
        }

        // Roslyn / file injection previews (read-only)
        var n = entity.EntityName;
        var pl = entity.EntityNamePlural;

        if (options.GeneratePermissions)
        {
            items.Add(new ScaffoldPreviewItem(
                $"Permissions.cs (Application{(hasWebUIProject ? " & WebUI" : "")})",
                PreviewAction.Inject,
                $"public static class {pl}\n{{\n    public const string View = \"Permissions.{pl}.View\";\n    public const string Create = \"Permissions.{pl}.Create\";\n    public const string Edit = \"Permissions.{pl}.Edit\";\n    public const string Delete = \"Permissions.{pl}.Delete\";\n}}"));
        }

        if (options.InjectDbContext)
        {
            items.Add(new ScaffoldPreviewItem(
                "IApplicationDbContext.cs & ApplicationDbContext.cs",
                PreviewAction.Inject,
                $"// IApplicationDbContext:\nDbSet<{n}> {pl} {{ get; }}\n\n// ApplicationDbContext:\npublic DbSet<{n}> {pl} => Set<{n}>();"));
        }

        if (options.GenerateDomainRepository && options.GeneratePersistenceRepository)
        {
            items.Add(new ScaffoldPreviewItem(
                "Persistence/DependencyInjection.cs",
                PreviewAction.Inject,
                $"services.AddScoped<I{n}Repository, Repositories.{n}Repository>();"));
        }

        if (hasWebUIProject && options.InjectWebUIDependencies)
        {
            items.Add(new ScaffoldPreviewItem(
                "WebUI/Program.cs",
                PreviewAction.Inject,
                $"builder.Services.AddScoped<{pl}Client>();"));
        }

        if (hasWebUIProject && options.InjectNavMenu)
        {
            items.Add(new ScaffoldPreviewItem(
                "WebUI/Components/Layout/NavMenu.razor",
                PreviewAction.Inject,
                $"<MudNavLink Href=\"{pl.ToLowerInvariant()}\" Match=\"NavLinkMatch.Prefix\" Icon=\"@Icons.Material.Rounded.{entity.IconName}\">\n    {pl}\n</MudNavLink>"));
        }

        return items;
    }

    public async IAsyncEnumerable<ScaffoldResult> ScaffoldAsync(
        string workspacePath,
        string rootNamespace,
        EntityModel entity,
        ScaffoldOptions options,
        bool overwriteExisting = false,
        IEnumerable<EnumModel>? enums = null)
    {
        bool hasWebUIProject = Directory.Exists(
            Path.Combine(workspacePath, "src", "Presentation", $"{rootNamespace}.WebUI"));
        bool hasTestsFolder = Directory.Exists(Path.Combine(workspacePath, "tests"));

        var tasks = BuildTaskList(entity, rootNamespace, options, hasWebUIProject, hasTestsFolder);

        foreach (var (templatePath, outputRelativePath) in tasks)
        {
            if (!overwriteExisting && _fileManager.FileExists(workspacePath, outputRelativePath))
            {
                yield return new ScaffoldResult(outputRelativePath, false, "File already exists (skipped)");
                continue;
            }

            string content;
            string? templateError = null;
            try
            {
                content = await _engine.RenderAsync(templatePath, entity, rootNamespace, options, enums);
            }
            catch (Exception ex)
            {
                templateError = ex.Message;
                content = string.Empty;
            }

            if (templateError != null)
            {
                yield return new ScaffoldResult(outputRelativePath, false, $"Template error: {templateError}");
                continue;
            }

            string? writeError = null;
            try
            {
                await _fileManager.WriteFileAsync(workspacePath, outputRelativePath, content);
            }
            catch (Exception ex)
            {
                writeError = ex.Message;
            }

            if (writeError != null)
            {
                yield return new ScaffoldResult(outputRelativePath, false, $"Write error: {writeError}");
            }
            else
            {
                yield return new ScaffoldResult(outputRelativePath, true);
            }
        }

        if (options.GeneratePermissions)
        {
            var permResult = await InjectPermissionsAsync(workspacePath, rootNamespace, entity);
            yield return new ScaffoldResult("Permissions.cs", permResult.success, permResult.error);
        }

        if (options.InjectDbContext)
        {
            var ifaceResult = await InjectDbSetAsync(workspacePath, rootNamespace, entity, true);
            yield return new ScaffoldResult("IApplicationDbContext.cs", ifaceResult.success, ifaceResult.error);

            var classResult = await InjectDbSetAsync(workspacePath, rootNamespace, entity, false);
            yield return new ScaffoldResult("ApplicationDbContext.cs", classResult.success, classResult.error);
        }

        if (options.GenerateDomainRepository && options.GeneratePersistenceRepository)
        {
            var repoDiResult = await InjectPersistenceRepositoryAsync(workspacePath, rootNamespace, entity);
            yield return new ScaffoldResult("Persistence/DependencyInjection.cs (Repository DI)", repoDiResult.success, repoDiResult.error);
        }

        if (options.InjectWebUIDependencies)
        {
            if (!hasWebUIProject)
            {
                yield return new ScaffoldResult("WebUI/Program.cs (DI)", false, "WebUI project not present (skipped)");
            }
            else
            {
                var webUiDiResult = await InjectWebUIDependencyAsync(workspacePath, rootNamespace, entity);
                yield return new ScaffoldResult("WebUI/Program.cs (DI)", webUiDiResult.success, webUiDiResult.error);
            }
        }

        if (options.InjectNavMenu)
        {
            if (!hasWebUIProject)
            {
                yield return new ScaffoldResult("NavMenu.razor", false, "WebUI project not present (skipped)");
            }
            else
            {
                var navResult = await InjectNavMenuAsync(workspacePath, rootNamespace, entity);
                yield return new ScaffoldResult("NavMenu.razor", navResult.success, navResult.error);
            }
        }
    }

    private List<(string Template, string Output)> BuildTaskList(EntityModel e, string ns, ScaffoldOptions opts, bool hasWebUIProject, bool hasTestsFolder)
    {
        var list = new List<(string, string)>();
        var n = e.EntityName;
        var pl = e.EntityNamePlural;

        if (opts.GenerateDomainEntity)
            list.Add(("Domain/Entity.sbn",
                $"src/Core/{ns}.Domain/Entities/{n}.cs"));

        if (opts.GenerateDomainErrors)
            list.Add(("Domain/DomainErrors.sbn",
                $"src/Core/{ns}.Domain/Errors/{n}Errors.cs"));

        if (opts.GenerateDomainRepository)
            list.Add(("Domain/IRepository.sbn",
                $"src/Core/{ns}.Application/Common/Interfaces/I{n}Repository.cs"));

        if (opts.GenerateCreateCommand)
        {
            list.Add(("Application/CreateCommand.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Commands/Create{n}/Create{n}Command.cs"));
            list.Add(("Application/CreateCommandValidator.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Commands/Create{n}/Create{n}CommandValidator.cs"));
            list.Add(("Application/CreateCommandHandler.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Commands/Create{n}/Create{n}CommandHandler.cs"));
        }

        if (opts.GenerateUpdateCommand)
        {
            list.Add(("Application/UpdateCommand.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Commands/Update{n}/Update{n}Command.cs"));
            list.Add(("Application/UpdateCommandValidator.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Commands/Update{n}/Update{n}CommandValidator.cs"));
            list.Add(("Application/UpdateCommandHandler.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Commands/Update{n}/Update{n}CommandHandler.cs"));
        }

        if (opts.GenerateDeleteCommand)
        {
            list.Add(("Application/DeleteCommand.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Commands/Delete{n}/Delete{n}Command.cs"));
            list.Add(("Application/DeleteCommandValidator.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Commands/Delete{n}/Delete{n}CommandValidator.cs"));
            list.Add(("Application/DeleteCommandHandler.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Commands/Delete{n}/Delete{n}CommandHandler.cs"));
        }

        if (opts.GenerateGetAllQuery)
        {
            list.Add(("Application/GetAllQuery.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Queries/GetAll{pl}/GetAll{pl}Query.cs"));
            list.Add(("Application/GetAllQueryHandler.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Queries/GetAll{pl}/GetAll{pl}QueryHandler.cs"));
        }

        if (opts.GenerateGetByIdQuery)
        {
            list.Add(("Application/GetByIdQuery.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Queries/Get{n}ById/Get{n}ByIdQuery.cs"));
            list.Add(("Application/GetByIdQueryHandler.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Queries/Get{n}ById/Get{n}ByIdQueryHandler.cs"));
        }

        if (opts.GenerateMappingConfig)
            list.Add(("Application/MappingConfig.sbn",
                $"src/Core/{ns}.Application/Features/{pl}/Mappings/{n}MappingConfig.cs"));

        if (opts.GeneratePersistenceConfig)
            list.Add(("Persistence/EfConfiguration.sbn",
                $"src/Infrastructure/{ns}.Infrastructure.Persistence/Configurations/{n}Configuration.cs"));

        if (opts.GenerateDomainRepository && opts.GeneratePersistenceRepository)
            list.Add(("Persistence/Repository.sbn",
                $"src/Infrastructure/{ns}.Infrastructure.Persistence/Repositories/{n}Repository.cs"));

        if (opts.GenerateController)
            list.Add(("WebAPI/Controller.sbn",
                $"src/Presentation/{ns}.WebAPI/Controllers/{pl}Controller.cs"));

        if (hasWebUIProject && opts.GenerateWebUIModels)
        {
            list.Add(("WebUI/Dto.sbn",
                $"src/Presentation/{ns}.WebUI/Services/Models/{n}Dto.cs"));
            list.Add(("WebUI/CreateCommandModel.sbn",
                $"src/Presentation/{ns}.WebUI/Services/Models/Create{n}Command.cs"));
            list.Add(("WebUI/UpdateDtoModel.sbn",
                $"src/Presentation/{ns}.WebUI/Services/Models/Update{n}Dto.cs"));
        }

        if (hasWebUIProject && opts.GenerateWebUIClient)
        {
            list.Add(("WebUI/ClientService.sbn",
                $"src/Presentation/{ns}.WebUI/Services/{pl}Client.cs"));
        }

        if (hasWebUIProject && opts.GenerateWebUIPages)
        {
            list.Add(("WebUI/PageList.sbn",
                $"src/Presentation/{ns}.WebUI/Components/Pages/{pl}/{pl}.razor"));
            list.Add(("WebUI/CreateDialog.sbn",
                $"src/Presentation/{ns}.WebUI/Components/Pages/{pl}/Create{n}Dialog.razor"));
            list.Add(("WebUI/EditDialog.sbn",
                $"src/Presentation/{ns}.WebUI/Components/Pages/{pl}/Edit{n}Dialog.razor"));
            list.Add(("WebUI/DetailDialog.sbn",
                $"src/Presentation/{ns}.WebUI/Components/Pages/{pl}/{n}DetailDialog.razor"));
        }

        if (hasTestsFolder && opts.GenerateUnitTests)
        {
            if (opts.GenerateDomainEntity)
                list.Add(("Tests/DomainEntityTests.sbn",
                    $"tests/{ns}.Domain.UnitTests/Entities/{n}Tests.cs"));

            if (opts.GenerateCreateCommand)
                list.Add(("Tests/CreateCommandValidatorTests.sbn",
                    $"tests/{ns}.Application.UnitTests/Features/{pl}/Commands/Create{n}/Create{n}CommandValidatorTests.cs"));
        }

        return list;
    }

    private async Task<(bool success, string? error)> InjectDbSetAsync(string workspacePath, string rootNamespace, EntityModel entity, bool isInterface)
    {
        string fileName = isInterface ? "IApplicationDbContext.cs" : "ApplicationDbContext.cs";
        var targetFiles = Directory.GetFiles(workspacePath, fileName, SearchOption.AllDirectories);
        if (targetFiles.Length == 0) return (false, $"File {fileName} not found");
        
        string filePath = targetFiles.FirstOrDefault(f => isInterface ? f.Contains(".Application") : f.Contains(".Persistence")) ?? targetFiles[0];
        string sourceCode = await File.ReadAllTextAsync(filePath);
        
        var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(sourceCode);
        var root = await tree.GetRootAsync();
        
        var typeDecl = root.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax>()
            .FirstOrDefault(t => t.Identifier.Text == (isInterface ? "IApplicationDbContext" : "ApplicationDbContext"));
            
        if (typeDecl == null) return (false, $"Type declaration not found in {fileName}");
        
        bool propertyExists = typeDecl.Members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.PropertyDeclarationSyntax>()
            .Any(p => p.Identifier.Text == entity.EntityNamePlural);
            
        string newSource = sourceCode;

        if (!propertyExists)
        {
            var lastProp = typeDecl.Members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.PropertyDeclarationSyntax>().LastOrDefault();
            int insertPosition = typeDecl.OpenBraceToken.Span.End;
            string indentation = "    ";
            if (lastProp != null)
            {
                insertPosition = lastProp.FullSpan.End;
                indentation = lastProp.GetLeadingTrivia().ToString().Trim('\r', '\n');
                if (string.IsNullOrEmpty(indentation)) indentation = "        ";
            }
            
            string propertyCode = isInterface
                ? $"\n{indentation}DbSet<{entity.EntityName}> {entity.EntityNamePlural} {{ get; }}"
                : $"\n{indentation}public DbSet<{entity.EntityName}> {entity.EntityNamePlural} => Set<{entity.EntityName}>();";
                
            newSource = newSource.Insert(insertPosition, propertyCode);
        }

        if (!isInterface && entity.UseBaseEntity)
        {
            var newTree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(newSource);
            var newRoot = await newTree.GetRootAsync();
            var newTypeDecl = newRoot.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax>()
                .FirstOrDefault(t => t.Identifier.Text == "ApplicationDbContext");

            if (newTypeDecl != null)
            {
                var onModelCreating = newTypeDecl.Members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax>()
                    .FirstOrDefault(m => m.Identifier.Text == "OnModelCreating");

                if (onModelCreating != null && onModelCreating.Body != null)
                {
                    string filterCode = $"modelBuilder.Entity<{entity.EntityName}>().HasQueryFilter(p => !p.IsDeleted);";
                    if (!onModelCreating.Body.ToFullString().Contains(filterCode))
                    {
                        var baseCall = onModelCreating.Body.Statements.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ExpressionStatementSyntax>()
                            .FirstOrDefault(s => s.Expression is Microsoft.CodeAnalysis.CSharp.Syntax.InvocationExpressionSyntax inv && 
                                                 inv.Expression.ToString() == "base.OnModelCreating");

                        string indentation = baseCall != null ? baseCall.GetLeadingTrivia().ToString() : "        ";
                        int filterInsertPos = baseCall != null ? baseCall.FullSpan.Start : onModelCreating.Body.CloseBraceToken.Span.Start;
                        
                        newSource = newSource.Insert(filterInsertPos, $"{indentation}{filterCode}\n");
                    }
                }
            }
        }

        if (newSource != sourceCode)
        {
            await File.WriteAllTextAsync(filePath, newSource);
            return (true, null);
        }

        return (true, "Already exists (skipped)");
    }

    private async Task<(bool success, string? error)> InjectPermissionsAsync(string workspacePath, string rootNamespace, EntityModel entity)
    {
        var pl = entity.EntityNamePlural;
        var relativePaths = new[]
        {
            $"src/Core/{rootNamespace}.Application/Common/Security/Permissions.cs",
            $"src/Presentation/{rootNamespace}.WebUI/Services/Models/Permissions.cs"
        };

        bool anyModified = false;

        foreach (var relPath in relativePaths)
        {
            var fullPath = Path.Combine(workspacePath, relPath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(fullPath)) continue;

            string source = await File.ReadAllTextAsync(fullPath);
            if (source.Contains($"class {pl}")) continue;

            var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(source);
            var root = await tree.GetRootAsync();
            var classDecl = root.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax>()
                .FirstOrDefault(c => c.Identifier.Text == "Permissions");

            if (classDecl != null)
            {
                int insertPos = classDecl.OpenBraceToken.Span.End;
                string block = $"\n    public static class {pl}\n    {{\n        public const string View = \"Permissions.{pl}.View\";\n        public const string Create = \"Permissions.{pl}.Create\";\n        public const string Edit = \"Permissions.{pl}.Edit\";\n        public const string Delete = \"Permissions.{pl}.Delete\";\n    }}\n";
                
                var lastNestedClass = classDecl.Members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax>().LastOrDefault();
                if (lastNestedClass != null)
                {
                    insertPos = lastNestedClass.FullSpan.End;
                }

                string newSource = source.Insert(insertPos, block);

                int getAllIdx = newSource.IndexOf("GetAll()");
                if (getAllIdx >= 0)
                {
                    int closingSemicolon = newSource.IndexOf("};", getAllIdx);
                    if (closingSemicolon >= 0 && !newSource.Substring(getAllIdx, closingSemicolon - getAllIdx).Contains($"{pl}.View"))
                    {
                        string listEntries = $"            {pl}.View,\n            {pl}.Create,\n            {pl}.Edit,\n            {pl}.Delete,\n";
                        newSource = newSource.Insert(closingSemicolon, listEntries);
                    }
                }

                int getGroupedIdx = newSource.IndexOf("GetGrouped()");
                if (getGroupedIdx >= 0)
                {
                    int closingSemicolon = newSource.IndexOf("};", getGroupedIdx);
                    if (closingSemicolon >= 0 && !newSource.Substring(getGroupedIdx, closingSemicolon - getGroupedIdx).Contains($"[\"{pl}\"]"))
                    {
                        string dictEntry = $"            [\"{pl}\"] = new() {{ {pl}.View, {pl}.Create, {pl}.Edit, {pl}.Delete }},\n";
                        newSource = newSource.Insert(closingSemicolon, dictEntry);
                    }
                }

                await File.WriteAllTextAsync(fullPath, newSource);
                anyModified = true;
            }
        }

        return (true, anyModified ? null : "Permissions already exist or files not found (skipped)");
    }

    private async Task<(bool success, string? error)> InjectWebUIDependencyAsync(string workspacePath, string rootNamespace, EntityModel entity)
    {
        var pl = entity.EntityNamePlural;
        var relPath = $"src/Presentation/{rootNamespace}.WebUI/Program.cs";
        var fullPath = Path.Combine(workspacePath, relPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath)) return (false, "WebUI/Program.cs not found");

        string source = await File.ReadAllTextAsync(fullPath);
        if (source.Contains($"AddScoped<{pl}Client>"))
        {
            return (true, $"{pl}Client already registered (skipped)");
        }

        int targetIndex = source.LastIndexOf("builder.Services.AddScoped<");
        if (targetIndex >= 0)
        {
            int lineEnd = source.IndexOf('\n', targetIndex);
            if (lineEnd >= 0)
            {
                string line = $"\nbuilder.Services.AddScoped<{pl}Client>();";
                string newSource = source.Insert(lineEnd, line);
                await File.WriteAllTextAsync(fullPath, newSource);
                return (true, null);
            }
        }

        return (false, "Could not find builder.Services insertion point in WebUI/Program.cs");
    }

    private async Task<(bool success, string? error)> InjectPersistenceRepositoryAsync(string workspacePath, string rootNamespace, EntityModel entity)
    {
        var n = entity.EntityName;
        var relPath = $"src/Infrastructure/{rootNamespace}.Infrastructure.Persistence/DependencyInjection.cs";
        var fullPath = Path.Combine(workspacePath, relPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath)) return (false, "Persistence/DependencyInjection.cs not found");

        string source = await File.ReadAllTextAsync(fullPath);
        if (source.Contains($"I{n}Repository"))
        {
            return (true, $"I{n}Repository already registered (skipped)");
        }

        int returnIndex = source.LastIndexOf("return services;");
        if (returnIndex >= 0)
        {
            string registration = $"services.AddScoped<I{n}Repository, Repositories.{n}Repository>();\n        ";
            string newSource = source.Insert(returnIndex, registration);
            await File.WriteAllTextAsync(fullPath, newSource);
            return (true, null);
        }

        return (false, "Could not find 'return services;' insertion point in Persistence/DependencyInjection.cs");
    }

    private async Task<(bool success, string? error)> InjectNavMenuAsync(string workspacePath, string rootNamespace, EntityModel entity)
    {
        var pl = entity.EntityNamePlural;
        var icon = string.IsNullOrWhiteSpace(entity.IconName) ? "Inventory2" : entity.IconName;
        var relPath = $"src/Presentation/{rootNamespace}.WebUI/Components/Layout/NavMenu.razor";
        var fullPath = Path.Combine(workspacePath, relPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath)) return (false, "NavMenu.razor not found");

        string source = await File.ReadAllTextAsync(fullPath);
        if (source.Contains($"Href=\"{pl.ToLower()}\"") || source.Contains($"Permissions.{pl}.View"))
        {
            return (true, "NavMenu item already exists (skipped)");
        }

        string navSnippet = $"\n        @if (TokenProvider.HasPermission(Permissions.{pl}.View))\n        {{\n            <MudNavLink Href=\"{pl.ToLower()}\" Match=\"NavLinkMatch.Prefix\" Icon=\"@Icons.Material.Rounded.{icon}\" Class=\"nav-item-modern\">\n                {pl}\n            </MudNavLink>\n        }}\n";

        int insertPos = -1;
        int productsNav = source.IndexOf("Permissions.Products.View");
        if (productsNav >= 0)
        {
            int closingBrace = source.IndexOf('}', productsNav);
            if (closingBrace >= 0) insertPos = closingBrace + 1;
        }

        if (insertPos < 0)
        {
            int dashboardNav = source.IndexOf("Dashboard", StringComparison.Ordinal);
            if (dashboardNav >= 0)
            {
                int closeMudNavLink = source.IndexOf("</MudNavLink>", dashboardNav, StringComparison.Ordinal);
                if (closeMudNavLink >= 0)
                {
                    insertPos = closeMudNavLink + "</MudNavLink>".Length;
                }
            }
        }

        if (insertPos < 0)
        {
            int mainSection = source.IndexOf("<!-- Main Navigation Section -->");
            if (mainSection >= 0)
            {
                int lineEnd = source.IndexOf('\n', mainSection);
                if (lineEnd >= 0) insertPos = lineEnd + 1;
            }
        }

        if (insertPos >= 0)
        {
            string newSource = source.Insert(insertPos, navSnippet);
            await File.WriteAllTextAsync(fullPath, newSource);
            return (true, null);
        }

        return (false, "Could not find suitable insertion point in NavMenu.razor");
    }
}
