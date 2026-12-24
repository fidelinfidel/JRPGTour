using System;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The Miza_Waltz quit gag (doc: Menus and screens). Every way of quitting from inside the game (Game End's
/// To Title and Shutdown, the title screen's Shutdown) shows Miza_Waltz's request to wear the Mimikyu
/// hat, with Yes / No under it. Neither answer quits: the player goes back to the menu.
/// Only closing the window ends the game.
/// </summary>
public partial class QuitPrompt : CanvasLayer
{
    const int W = 544, H = 416, Line = 24, P = RmWindow.Padding, BoxW = 440;
    static int _last = -1;
    static readonly Random Rng = new();

    readonly string _text;

    QuitPrompt(string text)
    {
        _text = text;
        Layer = 45;
    }

    /// <summary>The index of the next request: random, but never the same as the last one shown.</summary>
    public static int NextIndex(int count)
    {
        if (count <= 0) return -1;
        int i = count == 1 ? 0 : Rng.Next(count - 1);
        if (count > 1 && i >= _last && _last >= 0) i++; // skip over the last one
        return _last = i;
    }

    /// <summary>Shows a request and waits for Yes or No (or Cancel). Returns the answer: 0 Yes, 1 No, -1 Cancel.</summary>
    public static async Task<int> Ask(Main main)
    {
        PlaythroughStats.Add(PlaythroughStats.Quits);
        var requests = Database.I.System.QuitRequests;
        int i = NextIndex(requests.Length);
        var prompt = new QuitPrompt(i >= 0 ? requests[i] : "");
        main.AddChild(prompt);
        int answer = await prompt.Run(main);
        prompt.QueueFree();
        return answer;
    }

    async Task<int> Run(Main main)
    {
        var lines = TextBox.Wrap(_text, BoxW - P * 2 - 8);
        int count = Math.Clamp(lines.Count, 1, 3);
        var box = new RmWindow { Size = new Vector2(BoxW, count * Line + P * 2) };
        var choice = new CommandWindow(new[] { "Yes", "No" }, 120);
        float top = (H - box.Size.Y - choice.Size.Y) / 2;
        box.Position = new Vector2((W - BoxW) / 2, top);
        choice.Position = new Vector2((W - choice.Size.X) / 2, top + box.Size.Y);
        var text = new TextBox(new Vector2(BoxW - P * 2 - 8, count * Line)) { MaxLines = count, Position = new Vector2(P + 4, P - 2) };
        box.AddChild(text);
        text.Text = _text;
        AddChild(box);
        AddChild(choice);
        return await choice.Select(main);
    }
}
