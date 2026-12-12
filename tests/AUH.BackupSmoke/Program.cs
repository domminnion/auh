using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using AmneziaBackupBuilderWpf.Services;
using AmneziaBackupBuilderWpf.ViewModels;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        _ = new Application();
        var fixtureDir = Directory.CreateTempSubdirectory("auh-backup-smoke-");
        try
        {
            TestEditAndGenerate(fixtureDir.FullName);
            TestExchange(fixtureDir.FullName);
            TestEdgePreset(fixtureDir.FullName);
            TestChromeAndOperaPresets(fixtureDir.FullName);
            TestGenerationProtection(fixtureDir.FullName);
            TestReverseVpnMarks(fixtureDir.FullName);
            Console.WriteLine("All backup smoke checks passed.");
        }
        finally
        {
            foreach (var file in fixtureDir.EnumerateFiles())
                file.Delete();
            fixtureDir.Delete();
        }
    }

    private static void TestEditAndGenerate(string dir)
    {
        var input = Fixture(dir, "source.backup", """
            {
                "AppPlatform": "Windows",
                "Servers/serversList": "fixture-value",
                "Conf/appsSplitTunnelingEnabled": false,
                "Conf/appsRouteMode": 0,
                "Conf/ExceptApps": [
                    {"appName":"A","appPath":"C:/apps/a.exe","tag":"keep"},
                    {"appName":"HIDDEN","appPath":"D:/hidden/other.exe","packageName":"package","tag":"also keep"},
                    {"appName":"B","appPath":"C:/apps/b.exe"},
                    {"appName":"PACKAGE","packageName":"no-exe-path"}
                ]
            }
            """);
        var paths = Fixture(dir, "master.txt", "c:\\apps\\a.exe\nc:\\apps\\b.exe\nc:\\apps\\c.exe\n");
        var vm = new Vm();
        vm.LoadBackup(input);
        vm.LoadMasterList(paths);
        Require(vm.Items.Count == 3 && vm.Items[0].InBackupExcept, "load existing exceptions");

        vm.Items[1].VpnOnly = true;
        var generated = Path.Combine(dir, "generated.backup");
        vm.SaveGeneratedBackup(generated);
        var generatedJson = Read(generated);
        Require(generatedJson["Conf/appsSplitTunnelingEnabled"]?.GetValue<bool>() == true, "generator enables split");
        Require(generatedJson["Conf/appsRouteMode"]?.GetValue<int>() == 2, "generator selects exclusions mode");
        Require(Exclusions(generatedJson).Count == 2 &&
            Exclusions(generatedJson).All(entry => entry?["appName"]?.GetValue<string>() != "B.EXE"),
            "generator excludes only unmarked rows");

        vm.SetBackupVpnForItem(vm.Items[1], viaVpn: true, showToast: false);
        vm.SetBackupVpnForItem(vm.Items[2], viaVpn: false, showToast: false);
        var saved = Path.Combine(dir, "edited.backup");
        vm.SaveEditedBackupTo(saved);
        var edited = Read(saved);
        Require(edited["Conf/appsSplitTunnelingEnabled"]?.GetValue<bool>() == false &&
            edited["Conf/appsRouteMode"]?.GetValue<int>() == 0, "editing does not inherit generated flags");
        Require(edited["Servers/serversList"]?.GetValue<string>() == "fixture-value", "unrelated setting unchanged");
        var exceptions = Exclusions(edited);
        Require(exceptions.Count == 4 &&
            exceptions.Any(entry => entry?["tag"]?.GetValue<string>() == "keep") &&
            exceptions.Any(entry => entry?["tag"]?.GetValue<string>() == "also keep") &&
            exceptions.Any(entry => entry?["packageName"]?.GetValue<string>() == "no-exe-path") &&
            exceptions.Any(entry => entry?["appName"]?.GetValue<string>() == "C.EXE") &&
            exceptions.All(entry => entry?["appName"]?.GetValue<string>() != "B"),
            "editor preserves unseen rows and metadata and applies exclusion changes");
        Require(Exclusions(Read(input)).Count == 4 && !vm.IsDirty, "save copy preserves input and accepts edits");

        vm.RevertAllBackupChanges(showToast: false);
        vm.LoadMasterList(Fixture(dir, "next-master.txt", "D:\\hidden\\other.exe\n"));
        Require(vm.Items.Single().InBackupExcept, "reverting and rescanning preserves unseen exceptions");
        Console.WriteLine("Generator and editor: passed");
    }

    private static void TestExchange(string dir)
    {
        var exchange = new ConfigExchangeService();
        var source = Fixture(dir, "exchange-source.backup", """
            {
                "AppPlatform":"Windows",
                "Servers/serversList":"private-placeholder",
                "Conf/appsSplitTunnelingEnabled":true,
                "Conf/appsRouteMode":2,
                "Conf/killSwitchEnabled":true,
                "Conf":{"appsSplitTunnelingEnabled":false,"appsRouteMode":0},
                "Conf/ExceptApps":[{"appPath":"C:/Program Files (x86)/AUH-Smoke/not-installed.exe"}]
            }
            """);
        var templateResult = exchange.CreateTemplateFromBackup(source, normalizePaths: true);
        var template = Fixture(dir, "template.json", templateResult.TemplateJson);
        var payload = Read(template);
        Require(payload["Conf"]?["appsSplitTunnelingEnabled"]?.GetValue<bool>() == true, "flat settings take precedence");
        Require(payload["Conf"]?["appsRouteMode"]?.GetValue<int>() == 2, "v1 template stores route mode");
        Require(!payload.ContainsKey("Servers/serversList"), "template omits server data");
        Require(Exclusions(payload)[0]?["appPath"]?.GetValue<string>() == "%ProgramFiles(x86)%/AUH-Smoke/not-installed.exe",
            "uses the correct path placeholder");

        var target = Fixture(dir, "personal.backup", """
            {
                "Servers/serversList":"target-placeholder",
                "Conf/appsSplitTunnelingEnabled":false,
                "Conf/appsRouteMode":0,
                "Conf/killSwitchEnabled":false,
                "Conf/ExceptApps":[]
            }
            """);
        var destination = Path.Combine(dir, "personal-edited.backup");
        var result = exchange.BuildWorkingBackup(template, target, destination,
            expandPathsOnThisPc: true, overrideAdvancedSettings: false);
        var output = Read(destination);
        Require(output["Conf/appsSplitTunnelingEnabled"]?.GetValue<bool>() == true &&
            output["Conf/appsRouteMode"]?.GetValue<int>() == 2, "legacy nested template restores flat app settings");
        Require(output["Conf/killSwitchEnabled"]?.GetValue<bool>() == false, "advanced settings stay opt-in");
        Require(output["Servers/serversList"]?.GetValue<string>() == "target-placeholder", "target server data preserved");
        Require(result.TotalPaths == 1 && result.MissingOnThisPc == 1 &&
            Exclusions(output)[0]?["appPath"]?.GetValue<string>().Contains('%') == false, "path expands and missing exe is counted");
        exchange.BuildWorkingBackup(template, target, destination,
            expandPathsOnThisPc: true, overrideAdvancedSettings: true);
        Require(Read(destination)["Conf/killSwitchEnabled"]?.GetValue<bool>() == true, "advanced flag copied when requested");
        Reject(() => exchange.BuildWorkingBackup(Fixture(dir, "invalid-template.json", "{}"), target, destination, true, false));
        Reject(() => exchange.BuildWorkingBackup(template, Fixture(dir, "linux.backup", """{"AppPlatform":"Linux"}"""),
            destination, true, false));
        Console.WriteLine("Template exchange: passed");
    }

    private static void TestEdgePreset(string dir)
    {
        var source = Fixture(dir, "edge-test.backup",
            """{"AppPlatform":"Windows","Servers/serversList":[],"Conf/ExceptApps":[]}""");
        var master = Fixture(dir, "edge-master.txt", """
            C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe
            C:\Program Files (x86)\Microsoft\Edge\Application\123.0.0.0\elevation_service.exe
            C:\Program Files (x86)\Microsoft\EdgeWebView\Application\123.0.0.0\msedgewebview2.exe
            C:\Program Files (x86)\Microsoft\EdgeUpdate\updater.exe
            C:\Tools\Ledger\ledger.exe
            C:\Windows\System32\curl.exe
            """);
        var vm = new Vm();
        vm.LoadBackup(source);
        vm.LoadMasterList(master);
        vm.ApplyEdgeChatGptPreset();
        vm.View!.Refresh();
        Require(vm.FilterText == "Edge" && vm.View.Cast<object>().Count() == 5,
            "Edge quick search displays all five case-insensitive substring matches");
        Require(vm.Items.Where(row => row.VpnOnly).Select(row => row.ExeName).ToHashSet(StringComparer.OrdinalIgnoreCase)
            .SetEquals(["msedge.exe", "elevation_service.exe", "msedgewebview2.exe", "updater.exe", "ledger.exe"]),
            "Edge selects matches in executable names and folders, including EdgeWebView, EdgeUpdate and Ledger");

        var output = Path.Combine(dir, "edge-generated.backup");
        vm.SaveGeneratedBackup(output);
        var exceptions = Exclusions(Read(output));
        Require(exceptions.Count == 1 && string.Equals(exceptions[0]!["appPath"]!.GetValue<string>(),
            "C:/Windows/System32/curl.exe", StringComparison.OrdinalIgnoreCase),
            "the generated backup sends only the unmatched curl.exe directly");
        Console.WriteLine("Edge quick search and routing: passed");
    }

    private static void TestChromeAndOperaPresets(string dir)
    {
        var source = Fixture(dir, "chrome-opera.backup",
            """{"AppPlatform":"Windows","Conf/ExceptApps":[]}""");
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var explorer = Path.Combine(windows, "explorer.exe");
        const string chrome = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
        const string googleTool = @"C:\Tools\Google\helper.exe";
        const string operaFolder = @"C:\Tools\Opera\launcher.exe";
        const string operaName = @"C:\Tools\portable\OPERA.exe";
        const string direct = @"C:\Tools\curl.exe";
        var master = Fixture(dir, "chrome-opera.txt",
            string.Join('\n', chrome, googleTool, operaFolder, operaName, explorer, direct));
        var vm = new Vm();
        vm.LoadBackup(source);
        vm.LoadMasterList(master);

        vm.ApplyChromePreset();
        Require(vm.FilterText == "Google" && vm.Items.Where(row => row.CanChangeRouting && row.VpnOnly)
            .Select(row => row.Path).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals([chrome, googleTool]),
            "Chrome selects Google paths, including tools outside the Chrome folder");

        vm.ApplyOperaPreset();
        Require(vm.FilterText == "Opera" && vm.Items.Where(row => row.CanChangeRouting && row.VpnOnly)
            .Select(row => row.Path).ToHashSet(StringComparer.OrdinalIgnoreCase)
            .SetEquals([chrome, googleTool, operaFolder, operaName]),
            "Opera matches the folder or executable name and preserves the Google selections");
        var shell = vm.Items.Single(row => row.Path.Equals(explorer, StringComparison.OrdinalIgnoreCase));
        Require(shell.IsRoutingProtected && !shell.CanChangeRouting && shell.VpnOnly,
            "the system Explorer stays protected while the browser presets are applied");

        var destination = Path.Combine(dir, "chrome-opera-generated.backup");
        Require(vm.SaveGeneratedBackup(destination) == 1, "the browser fixture contains one protected path");
        var rules = Exclusions(Read(destination));
        Require(rules.Count == 1 && string.Equals(rules[0]!["appPath"]!.GetValue<string>(),
            GenerationProtection.Normalize(direct), StringComparison.OrdinalIgnoreCase),
            "the ordinary control application is the only one routed directly");
        Console.WriteLine("Chrome and Opera presets: passed");
    }

    private static void TestGenerationProtection(string dir)
    {
        var fakePaths = GenerationProtection.BuildPaths(@"D:\My Windows");
        Require(fakePaths.SetEquals(["d:/my windows/system32/SVCHOST.exe", "d:/my windows/System32/services.exe",
            "d:/my windows/System32/wininit.exe", "d:/my windows/EXPLORER.exe"]),
            "protection uses the installed Windows folder and exact paths");
        Require(GenerationProtection.BuildPaths("").Count == 0, "an unknown Windows folder does not match arbitrary files");

        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var amnezia = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AmneziaVPN");
        var dnsHost = Path.Combine(windows, "System32", "svchost.exe");
        var services = Path.Combine(windows, "System32", "services.exe");
        var wininit = Path.Combine(windows, "System32", "wininit.exe");
        var explorer = Path.Combine(windows, "explorer.exe");
        var oldExplorer = Path.Combine(Path.GetPathRoot(windows)!, "Windows.old", "Windows", "explorer.exe");
        const string toolsExplorer = @"C:\Tools\explorer.exe";
        var unrelated = new[] { @"C:\Tools\svchost.exe", @"C:\Tools\services.exe", @"C:\Tools\wininit.exe",
            @"C:\Tools\firefox.exe", oldExplorer, toolsExplorer, Path.Combine(windows, "System32", "explorer.exe"),
            Path.Combine(amnezia, "AmneziaVPN.exe"),
            Path.Combine(amnezia, "AmneziaVPN-service.exe"), Path.Combine(amnezia, "openvpn.exe"),
            Path.Combine(windows, "System32-old", "svchost.exe"), Path.Combine(windows, "SysWOW64", "svchost.exe") };
        var original = JsonNode.Parse("""
            {"AppPlatform":"Windows","Servers/serversList":"fixture","Conf/ExceptApps":[],
             "Conf/killSwitchEnabled":false,"Conf/useAmneziaDns":true}
            """)!.AsObject();
        Exclusions(original).Add(new JsonObject { ["appPath"] = GenerationProtection.Normalize(dnsHost) });
        Exclusions(original).Add(new JsonObject { ["appPath"] = "%SystemRoot%/System32/services.exe" });
        Exclusions(original).Add(new JsonObject { ["appPath"] = "%WINDIR%/EXPLORER.EXE" });
        Exclusions(original).Add(new JsonObject { ["appPath"] = "C:/Tools/firefox.exe" });
        Exclusions(original).Add(new JsonObject { ["appPath"] = GenerationProtection.Normalize(oldExplorer), ["tag"] = "previous Windows" });
        Exclusions(original).Add(new JsonObject { ["appPath"] = GenerationProtection.Normalize(toolsExplorer), ["tag"] = "unrelated copy" });
        var inputJson = original.ToJsonString();
        var source = Fixture(dir, "protection-source.backup", inputJson);
        var paths = new[] { dnsHost.ToUpperInvariant().Replace('\\', '/'), services,
                Path.Combine(windows, "System32", ".", "wininit.exe"), explorer.ToUpperInvariant().Replace('\\', '/') }
            .Concat(unrelated).Append(@"C:\Tools\vpn-only.exe");
        var master = Fixture(dir, "protection-master.txt", string.Join('\n', paths));
        var vm = new Vm();
        vm.LoadBackup(source);
        vm.LoadMasterList(master);
        var protectedRows = vm.Items.Where(row => row.IsRoutingProtected).ToArray();
        Require(protectedRows.Select(row => GenerationProtection.Normalize(row.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase)
            .SetEquals(new[] { dnsHost, services, wininit, explorer }.Select(GenerationProtection.Normalize)) &&
            protectedRows.All(row => row.VpnOnly && !row.CanChangeRouting) && !vm.HasMarks,
            "the system DNS processes and Explorer cannot bypass the VPN and do not count as user selections");
        foreach (var row in protectedRows)
            row.VpnOnly = false;
        vm.SelectNoneVpnOnly();
        Require(protectedRows.All(row => row.VpnOnly) && !vm.HasMarks,
            "individual and bulk mark changes keep protected rows locked");
        vm.Items.Single(row => row.ExeName.Equals("vpn-only.exe", StringComparison.OrdinalIgnoreCase)).VpnOnly = true;

        var output = Path.Combine(dir, "protection-generated.backup");
        Require(vm.SaveGeneratedBackup(output) == 4, "all four protected system paths are omitted by default");
        var generated = Read(output);
        var outputPaths = Exclusions(generated).Select(entry => GenerationProtection.Normalize(entry!["appPath"]!.GetValue<string>()))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Require(outputPaths.SetEquals(unrelated.Select(GenerationProtection.Normalize)),
            "keeps Explorer copies in Windows.old, Tools and System32, and all other ordinary applications");

        var expected = (JsonObject)original.DeepClone();
        expected["Conf/appsSplitTunnelingEnabled"] = true;
        expected["Conf/appsRouteMode"] = 2;
        expected["Conf/ExceptApps"] = generated["Conf/ExceptApps"]!.DeepClone();
        Require(JsonNode.DeepEquals(generated, expected), "preserves the rest of the backup");
        Require(File.ReadAllText(source) == inputJson && vm.Items.Count(x => x.CanChangeRouting && x.VpnOnly) == 1,
            "protection never edits the input backup or marks");

        var editCopy = Path.Combine(dir, "protection-manual-edit.backup");
        Require(vm.HasProtectedBackupExclusions, "loaded backup exposes that old bypass entries need correction");
        vm.SaveEditedBackupTo(editCopy);
        var expectedEdit = (JsonObject)original.DeepClone();
        Exclusions(expectedEdit).RemoveAt(2);
        Exclusions(expectedEdit).RemoveAt(1);
        Exclusions(expectedEdit).RemoveAt(0);
        Require(JsonNode.DeepEquals(Read(editCopy), expectedEdit) && File.ReadAllText(source) == inputJson &&
            !vm.HasProtectedBackupExclusions && protectedRows.All(row => !row.InBackupExcept),
            "manual saving removes only the old protected paths and updates the display without changing the source");
        foreach (var row in protectedRows)
            vm.SetBackupVpnForItem(row, viaVpn: false, showToast: false);
        Require(protectedRows.All(row => !row.InBackupExcept) && !vm.IsDirty,
            "manual routing cannot return system Explorer or the protected DNS processes to bypass");

        var emptyOutput = Path.Combine(dir, "protection-empty.backup");
        foreach (var path in new[] { dnsHost, explorer })
        {
            vm.LoadMasterList(Fixture(dir, "protection-one-system-path.txt", path));
            RejectException<InvalidOperationException>(() => vm.SaveGeneratedBackup(emptyOutput));
            Require(!File.Exists(emptyOutput), "a single protected process cannot produce an empty bypass list");
        }
        vm.LoadMasterList(Fixture(dir, "protection-all-vpn.txt", dnsHost + "\nC:/Tools/firefox.exe"));
        vm.Items.Single(row => row.CanChangeRouting).VpnOnly = true;
        Require(vm.SaveGeneratedBackup(emptyOutput) == 1 && Exclusions(Read(emptyOutput)).Count == 0,
            "still supports an explicitly selected all-through-VPN configuration");

        var exchange = new ConfigExchangeService();
        var template = (JsonObject)original.DeepClone();
        Exclusions(template).Add(new JsonObject { ["appPath"] = "%WINDIR%/System32/wininit.exe" });
        Exclusions(template).Add(new JsonObject { ["packageName"] = "fixture.browser" });
        var templateJson = template.ToJsonString();
        var templatePath = Fixture(dir, "protection-template.json", templateJson);
        foreach (var expand in new[] { false, true })
        {
            var imported = Path.Combine(dir, $"protection-import-{expand}.backup");
            var result = exchange.BuildWorkingBackup(templatePath, source, imported, expand, overrideAdvancedSettings: false);
            var rules = Exclusions(Read(imported));
            Require(result.OmittedProtectedPaths == 4 && rules.Count == 4 &&
                rules[0]!["appPath"]!.GetValue<string>() == "C:/Tools/firefox.exe" &&
                string.Equals(rules[1]!["appPath"]!.GetValue<string>(), GenerationProtection.Normalize(oldExplorer),
                    StringComparison.OrdinalIgnoreCase) &&
                string.Equals(rules[2]!["appPath"]!.GetValue<string>(), GenerationProtection.Normalize(toolsExplorer),
                    StringComparison.OrdinalIgnoreCase) &&
                rules[3]!["packageName"]!.GetValue<string>() == "fixture.browser",
                "template import removes system Explorer even with expansion off and keeps both unrelated copies");
        }
        var onlyExplorer = (JsonObject)original.DeepClone();
        Exclusions(onlyExplorer).Clear();
        Exclusions(onlyExplorer).Add(new JsonObject { ["appPath"] = "%SystemRoot%/explorer.exe" });
        var explorerBackup = Fixture(dir, "protection-explorer-only.backup", onlyExplorer.ToJsonString());
        var explorerEdit = new Vm();
        explorerEdit.LoadBackup(explorerBackup);
        Require(explorerEdit.HasProtectedBackupExclusions, "the editor recognizes Explorer in an existing backup");
        var emptyEdit = Path.Combine(dir, "protection-empty-edit.backup");
        RejectException<InvalidOperationException>(() => explorerEdit.SaveEditedBackupTo(emptyEdit));
        Require(!File.Exists(emptyEdit) && JsonNode.DeepEquals(Read(explorerBackup), onlyExplorer),
            "an Explorer-only manual edit preserves its input when the bypass list would become empty");
        var explorerTemplate = Fixture(dir, "protection-explorer-only-template.json", onlyExplorer.ToJsonString());
        var emptyImport = Path.Combine(dir, "protection-empty-import.backup");
        Reject(() => exchange.BuildWorkingBackup(explorerTemplate, source, emptyImport, false, false));
        Require(!File.Exists(emptyImport), "an Explorer-only template cannot silently become an empty bypass list");
        Require(File.ReadAllText(templatePath) == templateJson && File.ReadAllText(source) == inputJson,
            "building a protected backup leaves source and template untouched");
        Console.WriteLine("Windows DNS and Explorer protection in generated, edited, and template-based backups: passed");
    }

    private static void TestReverseVpnMarks(string dir)
    {
        const string inputJson = """
            {"AppPlatform":"Windows","Servers/serversList":"fixture","Conf/appsSplitTunnelingEnabled":false}
            """;
        const string firefox = @"C:\Program Files\Mozilla Firefox\firefox.exe";
        const string edge = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";
        const string curl = @"C:\Tools\curl.exe";
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var dnsHost = Path.Combine(windows, "System32", "svchost.exe");
        var explorer = Path.Combine(windows, "explorer.exe");
        var backup = Fixture(dir, "reverse-stock.backup", inputJson);
        var master = Fixture(dir, "reverse-master.txt", string.Join('\n', firefox, edge, curl, dnsHost, explorer));
        var vm = new Vm();
        vm.InitCollectionView();
        Require(!vm.CanReverseVpnMarks, "reverse is disabled with no selectable rows");
        vm.LoadBackup(backup);
        vm.LoadMasterList(master);
        Require(vm.CanReverseVpnMarks && !vm.HasMarks, "fresh backup can be prepared without any initial exclusions");

        vm.ApplyFirefoxPreset();
        vm.View!.Refresh();
        Require(vm.View.Cast<object>().Count() == 1, "Firefox preset hides non-Firefox rows in the view");
        var originalMarks = vm.Items.Select(row => row.VpnOnly).ToArray();
        vm.ReverseVpnMarks();

        Require(vm.Items.Where(row => !row.VpnOnly).Select(row => row.ExeName).ToArray() is ["firefox.exe"],
            "reversing marks changes hidden results too and keeps the DNS host and Explorer protected");
        Require(vm.Items.All(row => !row.InBackupExcept) && !vm.IsDirty,
            "reversing marks does not edit the loaded backup or its marks");
        var output = Path.Combine(dir, "reverse-firefox-only.backup");
        vm.SaveGeneratedBackup(output);
        var generated = Read(output);
        var exclusions = Exclusions(generated);
        Require(exclusions.Count == 1 && string.Equals(exclusions[0]!["appPath"]!.GetValue<string>(),
            GenerationProtection.Normalize(firefox), StringComparison.OrdinalIgnoreCase),
            "generated backup bypasses only Firefox");
        Require(generated["Conf/appsSplitTunnelingEnabled"]!.GetValue<bool>() &&
            generated["Servers/serversList"]!.GetValue<string>() == "fixture" && File.ReadAllText(backup) == inputJson,
            "creates the bypass list from scratch and preserves the original profile");

        vm.ReverseVpnMarks();
        Require(vm.Items.Select(row => row.VpnOnly).SequenceEqual(originalMarks), "a second click restores the previous marks");
        Console.WriteLine("Reverse marks with filtered Firefox preset: passed");
    }

    private static JsonArray Exclusions(JsonObject backup) => backup["Conf/ExceptApps"]!.AsArray();
    private static JsonObject Read(string path) => JsonNode.Parse(File.ReadAllText(path))!.AsObject();
    private static string Fixture(string dir, string filename, string content)
    {
        var path = Path.Combine(dir, filename);
        File.WriteAllText(path, content);
        return path;
    }

    private static void Require(bool matches, string description)
    {
        if (!matches)
            throw new InvalidOperationException(description);
    }

    private static void Reject(Action operation)
        => RejectException<InvalidDataException>(operation);

    private static void RejectException<T>(Action operation) where T : Exception
    {
        try
        {
            operation();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException("Expected incompatible input to be rejected.");
    }
}
