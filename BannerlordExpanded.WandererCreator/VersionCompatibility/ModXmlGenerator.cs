using BannerlordExpanded.WandererCreator.Models;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace BannerlordExpanded.WandererCreator.VersionCompatibility
{
    public static class ModXmlGenerator
    {
        public static void CreateWanderersXml(string baseDir, WandererProject project)
        {
            string dataDir = Path.Combine(baseDir, "ModuleData");
            if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);

            using (var writer = XmlWriter.Create(Path.Combine(dataDir, "wanderers.xml"), new XmlWriterSettings { Indent = true }))
            {
                writer.WriteStartElement("NPCCharacters");
                foreach (var w in project.Wanderers)
                {
                    writer.WriteStartElement("NPCCharacter");
                    writer.WriteAttributeString("id", w.Id);
                    writer.WriteAttributeString("name", w.Name);
                    writer.WriteAttributeString("voice", !string.IsNullOrEmpty(w.Voice) ? w.Voice : (w.IsFemale ? "softspoken" : "earnest"));
                    writer.WriteAttributeString("age", w.Age.ToString());
                    writer.WriteAttributeString("default_group", "Infantry");
                    writer.WriteAttributeString("is_template", "true");
                    writer.WriteAttributeString("is_female", w.IsFemale.ToString().ToLower());
                    writer.WriteAttributeString("is_hero", "false");
                    writer.WriteAttributeString("culture", "Culture." + w.Culture.ToLower());
                    writer.WriteAttributeString("occupation", "Wanderer");

                    // Face - resolve body properties from template or direct values
                    string bodyPropsMin = "";
                    string bodyPropsMax = "";

                    // Check if wanderer uses a body template
                    if (!string.IsNullOrEmpty(w.BodyPropertiesTemplateId))
                    {
                        var bodyTemplate = project.SharedBodyPropertiesTemplates.FirstOrDefault(t => t.Id == w.BodyPropertiesTemplateId);
                        if (bodyTemplate != null)
                        {
                            bodyPropsMin = bodyTemplate.BodyPropertiesString;
                            bodyPropsMax = !string.IsNullOrEmpty(bodyTemplate.BodyPropertiesMaxString)
                                ? bodyTemplate.BodyPropertiesMaxString
                                : bodyTemplate.BodyPropertiesString;
                        }
                    }
                    else
                    {
                        // Use direct values
                        bodyPropsMin = w.BodyPropertiesString;
                        bodyPropsMax = !string.IsNullOrEmpty(w.BodyPropertiesMaxString)
                            ? w.BodyPropertiesMaxString
                            : w.BodyPropertiesString;
                    }

                    writer.WriteStartElement("face");
                    if (!string.IsNullOrEmpty(bodyPropsMin))
                    {
                        // Write BodyProperties element
                        WriteBodyPropertiesElement(writer, "BodyProperties", bodyPropsMin, w.Age);
                        // Write BodyPropertiesMax element
                        WriteBodyPropertiesElement(writer, "BodyPropertiesMax", bodyPropsMax, w.Age);
                    }
                    writer.WriteEndElement();

                    // Traits (from Template)
                    if (!string.IsNullOrEmpty(w.TraitTemplate))
                    {
                        var template = project.SharedTraitTemplates.FirstOrDefault(t => t.Id == w.TraitTemplate);
                        if (template != null && template.Traits.Count > 0)
                        {
                            writer.WriteStartElement("Traits");
                            foreach (var trait in template.Traits)
                            {
                                writer.WriteStartElement("Trait");
                                writer.WriteAttributeString("id", trait.Key);
                                writer.WriteAttributeString("value", trait.Value.ToString());
                                writer.WriteEndElement();
                            }
                            writer.WriteEndElement();
                        }
                    }

                    // Skills
                    if (!string.IsNullOrEmpty(w.SkillTemplate))
                    {
                        // Resolve from Shared Skill Templates
                        string cleanId = w.SkillTemplate;
                        var tmpl = project.SharedSkillTemplates.FirstOrDefault(x => x.Id == cleanId);
                        if (tmpl != null && tmpl.Skills.Count > 0)
                        {
                            writer.WriteStartElement("skills");
                            foreach (var skill in tmpl.Skills)
                            {
                                writer.WriteStartElement("skill");
                                writer.WriteAttributeString("id", skill.Key);
                                writer.WriteAttributeString("value", skill.Value.ToString());
                                writer.WriteEndElement();
                            }
                            writer.WriteEndElement();
                        }
                    }

                    // Equipments Linkage
                    writer.WriteStartElement("Equipments");

                    // Civilian
                    if (w.CivilianTemplateIds.Any())
                    {
                        foreach (var id in w.CivilianTemplateIds)
                        {
                            writer.WriteStartElement("EquipmentSet");
                            writer.WriteAttributeString("id", id);
                            writer.WriteAttributeString("equipmentType", "Civilian");
                            writer.WriteEndElement();
                        }
                    }
                    else
                    {
                        // Default Game Template
                        string defId = GameApiWrapper.DefaultEquipmentTemplateId;
                        if (MBObjectManager.Instance.GetObject<MBEquipmentRoster>(defId) == null)
                        {
                            MessageBox.Show($"Warning: Default Civilian Template '{defId}' not found in game data! Wanderer '{w.Name}' might spawn without equipment.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                        writer.WriteStartElement("EquipmentSet");
                        writer.WriteAttributeString("id", defId);
                        writer.WriteAttributeString("equipmentType", "Civilian");
                        writer.WriteEndElement();
                    }


                    // Battle (Templates)
                    if (w.BattleTemplateIds != null && w.BattleTemplateIds.Any())
                    {
                        foreach (var id in w.BattleTemplateIds)
                        {
                            writer.WriteStartElement("EquipmentSet");
                            writer.WriteAttributeString("id", id);
                            writer.WriteEndElement();
                        }
                    }
                    else
                    {
                        // Default Game Template
                        string defId = GameApiWrapper.DefaultEquipmentTemplateId;
                        if (MBObjectManager.Instance.GetObject<MBEquipmentRoster>(defId) == null)
                        {
                            MessageBox.Show($"Warning: Default Battle Template '{defId}' not found in game data! Wanderer '{w.Name}' might spawn without equipment.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                        writer.WriteStartElement("EquipmentSet");
                        writer.WriteAttributeString("id", defId);
                        writer.WriteEndElement();
                    }

                    writer.WriteEndElement(); // Equipments

                    writer.WriteEndElement(); // NPCCharacter
                }
                writer.WriteEndElement(); // NPCCharacters
            }
        }

        public static void CreateEquipmentXml(string baseDir, WandererProject project)
        {
            string dataDir = Path.Combine(baseDir, "ModuleData");
            if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);

            using (var writer = XmlWriter.Create(Path.Combine(dataDir, "wanderer_equipment.xml"), new XmlWriterSettings { Indent = true }))
            {
                writer.WriteStartElement("EquipmentRosters");

                // Export Shared Templates
                if (project.SharedTemplates != null)
                {
                    foreach (var tmpl in project.SharedTemplates)
                    {
                        WriteEquipmentSet(writer, tmpl.Id, tmpl.Items, tmpl.IsCivilian);
                    }
                }
                writer.WriteEndElement();
            }
        }

        public static void CreateStringsXml(string baseDir, WandererProject project)
        {
            string dataDir = Path.Combine(baseDir, "ModuleData");
            if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);

            // Track all localization strings for the language file (deduplicated by key)
            var localizationStrings = new List<(string id, string text)>();
            var addedLocalizationKeys = new HashSet<string>();

            // Helper: Parse {=Key}Text format and extract key and text
            // Preserves {=!} non-localized placeholders and auto-generates a key for plain text
            (string key, string text) ParseLocalizationString(string input, string autoKeyPrefix)
            {
                if (string.IsNullOrEmpty(input)) return ("!", "");

                // Pattern: {=key}text (supports multiline dialog text)
                var match = System.Text.RegularExpressions.Regex.Match(
                    input,
                    @"^\{=([^}]*)\}(.*)$",
                    System.Text.RegularExpressions.RegexOptions.Singleline);
                if (match.Success)
                {
                    string parsedKey = match.Groups[1].Value;
                    string parsedText = match.Groups[2].Value.Trim();
                    if (string.IsNullOrEmpty(parsedKey))
                    {
                        return (string.IsNullOrEmpty(parsedText) ? "!" : autoKeyPrefix, parsedText);
                    }
                    return (parsedKey, parsedText);
                }

                // Plain text with no localization key - generate one automatically
                string trimmed = input.Trim();
                return (string.IsNullOrEmpty(trimmed) ? "!" : autoKeyPrefix, trimmed);
            }

            string sanitizedModuleId = (project.ModuleId ?? "mod").Replace(".", "_");

            using (var writer = XmlWriter.Create(Path.Combine(dataDir, "wanderer_strings.xml"), new XmlWriterSettings { Indent = true }))
            {
                writer.WriteStartElement("strings");
                foreach (var w in project.Wanderers)
                {
                    void WriteDialogString(string dialogType, string rawText)
                    {
                        string autoKey = $"str_{sanitizedModuleId}_{w.Id}_{dialogType}";
                        var (key, text) = ParseLocalizationString(rawText, autoKey);

                        // Add real localization keys (not {=!} placeholders) to language file
                        if (!string.IsNullOrEmpty(key) && key != "!" && addedLocalizationKeys.Add(key))
                            localizationStrings.Add((key, text));

                        // Write to strings.xml with the full {=key}text format (as game expects)
                        writer.WriteStartElement("string");
                        writer.WriteAttributeString("id", dialogType + "." + w.Id);
                        writer.WriteAttributeString("text", "{=" + key + "}" + text);
                        writer.WriteEndElement();
                    }

                    WriteDialogString("prebackstory", w.Dialogs.Intro);
                    WriteDialogString("backstory_a", w.Dialogs.LifeStory);
                    WriteDialogString("backstory_b", w.Dialogs.LifeStoryB);
                    WriteDialogString("backstory_c", w.Dialogs.LifeStoryC);
                    WriteDialogString("backstory_d", w.Dialogs.Recruitment);
                    WriteDialogString("generic_backstory", w.Dialogs.GenericBackstory);
                    WriteDialogString("response_1", w.Dialogs.Response1);
                    WriteDialogString("response_2", w.Dialogs.Response2);
                }
                writer.WriteEndElement();
            }

            // Generate the language localization file
            CreateLanguageFile(dataDir, localizationStrings);
        }

        /// <summary>
        /// Creates the standard Bannerlord language localization XML file.
        /// </summary>
        private static void CreateLanguageFile(string dataDir, List<(string id, string text)> strings)
        {
            string langDir = Path.Combine(dataDir, "Languages");
            if (!Directory.Exists(langDir)) Directory.CreateDirectory(langDir);

            using (var writer = XmlWriter.Create(Path.Combine(langDir, "std_module_strings_xml.xml"), new XmlWriterSettings { Indent = true }))
            {
                writer.WriteStartElement("base");
                writer.WriteAttributeString("xmlns", "xsi", null, "http://www.w3.org/2001/XMLSchema-instance");
                writer.WriteAttributeString("xmlns", "xsd", null, "http://www.w3.org/2001/XMLSchema");
                writer.WriteAttributeString("type", "string");

                writer.WriteStartElement("tags");
                writer.WriteStartElement("tag");
                writer.WriteAttributeString("language", "English");
                writer.WriteEndElement(); // tag
                writer.WriteEndElement(); // tags

                writer.WriteStartElement("strings");
                foreach (var (id, text) in strings)
                {
                    writer.WriteStartElement("string");
                    writer.WriteAttributeString("id", id);
                    writer.WriteAttributeString("text", text);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement(); // strings

                writer.WriteEndElement(); // base
            }
        }

        private static void WriteEquipmentSet(XmlWriter writer, string id, Dictionary<string, string> equipment, bool civilian)
        {
            writer.WriteStartElement("EquipmentRoster");
            writer.WriteAttributeString("id", id);

            writer.WriteStartElement("EquipmentSet");
            if (civilian) writer.WriteAttributeString("equipmentType", "Civilian");

            foreach (var kvp in equipment)
            {
                if (string.IsNullOrEmpty(kvp.Value)) continue;

                writer.WriteStartElement("Equipment");
                writer.WriteAttributeString("slot", GetXmlSlotName(kvp.Key));
                writer.WriteAttributeString("id", kvp.Value);
                writer.WriteEndElement();
            }
            writer.WriteEndElement(); // EquipmentSet

            writer.WriteEndElement(); // EquipmentRoster
        }

        private static string GetXmlSlotName(string internalKey)
        {
            // Handle integer strings (legacy or direct index)
            if (int.TryParse(internalKey, out int index))
            {
                return GetXmlSlotNameFromIndex(index);
            }

            // Handle Enum names and common variations
            switch (internalKey)
            {
                case "Weapon0":
                case "WeaponItemBeginSlot":
                    return "Item0";
                case "Weapon1":
                    return "Item1";
                case "Weapon2":
                    return "Item2";
                case "Weapon3":
                    return "Item3";
                case "ExtraWeaponSlot":
                    return "Item4";
                case "Head":
                    return "Head";
                case "Body":
                case "Cape":
                case "Gloves":
                case "Leg":
                case "Horse":
                case "HorseHarness":
                    return internalKey;
                default:
                    // If it matches standard XML slot names, return it
                    return internalKey;
            }
        }

        private static string GetXmlSlotNameFromIndex(int index)
        {
            switch (index)
            {
                case 0: return "Item0";
                case 1: return "Item1";
                case 2: return "Item2";
                case 3: return "Item3";
                case 4: return "Item4";
                case 5: return "Head";
                case 6: return "Body";
                case 7: return "Leg";
                case 8: return "Gloves";
                case 9: return "Cape";
                case 10: return "Horse";
                case 11: return "HorseHarness";
                default: return "Item0";
            }
        }

        /// <summary>
        /// Writes a BodyProperties or BodyPropertiesMax XML element with all required attributes.
        /// Parses the body string to extract version, age, weight, build, and key values.
        /// </summary>
        private static void WriteBodyPropertiesElement(XmlWriter writer, string elementName, string bodyPropertiesString, int wandererAge)
        {
            // BodyProperties string format from game: 
            // "<BodyProperties version=\"4\" age=\"22.79\" weight=\"0.5\" build=\"0.5\" key=\"0000040C80004001...\" />"
            // We need to parse this and output individual attributes

            writer.WriteStartElement(elementName);

            // Try to parse the body properties string if it looks like XML
            if (bodyPropertiesString.Trim().StartsWith("<"))
            {
                try
                {
                    // Parse the XML snippet to extract attributes
                    var doc = new System.Xml.XmlDocument();
                    doc.LoadXml(bodyPropertiesString);
                    var root = doc.DocumentElement;

                    if (root != null)
                    {
                        // Copy all attributes from the parsed element
                        foreach (System.Xml.XmlAttribute attr in root.Attributes)
                        {
                            writer.WriteAttributeString(attr.Name, attr.Value);
                        }
                    }
                }
                catch
                {
                    // If parsing fails, write as key with defaults
                    writer.WriteAttributeString("version", "4");
                    writer.WriteAttributeString("age", wandererAge.ToString("F2"));
                    writer.WriteAttributeString("weight", "0.5");
                    writer.WriteAttributeString("build", "0.5");
                    writer.WriteAttributeString("key", bodyPropertiesString);
                }
            }
            else
            {
                // Plain key string - wrap with default attributes
                writer.WriteAttributeString("version", "4");
                writer.WriteAttributeString("age", wandererAge.ToString("F2"));
                writer.WriteAttributeString("weight", "0.5");
                writer.WriteAttributeString("build", "0.5");
                writer.WriteAttributeString("key", bodyPropertiesString);
            }

            writer.WriteEndElement();
        }
    }
}
