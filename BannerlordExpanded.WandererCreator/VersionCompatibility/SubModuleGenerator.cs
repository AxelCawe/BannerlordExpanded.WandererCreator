using System.IO;
using System.Xml.Linq;
using System.Linq;
using BannerlordExpanded.WandererCreator.Models;

namespace BannerlordExpanded.WandererCreator.VersionCompatibility
{
    public static class SubModuleGenerator
    {
        public static void Generate(string baseDir, WandererProject project)
        {
            string path = Path.Combine(baseDir, "SubModule.xml");
            XDocument doc;

            // Load or Create Document
            if (File.Exists(path))
            {
                try
                {
                    doc = XDocument.Load(path);
                }
                catch
                {
                    doc = CreateDefaultTemplate();
                }
            }
            else
            {
                doc = CreateDefaultTemplate();
            }

            // Update Core Attributes (Name, Id, Version)
            var moduleNode = doc.Descendants("Module").FirstOrDefault();
            if (moduleNode != null)
            {
                SetElementAttribute(moduleNode, "Name", project.ProjectName);
                SetElementAttribute(moduleNode, "Id", project.ModuleId);

                string version = project.Version;
                // Ensure version has a prefix (e.g., v1.0.0)
                if (!version.StartsWith("v") && !version.StartsWith("e") && !version.StartsWith("b"))
                {
                    version = "v" + version;
                }
                SetElementAttribute(moduleNode, "Version", version);
                SetElementAttribute(moduleNode, "Url", project.Url ?? "");

                // Remove SubModules node if it exists (XML-only mod)
                var subModulesNode = moduleNode.Element("SubModules");
                if (subModulesNode != null)
                {
                    subModulesNode.Remove();
                }

                // Inject XML Declarations
                var xmlsNode = moduleNode.Element("Xmls");
                if (xmlsNode == null)
                {
                    xmlsNode = new XElement("Xmls");
                    moduleNode.Add(xmlsNode);
                }

                EnsureXmlNode(xmlsNode, "NPCCharacters", "wanderers");
                EnsureXmlNode(xmlsNode, "EquipmentRosters", "wanderer_equipment");
                EnsureXmlNode(xmlsNode, "GameText", "wanderer_strings");

                // Add detected mod dependencies
                var dependedModulesNode = moduleNode.Element("DependedModules");
                if (dependedModulesNode != null && project.DetectedDependencies != null)
                {
                    foreach (var dep in project.DetectedDependencies)
                    {
                        // Check if this dependency already exists
                        bool exists = dependedModulesNode.Elements("DependedModule")
                            .Any(x => x.Attribute("Id")?.Value == dep.ModuleId);

                        if (!exists)
                        {
                            var depElement = new XElement("DependedModule",
                                new XAttribute("Id", dep.ModuleId));

                            // Add version if available
                            if (!string.IsNullOrEmpty(dep.Version))
                            {
                                depElement.Add(new XAttribute("DependentVersion", dep.Version));
                            }

                            if (dep.IsOptional)
                            {
                                depElement.Add(new XAttribute("Optional", "true"));
                            }

                            dependedModulesNode.Add(depElement);
                        }
                    }
                }
            }

            doc.Save(path);
        }

        private static XDocument CreateDefaultTemplate()
        {
            // Template construction
            return XDocument.Parse(@"<Module>
    <Name value=""My Mod""/>
    <Id value=""MyMod""/>
    <Version value=""v1.0.0""/>
    <Url value=""""/>
    <DefaultModule value=""false""/>
    <ModuleCategory value=""Singleplayer""/>
    <ModuleType value=""Community""/>
    <DependedModules>
        <DependedModule Id=""Native""/>
        <DependedModule Id=""SandBoxCore""/>
        <DependedModule Id=""Sandbox""/>
        <DependedModule Id=""StoryMode"" Optional=""true""/>
        <DependedModule Id=""CustomBattle"" Optional=""true""/>
    </DependedModules>
    <Xmls>
    </Xmls>
</Module>");
        }

        private static void SetElementAttribute(XElement parent, string elementName, string value)
        {
            var element = parent.Element(elementName);
            if (element != null)
            {
                element.SetAttributeValue("value", value);
            }
        }

        private static void EnsureXmlNode(XElement xmlsNode, string id, string path)
        {
            // Check if exists by id
            bool exists = xmlsNode.Elements("XmlNode")
                .Any(x => x.Element("XmlName")?.Attribute("id")?.Value == id);

            if (!exists)
            {
                var node = new XElement("XmlNode",
                    new XElement("XmlName", new XAttribute("id", id), new XAttribute("path", path)),
                    new XElement("IncludedGameTypes",
                        new XElement("GameType", new XAttribute("value", "Campaign")),
                        new XElement("GameType", new XAttribute("value", "CampaignStoryMode")),
                        new XElement("GameType", new XAttribute("value", "CustomGame"))
                    )
                );
                xmlsNode.Add(node);
            }
        }
    }
}
