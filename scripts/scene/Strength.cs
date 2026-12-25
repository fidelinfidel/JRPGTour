using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace JRPGTour;

/// <summary>
/// The commands of the Strength gag (dialogue/gym.dialogue): Crono and the boulder on the world map. Crono is a follower
/// there, so an unseen event, BoulderCrono, plays him while the follower is out of sight.
/// </summary>
public partial class GameApi
{
    /// <summary>One of $!Boulder's twelve pictures: its row (standing, falling, landed, with Crono) and column.</summary>
    static void Picture(Character c, int row, int column)
    {
        c.Direction = new[] { 2, 4, 6, 8 }[row];
        c.Pattern = c.OriginalPattern = column;
    }

    static PartyFollower? CronoFollower() => M.Map?.Followers.FirstOrDefault(f => f.CharacterName == "$Crono");

    /// <summary>Swaps the follower behind Cracen for the event that plays him, on the same spot.</summary>
    MapEvent? CronoOut()
    {
        if (Who("BoulderCrono") is not MapEvent crono) return null;
        var map = M.Map!;
        var follower = CronoFollower();
        crono.MoveTo(follower?.X ?? map.Player.X, follower?.Y ?? map.Player.Y);
        crono.SetDirection(follower?.Direction ?? map.Player.Direction);
        crono.Transparent = false;
        crono.SetGraphic("$Crono", 0);
        if (follower != null) follower.Out = true;
        return crono;
    }

    /// <summary>The event is only a stand-in: unseen, it mustn't block the road.</summary>
    static void PutAway(Character crono)
    {
        crono.SetGraphic("", 0);
        crono.PriorityType = 1;
        crono.Through = true;
    }

    /// <summary>Crono comes out from behind Cracen to a free tile next to the boulder.</summary>
    public async Task CronoStepsUp()
    {
        Cmd();
        if (Who("Boulder") is not { } boulder || CronoOut() is not { } crono) return;
        var map = M.Map!;
        await Walk("BoulderCrono", map.FindPath(crono, crono.X, crono.Y, (x, y) =>
            Mathf.Abs(x - boulder.X) + Mathf.Abs(y - boulder.Y) == 1 && (x, y) != (map.Player.X, map.Player.Y)), 4);
        crono.TurnToward(boulder);
    }

    /// <summary>He goes back in line behind Cracen.</summary>
    public async Task CronoReturns()
    {
        Cmd();
        if (Who("BoulderCrono") is not { } crono) return;
        var follower = CronoFollower();
        int x = follower?.X ?? M.Map!.Player.X, y = follower?.Y ?? M.Map!.Player.Y;
        await Walk("BoulderCrono", M.Map!.FindPath(crono, crono.X, crono.Y, (px, py) => px == x && py == y), 4);
        PutAway(crono);
        if (follower != null) follower.Out = false;
    }

    /// <summary>Crono steps up onto the grass, passes left behind Cracen, and slips in behind the boulder, out of sight.
    /// (Right above the boulder is mountain, so he cuts the corner.)</summary>
    public async Task CronoGoesBehind()
    {
        Cmd();
        if (Who("Boulder") is not { } boulder || CronoOut() is not { } crono) return;
        int side = Mathf.Max(crono.X, boulder.X + 2); // up first, so he goes round Cracen and not through
        foreach (int to in new[] { side, boulder.X + 1 })
            await Walk("BoulderCrono", M.Map!.FindPath(crono, crono.X, crono.Y, (x, y) => (x, y) == (to, boulder.Y - 1)), 4);
        crono.PriorityType = 0; // under Cracen's and the boulder's pictures from here on
        crono.Through = true;
        crono.MoveDiagonal(4, 2);
        while (crono.IsMoving) await M.NextFrame();
        PutAway(crono);
    }

    /// <summary>It wobbles and tips over: it was a round cardboard box on its side, and it lands open end up.</summary>
    public async Task BoulderTips()
    {
        Cmd();
        if (Who("Boulder") is not { } boulder) return;
        PlaySound("Equip1", 80);
        foreach (int lean in new[] { 1, 2, 1, 2, 1, 0 }) { Picture(boulder, 0, lean); await Frames60(8); }
        await Frames60(40);
        PlaySound("Evasion1", 80);
        for (int i = 0; i < 3; i++) { Picture(boulder, 1, i); await Frames60(8); }
        PlaySound("Blow2", 70, 130);
        Picture(boulder, 2, 0);
        await Frames60(6);
        Picture(boulder, 2, 1);
        await Frames60(50);
    }

    /// <summary>His head pokes out of the box.</summary>
    public async Task CronoPeeks()
    {
        Cmd();
        if (Who("Boulder") is not { } boulder) return;
        Picture(boulder, 3, 0);
        await Frames60(40);
        Picture(boulder, 3, 1);
        PlaySound("Crono_Meow1");
        await Frames60(60);
    }

    /// <summary>Cracen takes the box, cat and all. Crono is back behind him the next time the map is loaded.</summary>
    public async Task PickUpBox()
    {
        Cmd();
        if (Who("Boulder") is not { } boulder) return;
        Picture(boulder, 3, 0);
        M.Map!.Player.TurnToward(boulder);
        for (int i = 15; i >= 0; i--) { boulder.Opacity = 255 * i / 15; await M.NextFrame(); }
    }

    /// <summary>The gym leader's battle (GymBattle). It can't be lost.</summary>
    public Task GymBattle() { Cmd(); return M.RunGymBattle(); }
}
