using System.Collections.Generic;
using Godot;

namespace JRPGTour;

/// <summary>
/// Text wrapped at word breaks into lines exactly 24 px apart, as RPG Maker's windows draw them. (A wrapping
/// Label uses the font's own, taller line height, which pushes a second line into the window border.)
/// Lines past MaxLines are dropped.
/// </summary>
public partial class TextBox : Control
{
    const int LineHeight = 24;
    public int MaxLines = 2;
    string _text = "";

    public TextBox(Vector2 size)
    {
        Size = size;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public string Text
    {
        get => _text;
        set
        {
            if (value == _text) return;
            _text = value;
            foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
            var lines = Wrap(value, Size.X);
            for (int i = 0; i < lines.Count && i < MaxLines; i++)
            {
                var l = RmWindow.MakeLabel(lines[i]);
                l.Position = new Vector2(0, i * LineHeight);
                AddChild(l);
            }
        }
    }

    /// <summary>The lines a text breaks into at this width.</summary>
    internal static List<string> Wrap(string text, float width)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.Replace("\r", "").Split('\n'))
        {
            string line = "";
            foreach (var word in paragraph.Split(' '))
            {
                string tryLine = line == "" ? word : line + " " + word;
                if (line != "" && Width(tryLine) > width) { lines.Add(line); line = word; }
                else line = tryLine;
            }
            lines.Add(line);
        }
        return lines;
    }

    static float Width(string s) => RmWindow.Font.GetStringSize(s, HorizontalAlignment.Left, -1, RmWindow.FontSize).X;
}
