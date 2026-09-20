using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dnt.Commands.Infrastructure;
using NConsole;
using Newtonsoft.Json;

namespace Dnt.Commands.Packages.Switcher
{
    public class ReferenceSwitcherConfiguration
    {
        [JsonIgnore]
        internal string Path { get; set; }

        [JsonProperty("solution")]
        public string Solution { get; set; }

        [JsonProperty("solutionFolder")]
        public string SolutionFolder { get; set; }

        [JsonProperty("mappings", Required = Required.Always)]
        [JsonConverter(typeof(SingleOrArrayConverter))]
        public Dictionary<string, List<string>> Mappings { get; set; }

        [JsonProperty("restore", NullValueHandling = NullValueHandling.Ignore)]
        public List<RestoreProjectInformation> Restore { get; set; } = new List<RestoreProjectInformation>();

        [JsonIgnore]
        public string ActualSolution => PathUtilities.ToAbsolutePath(Solution, System.IO.Path.GetDirectoryName(Path));

        [JsonProperty("removeProjects", NullValueHandling = NullValueHandling.Ignore)]
        public bool RemoveProjects { get; set; } = true;

        public string GetActualPath(string path)
        {
            return PathUtilities.ToAbsolutePath(path, System.IO.Path.GetDirectoryName(Path));
        }

        public static ReferenceSwitcherConfiguration Load(string fileName, IConsoleHost host)
        {
            if (!File.Exists(fileName))
            {
                host.WriteError($"File '{fileName}' not found.");
                return null;
            }

            try
            {
                var c = JsonConvert.DeserializeObject<ReferenceSwitcherConfiguration>(File.ReadAllText(fileName));
                c.Path = PathUtilities.ToAbsolutePath(fileName, Directory.GetCurrentDirectory());
                return c;
            }
            catch (JsonSerializationException e)
            {
                throw new ArgumentException(e.Message);
            }
        }

        public void Save()
        {
            var json = JsonConvert.SerializeObject(this, Formatting.Indented);
            json = IncludeExistingComments(json);
            File.WriteAllText(Path, json);
        }
        
        /// <summary>
        /// Includes comments from an existing configuration file.
        /// Any lines before and after the json block are included. Lines within the json block are not.
        /// </summary>
        /// <returns>The JSON string with included comments</returns>
        private string IncludeExistingComments(string json)
        {
            if (!File.Exists(Path))
            {
                return json;
            }

            List<string> jsonLines = json.Split(new[] { Environment.NewLine }, StringSplitOptions.None).ToList();
            List<string> existingJsonLines = File.ReadAllLines(Path).ToList();

            int jsonStartIndex = existingJsonLines.FindIndex(line => line.Trim().StartsWith("{"));
            int jsonEndIndex = existingJsonLines.FindLastIndex(line => line.Trim().StartsWith("}"));

            if (jsonStartIndex == -1 && jsonEndIndex == -1)
            {
                return json;
            }

            jsonLines.InsertRange(0, existingJsonLines.Take(jsonStartIndex));
            jsonLines.AddRange(existingJsonLines.Skip(jsonEndIndex + 1));

            return string.Join(Environment.NewLine, jsonLines);
        }
    }
}