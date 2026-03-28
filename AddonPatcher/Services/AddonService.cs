using Newtonsoft.Json.Linq;
using System.IO.Compression;

namespace AddonPatcher.Services
{
    public class AddonService
    {
        public async Task<(byte[] data, string fileName)> ProcessAddon(IFormFile file)
        {
            using var inputStream = file.OpenReadStream();
            using var inputArchive = new ZipArchive(inputStream, ZipArchiveMode.Read);

            using var outputStream = new MemoryStream();

            using (var outputArchive = new ZipArchive(outputStream, ZipArchiveMode.Create, true))
            {
                foreach (var entry in inputArchive.Entries)
                {
                    var newEntry = outputArchive.CreateEntry(entry.FullName);

                    using var entryStream = entry.Open();
                    using var newEntryStream = newEntry.Open();

                    // 🎯 ONLY process item JSON files
                    if (entry.FullName.Contains("/items/") && entry.FullName.EndsWith(".json"))
                    {
                        using var reader = new StreamReader(entryStream);
                        var text = await reader.ReadToEndAsync();

                        try
                        {
                            var json = JObject.Parse(text);

                            var item = json["minecraft:item"];
                            if (item != null)
                            {
                                var components = item["components"] as JObject;

                                if (components != null)
                                {
                                    bool hasDurability = components["minecraft:durability"] != null;
                                    bool hasDamage = components["minecraft:damage"] != null;

                                    bool isStackOne = false;

                                    if (components.TryGetValue("minecraft:max_stack_size", out var stackToken))
                                    {
                                        if (stackToken.Type == JTokenType.Integer)
                                            isStackOne = stackToken.Value<int>() == 1;
                                        else if (stackToken.Type == JTokenType.Object && stackToken["value"] != null)
                                            isStackOne = stackToken["value"].Value<int>() == 1;
                                    }
                                    else
                                    {
                                        isStackOne = true;
                                    }

                                    if (hasDurability && hasDamage && isStackOne)
                                    {
                                        if (components["minecraft:use_modifiers"] == null)
                                        {
                                            components["minecraft:use_modifiers"] = new JObject
                                            {
                                                ["use_duration"] = 9999,
                                                ["movement_modifier"] = 0.35
                                            };

                                            text = json.ToString();
                                        }
                                    }
                                }
                            }
                        }
                        catch
                        {
                            // fallback: keep original if parsing fails
                        }

                        using var writer = new StreamWriter(newEntryStream);
                        await writer.WriteAsync(text);
                    }
                    else
                    {
                        // ✅ Copy all other files unchanged
                        await entryStream.CopyToAsync(newEntryStream);
                    }
                }
            }

            var ext = Path.GetExtension(file.FileName).ToLower();
            var outputExt = ext == ".mcpack" ? ".mcpack" : ".mcaddon";

            var outputFileName = Path.GetFileNameWithoutExtension(file.FileName) + "_patched" + outputExt;

            return (outputStream.ToArray(), outputFileName);
        }

        //private void ProcessJsonFiles(string rootPath)
        //{
        //    var files = Directory.GetFiles(rootPath, "*.json", SearchOption.AllDirectories);

        //    foreach (var filePath in files)
        //    {
        //        try
        //        {
        //            var text = File.ReadAllText(filePath);
        //            var json = JObject.Parse(text);

        //            var item = json["minecraft:item"];
        //            if (item == null) continue;

        //            var components = item["components"] as JObject;
        //            if (components == null) continue;

        //            // ✅ Check required components
        //            bool hasDurability = components["minecraft:durability"] != null;
        //            bool hasDamage = components["minecraft:damage"] != null;

        //            // ✅ Robust stack size check
        //            bool isStackOne = false;

        //            if (components.TryGetValue("minecraft:max_stack_size", out var stackToken))
        //            {
        //                if (stackToken.Type == JTokenType.Integer)
        //                {
        //                    isStackOne = stackToken.Value<int>() == 1;
        //                }
        //                else if (stackToken.Type == JTokenType.Object && stackToken["value"] != null)
        //                {
        //                    isStackOne = stackToken["value"].Value<int>() == 1;
        //                }
        //            }
        //            else
        //            {
        //                // Optional fallback: treat missing as stackable (or set to false if strict)
        //                isStackOne = true;
        //            }

        //            // 🎯 FINAL CONDITION
        //            if (hasDurability && hasDamage && isStackOne)
        //            {
        //                bool modified = false;

        //                // ❗ Don't overwrite if already exists
        //                if (components["minecraft:use_modifiers"] == null)
        //                {
        //                    components["minecraft:use_modifiers"] = new JObject
        //                    {
        //                        ["use_duration"] = 9999,
        //                        ["movement_modifier"] = 0.35
        //                    };

        //                    modified = true;
        //                }

        //                // ✅ Only write if changed
        //                if (modified)
        //                {
        //                    File.WriteAllText(filePath, json.ToString());
        //                }
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            // 🔥 Optional debug (VERY useful)
        //            Console.WriteLine($"Error processing {filePath}: {ex.Message}");
        //        }
        //    }
        //}
    }
}
