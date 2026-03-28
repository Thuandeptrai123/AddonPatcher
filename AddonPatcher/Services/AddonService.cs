using Newtonsoft.Json.Linq;
using System.IO.Compression;

namespace AddonPatcher.Services
{
    public class AddonService
    {
        public async Task<(byte[] data, string fileName)> ProcessAddon(IFormFile file)
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempRoot);

            var uploadPath = Path.Combine(tempRoot, file.FileName);

            using (var stream = new FileStream(uploadPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var extractPath = Path.Combine(tempRoot, "extracted");
            ZipFile.ExtractToDirectory(uploadPath, extractPath);

            ProcessJsonFiles(extractPath);

            var ext = Path.GetExtension(file.FileName).ToLower();
            var outputExt = ext == ".mcpack" ? ".mcpack" : ".mcaddon";

            var outputFileName = Path.GetFileNameWithoutExtension(file.FileName) + "_patched" + outputExt;
            var outputPath = Path.Combine(tempRoot, outputFileName);

            using (var archive = ZipFile.Open(outputPath, ZipArchiveMode.Create))
            {
                var files = Directory.GetFiles(extractPath, "*", SearchOption.AllDirectories);

                foreach (var filePath in files)
                {
                    var relativePath = Path.GetRelativePath(extractPath, filePath);
                    archive.CreateEntryFromFile(filePath, relativePath);
                }
            }

            var bytes = await File.ReadAllBytesAsync(outputPath);

            Directory.Delete(tempRoot, true);

            return (bytes, outputFileName);
        }

        private void ProcessJsonFiles(string rootPath)
        {
            var files = Directory.GetFiles(rootPath, "*.json", SearchOption.AllDirectories);

            foreach (var filePath in files)
            {
                try
                {
                    var text = File.ReadAllText(filePath);
                    var json = JObject.Parse(text);

                    var item = json["minecraft:item"];
                    if (item == null) continue;

                    var components = item["components"] as JObject;
                    if (components == null) continue;

                    // ✅ Check required components
                    bool hasDurability = components["minecraft:durability"] != null;
                    bool hasDamage = components["minecraft:damage"] != null;

                    // ✅ Robust stack size check
                    bool isStackOne = false;

                    if (components.TryGetValue("minecraft:max_stack_size", out var stackToken))
                    {
                        if (stackToken.Type == JTokenType.Integer)
                        {
                            isStackOne = stackToken.Value<int>() == 1;
                        }
                        else if (stackToken.Type == JTokenType.Object && stackToken["value"] != null)
                        {
                            isStackOne = stackToken["value"].Value<int>() == 1;
                        }
                    }
                    else
                    {
                        // Optional fallback: treat missing as stackable (or set to false if strict)
                        isStackOne = true;
                    }

                    // 🎯 FINAL CONDITION
                    if (hasDurability && hasDamage && isStackOne)
                    {
                        bool modified = false;

                        // ❗ Don't overwrite if already exists
                        if (components["minecraft:use_modifiers"] == null)
                        {
                            components["minecraft:use_modifiers"] = new JObject
                            {
                                ["use_duration"] = 9999,
                                ["movement_modifier"] = 0.35
                            };

                            modified = true;
                        }

                        // ✅ Only write if changed
                        if (modified)
                        {
                            File.WriteAllText(filePath, json.ToString());
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 🔥 Optional debug (VERY useful)
                    Console.WriteLine($"Error processing {filePath}: {ex.Message}");
                }
            }
        }
    }
}
