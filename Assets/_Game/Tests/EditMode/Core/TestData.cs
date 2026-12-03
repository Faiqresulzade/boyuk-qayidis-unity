// Locates data/export (the Faz 1 export) from Unity (project root = current directory) and from dotnet test
// (bin/... folder inside tools/dotnet) by walking up the directory tree.
using System;
using System.IO;
using Newtonsoft.Json.Linq;

namespace BQ.Tests
{
    public static class TestData
    {
        static string _root;

        public static string Root
        {
            get
            {
                if (_root != null) return _root;
                foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                {
                    var d = new DirectoryInfo(start);
                    while (d != null)
                    {
                        var p = Path.Combine(d.FullName, "data", "export");
                        if (Directory.Exists(p)) return _root = p;
                        d = d.Parent;
                    }
                }
                throw new DirectoryNotFoundException("data/export not found above " + Directory.GetCurrentDirectory());
            }
        }

        public static string Path_(string rel) => Path.Combine(Root, rel.Replace('/', Path.DirectorySeparatorChar));

        public static JToken Json(string rel) => JToken.Parse(File.ReadAllText(Path_(rel)));
    }
}
