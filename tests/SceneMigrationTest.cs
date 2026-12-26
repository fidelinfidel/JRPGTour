using System.Collections.Generic;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using DialogueManagerRuntime;
using Godot;

namespace JRPGTour;

/// <summary>
/// Checks the migrated scenes word for word: every message in tools/migration/expected_lines.json (the
/// original RPG Maker messages, see check_originals.py) must come out of its .dialogue scene exactly the
/// same once the game turns it into what the message window shows: same text and text codes, same name
/// box, face, window position, background, choices and cancel behaviour.
/// Run: Godot --headless --path . res://tests/scene_migration_test.tscn  (exit code 0 = pass)
/// </summary>
public partial class SceneMigrationTest : Node
{
    /// <summary>Scenes that go on after the original words, and by how many messages.</summary>
    static readonly Dictionary<string, int> GoesOn = new() { ["jrpg_town~JRPGTownBar_Oak_p0"] = 3 };

    public override async void _Ready()
    {
        GameState.I.NewGame();
        var expectedAll = JsonNode.Parse(FileAccess.GetFileAsString("res://tools/migration/expected_lines.json"))!.AsObject();
        int checkedCount = 0, failed = 0, rawDiffs = 0;
        var states = new Godot.Collections.Array<Variant> { GameApi.I };

        foreach (var file in expectedAll.Select(kv => kv.Key.Split('~')[0]).Distinct())
        {
            var resource = GD.Load<Resource>($"res://dialogue/{file}.dialogue");
            var lines = resource.Get("lines").AsGodotDictionary();
            var cues = resource.Get("cues").AsGodotDictionary();
            var cueStarts = cues.Values.Select(v => int.Parse(v.AsString())).OrderBy(x => x).ToList();
            var cueOf = cues.ToDictionary(kv => kv.Key.AsString(), kv => int.Parse(kv.Value.AsString()));

            foreach (var (key, node) in expectedAll.Where(kv => kv.Key.StartsWith(file + "~")))
            {
                string title = key.Split('~')[1];
                var expected = node!.AsArray();
                if (!cueOf.TryGetValue(title, out int start)) { Fail($"{key}: title missing"); continue; }
                int end = cueStarts.FirstOrDefault(s => s > start, int.MaxValue);
                var ids = lines.Keys.Select(k => k.AsString())
                    .Where(id => int.TryParse(id, out int n) && n >= start && n < end
                        && lines[id].AsGodotDictionary()["type"].AsString() == "dialogue")
                    .OrderBy(int.Parse).ToList();
                int wanted = expected.Count + GoesOn.GetValueOrDefault(key);
                if (ids.Count != wanted) { Fail($"{key}: {ids.Count} lines, expected {wanted}"); continue; }

                for (int i = 0; i < expected.Count; i++)
                {
                    var e = expected[i]!.AsObject();
                    var line = await DialogueManager.GetNextDialogueLine(resource, ids[i], states);
                    var got = SceneLine.From(line);
                    string where = $"{key} message {i + 1}";
                    checkedCount++;
                    string want = e["text"]!.GetValue<string>();
                    if (Render(got.Text) != Render(want))
                        Fail($"{where}: text differs\n    original: {Show(want)}\n    migrated: {Show(got.Text)}");
                    else if (got.Text != want) { rawDiffs++; GD.Print($"NOTE {where}: same on screen, written differently\n    original: {Show(want)}\n    migrated: {Show(got.Text)}"); }
                    if (got.Face != e["face"]!.GetValue<string>() || got.FaceIndex != e["face_index"]!.GetValue<int>())
                        Fail($"{where}: face {got.Face}:{got.FaceIndex}, expected {e["face"]}:{e["face_index"]}");
                    if (got.Background != e["background"]!.GetValue<int>()) Fail($"{where}: background {got.Background}");
                    if (got.Position != e["position"]!.GetValue<int>()) Fail($"{where}: position {got.Position}");
                    var wantChoices = e["choices"]?.AsArray().Select(c => c!.GetValue<string>()).ToArray() ?? [];
                    if (!got.Choices.SequenceEqual(wantChoices))
                        Fail($"{where}: choices [{string.Join(" | ", got.Choices)}], expected [{string.Join(" | ", wantChoices)}]");
                    // Every line of text has to fit in the window, as it did in RPG Maker (520 pixels wide,
                    // less 112 for a face).
                    int room = 520 - (got.Face != "" ? 112 : 0);
                    foreach (string row in MessageBox.Convert(got.Text).bbcode.Split('\n'))
                    {
                        // Icons (\I[n]) are 24 pixels each; other BBCode tags take no room.
                        int icons = System.Text.RegularExpressions.Regex.Matches(row, @"\[img[^\]]*\].*?\[/img\]").Count;
                        string plain = System.Text.RegularExpressions.Regex.Replace(row, @"\[img[^\]]*\].*?\[/img\]", "");
                        plain = System.Text.RegularExpressions.Regex.Replace(plain, @"\[.*?\]", "").TrimEnd(); // trailing spaces don't show
                        float width = RmWindow.MessageFont.GetStringSize(plain, HorizontalAlignment.Left, -1, RmWindow.MessageFontSize).X + icons * 24;
                        if (width > room - 4) Fail($"{where}: \"{plain}\" is {width:0} pixels wide, the window has {room - 4}");
                    }
                    int wantCancel = e["cancel"]?.GetValue<int>() ?? 0;
                    if (wantChoices.Length > 0 && got.CancelType != wantCancel) Fail($"{where}: cancel {got.CancelType}, expected {wantCancel}");
                }
            }
        }

        GD.Print($"{checkedCount} messages checked, {failed} problems, {rawDiffs} written differently but shown the same");
        GD.Print(failed == 0 ? "ALL PASSED" : "FAILED");
        GetTree().Quit(failed == 0 ? 0 : 1);

        void Fail(string what) { failed++; GD.Print("FAIL " + what); }
    }

    static string Render(string text)
    {
        var (bbcode, controls, name, right) = MessageBox.Convert(text);
        var codes = string.Join(";", controls.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}:{new string(kv.Value.ToArray())}"));
        return $"{name}|{right}|{bbcode}|{codes}";
    }

    static string Show(string s) => "\"" + s.Replace("\n", "⏎") + "\"";
}
