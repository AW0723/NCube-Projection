using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

/// <summary>Preserves the website's tab title and icon when Unity regenerates the Web build.</summary>
public static class WebBuildBranding
{
    private const string Title = "<title>N-Cube | Interactive Explorer</title>";
    private const string IconLink = "<link rel=\"icon\" type=\"image/svg+xml\" href=\"TemplateData/favicon.svg\">";

    [PostProcessBuild(1000)]
    public static void OnPostprocessBuild(BuildTarget target, string outputPath)
    {
        if (target != BuildTarget.WebGL) { return; }

        string indexPath = Path.Combine(outputPath, "index.html");
        string html = File.ReadAllText(indexPath);
        Match headEnd = Regex.Match(html, @"[ \t]*</head\s*>", RegexOptions.IgnoreCase);
        if (!headEnd.Success)
        {
            throw new InvalidDataException("The Web build's index.html has no closing head element.");
        }

        // Limit edits to the head so the generated loader and canvas stay intact.
        string newline = html.Contains("\r\n") ? "\r\n" : "\n";
        string head = html.Substring(0, headEnd.Index);
        Regex titlePattern = new Regex(@"<title\b[^>]*>.*?</title\s*>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        head = titlePattern.IsMatch(head)
            ? titlePattern.Replace(head, Title)
            : head + "    " + Title + newline;

        Regex iconPattern = new Regex(@"<link\b[^>]*\brel\s*=\s*[""'](?:shortcut\s+)?icon[""'][^>]*>",
            RegexOptions.IgnoreCase);
        head = iconPattern.IsMatch(head)
            ? iconPattern.Replace(head, IconLink)
            : head + "    " + IconLink + newline;

        string iconDirectory = Path.Combine(outputPath, "TemplateData");
        Directory.CreateDirectory(iconDirectory);
        File.Copy(Path.Combine(Application.dataPath, "Editor", "WebBranding", "favicon.svg"),
            Path.Combine(iconDirectory, "favicon.svg"), true);
        File.WriteAllText(indexPath, head + html.Substring(headEnd.Index), new UTF8Encoding(false));
    }
}
