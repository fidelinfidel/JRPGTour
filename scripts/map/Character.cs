using System;
using System.Text.Json.Nodes;
using Godot;

namespace JRPGTour;

/// <summary>
/// A grid-moving map character (RPG Maker's Game_CharacterBase + Game_Character + Sprite_Character).
/// Logic runs in fixed 60 Hz frames via <see cref="UpdateFrame"/>, like RPG Maker, so waits and
/// speeds behave the same as in the original game.
/// </summary>
public partial class Character : Node2D
{
    public const int Tile = 32;

    public GameMap Map = null!;
    public int X, Y;
    public float RealX, RealY;
    public int Direction = 2;
    public int MoveSpeed = 4;
    public int MoveFrequency = 6;
    public bool Through, Transparent, DirectionFix, StepAnime;
    public bool WalkAnime = true;
    /// <summary>0 below characters, 1 same as characters, 2 above characters.</summary>
    public int PriorityType = 1;
    public int Opacity = 255;
    public string CharacterName = "";
    public int CharacterIndex;
    public int TileId;
    public int Pattern = 1, OriginalPattern = 1;
    public bool Locked;

    protected int StopCount;
    float _animeCount;
    int _jumpCount, _jumpPeak;
    int _prelockDirection;

    // Move route state
    MoveRouteRunner? _forcedRoute;
    protected MoveRouteRunner? OwnRoute;

    Sprite2D _sprite = null!, _shadow = null!;
    static ImageTexture? _shadowPicture;
    string _loadedGraphic = "\0", _sheet = "";
    int _sheetIndex;

    public override void _Ready()
    {
        _shadow = new Sprite2D { Texture = _shadowPicture ??= DrawShadow(), Position = new Vector2(0, -5) };
        AddChild(_shadow);
        _sprite = new Sprite2D { Centered = false };
        AddChild(_sprite);
        RefreshGraphic();
        SyncPosition();
    }

    // ---------------------------------------------------------------- position & movement

    public bool IsMoving => RealX != X || RealY != Y;
    public bool IsJumping => _jumpCount > 0;
    public bool IsNormalPriority => PriorityType == 1;
    public bool IsRouteForced => _forcedRoute != null;
    public virtual int RealMoveSpeed => MoveSpeed;
    float Distance => MathF.Pow(2, RealMoveSpeed) / 256f;

    public virtual void MoveTo(int x, int y)
    {
        X = x; Y = y;
        RealX = x; RealY = y;
        SyncPosition();
        ResetPhysicsInterpolation();
    }

    public static int XWith(int x, int d) => x + (d == 6 ? 1 : d == 4 ? -1 : 0);
    public static int YWith(int y, int d) => y + (d == 2 ? 1 : d == 8 ? -1 : 0);
    public static int Reverse(int d) => 10 - d;

    public void SetDirection(int d)
    {
        if (!DirectionFix && d != 0) Direction = d;
        StopCount = 0;
    }

    public virtual bool CollidesWithCharacters(int x, int y)
    {
        foreach (var e in Map.EventsAt(x, y))
            if (e != this && !e.Through && e.IsNormalPriority && e.HasPage)
                return true;
        return false;
    }

    public bool CanPass(int x, int y, int d)
    {
        int x2 = XWith(x, d), y2 = YWith(y, d);
        if (!Map.IsValid(x2, y2)) return false;
        if (Through) return true;
        if (!Map.IsPassable(x, y, d)) return false;
        if (!Map.IsPassable(x2, y2, Reverse(d))) return false;
        return !CollidesWithCharacters(x2, y2);
    }

    public bool CanPassDiagonal(int x, int y, int horz, int vert)
    {
        int x2 = XWith(x, horz), y2 = YWith(y, vert);
        return CanPass(x, y, vert) && CanPass(x, y2, horz) || CanPass(x, y, horz) && CanPass(x2, y, vert);
    }

    /// <summary>Returns true if the character actually moved.</summary>
    public bool MoveStraight(int d, bool turnOk = true)
    {
        if (CanPass(X, Y, d))
        {
            SetDirection(d);
            X = XWith(X, d);
            Y = YWith(Y, d);
            RealX = XWith(X, Reverse(d));
            RealY = YWith(Y, Reverse(d));
            IncreaseSteps();
            return true;
        }
        if (turnOk) SetDirection(d);
        CheckEventTriggerTouchFront(d);
        return false;
    }

    public bool MoveDiagonal(int horz, int vert)
    {
        if (CanPassDiagonal(X, Y, horz, vert))
        {
            X = XWith(X, horz);
            Y = YWith(Y, vert);
            RealX = XWith(X, Reverse(horz));
            RealY = YWith(Y, Reverse(vert));
            IncreaseSteps();
        }
        if (Direction == Reverse(horz)) SetDirection(horz);
        if (Direction == Reverse(vert)) SetDirection(vert);
        return !(RealX == X && RealY == Y);
    }

    public void Jump(int dx, int dy)
    {
        if (Math.Abs(dx) > Math.Abs(dy)) { if (dx != 0) SetDirection(dx < 0 ? 4 : 6); }
        else if (dy != 0) SetDirection(dy < 0 ? 8 : 2);
        X += dx; Y += dy;
        int distance = (int)MathF.Round(MathF.Sqrt(dx * dx + dy * dy));
        _jumpPeak = 10 + distance - MoveSpeed;
        _jumpCount = _jumpPeak * 2;
        StopCount = 0;
    }

    protected virtual void IncreaseSteps() => StopCount = 0;
    protected virtual void CheckEventTriggerTouchFront(int d) { }

    public void TurnToward(Character c)
    {
        int sx = X - c.X, sy = Y - c.Y;
        if (Math.Abs(sx) > Math.Abs(sy)) SetDirection(sx > 0 ? 4 : 6);
        else if (sy != 0) SetDirection(sy > 0 ? 8 : 2);
    }

    public void TurnAway(Character c)
    {
        int sx = X - c.X, sy = Y - c.Y;
        if (Math.Abs(sx) > Math.Abs(sy)) SetDirection(sx > 0 ? 6 : 4);
        else if (sy != 0) SetDirection(sy > 0 ? 2 : 8);
    }

    public void MoveToward(Character c)
    {
        int sx = X - c.X, sy = Y - c.Y;
        if (sx == 0 && sy == 0) return;
        int h = sx > 0 ? 4 : 6, v = sy > 0 ? 8 : 2;
        if (Math.Abs(sx) > Math.Abs(sy)) { if (!MoveStraight(h) && sy != 0) MoveStraight(v); }
        else if (!MoveStraight(v) && sx != 0) MoveStraight(h);
    }

    public void MoveAway(Character c)
    {
        int sx = X - c.X, sy = Y - c.Y;
        int h = sx > 0 ? 6 : 4, v = sy > 0 ? 2 : 8;
        if (Math.Abs(sx) > Math.Abs(sy)) { if (!MoveStraight(h) && sy != 0) MoveStraight(v); }
        else if (!MoveStraight(v) && sx != 0) MoveStraight(h);
    }

    public void MoveRandom() => MoveStraight(2 + (int)(GD.Randi() % 4) * 2, false);

    public void Lock()
    {
        if (Locked) return;
        _prelockDirection = Direction;
        TurnToward(Map.Player);
        Locked = true;
    }

    public void Unlock()
    {
        if (!Locked) return;
        Locked = false;
        SetDirection(_prelockDirection);
    }

    // ---------------------------------------------------------------- save / load

    public virtual CharacterSave Capture() => new()
    {
        X = X, Y = Y, Direction = Direction, Opacity = Opacity, Transparent = Transparent, Through = Through,
        CharacterName = CharacterName, CharacterIndex = CharacterIndex, TileId = TileId,
    };

    public virtual void Restore(CharacterSave s)
    {
        MoveTo(s.X, s.Y);
        Direction = s.Direction;
        Opacity = s.Opacity;
        Transparent = s.Transparent;
        Through = s.Through;
        CharacterName = s.CharacterName;
        CharacterIndex = s.CharacterIndex;
        TileId = s.TileId;
        RefreshGraphic();
        SyncPosition();
    }

    // ---------------------------------------------------------------- move routes

    public void ForceMoveRoute(JsonNode route)
    {
        _forcedRoute = new MoveRouteRunner(this, route);
        StopCount = 0;
    }

    // ---------------------------------------------------------------- frame update

    public virtual void UpdateFrame()
    {
        if (IsJumping) UpdateJump();
        else if (IsMoving) UpdateMove();
        else UpdateStop();
        UpdateAnimation();
        SyncPosition();
    }

    void UpdateJump()
    {
        _jumpCount--;
        RealX = (RealX * _jumpCount + X) / (_jumpCount + 1f);
        RealY = (RealY * _jumpCount + Y) / (_jumpCount + 1f);
        if (_jumpCount == 0) { RealX = X; RealY = Y; }
    }

    void UpdateMove()
    {
        float d = Distance;
        if (X < RealX) RealX = MathF.Max(RealX - d, X);
        if (X > RealX) RealX = MathF.Min(RealX + d, X);
        if (Y < RealY) RealY = MathF.Max(RealY - d, Y);
        if (Y > RealY) RealY = MathF.Min(RealY + d, Y);
    }

    protected virtual void UpdateStop()
    {
        if (!Locked) StopCount++;
        if (_forcedRoute != null)
        {
            if (_forcedRoute.Step()) _forcedRoute = null;
        }
        else if (!Locked)
        {
            UpdateSelfMovement();
        }
    }

    protected virtual void UpdateSelfMovement() { }

    void UpdateAnimation()
    {
        if (IsMoving && WalkAnime) _animeCount += 1.5f;
        else if (StepAnime || Pattern != OriginalPattern) _animeCount += 1;
        if (_animeCount > 18 - RealMoveSpeed * 2)
        {
            if (!StepAnime && StopCount > 0) Pattern = OriginalPattern;
            else Pattern = (Pattern + 1) % 4;
            _animeCount = 0;
        }
    }

    // ---------------------------------------------------------------- sprite

    public void SetGraphic(string name, int index)
    {
        TileId = 0;
        CharacterName = name;
        CharacterIndex = index;
        RefreshGraphic();
        SyncPosition(); // the new sheet may have cells of another size
    }

    public void RefreshGraphic()
    {
        if (_sprite == null) return;
        (_sheet, _sheetIndex) = AreaStyle.Sheet(Map, CharacterName, CharacterIndex);
        string key = $"{_sheet}|{_sheetIndex}|{TileId}";
        if (key == _loadedGraphic) return;
        _loadedGraphic = key;
        _sprite.Texture = null;
        _sprite.RegionEnabled = false;
        if (TileId > 0)
        {
            if (Map.TileTexture(TileId, out var tex, out var region))
            {
                _sprite.Texture = tex;
                _sprite.RegionEnabled = true;
                _sprite.RegionRect = region;
                _sprite.Offset = new Vector2(-Tile / 2f, -Tile);
            }
        }
        else if (CharacterName != "")
        {
            _sprite.Texture = Assets.Graphic("Characters", _sheet);
            _sprite.RegionEnabled = true;
        }
    }

    int PatternFrame => Pattern < 3 ? Pattern : 1;
    bool IsObjectCharacter => CharacterName.StartsWith("!") || CharacterName.StartsWith("$!");

    /// <summary>The soft oval under everyone's feet. It stays on the ground when they jump.</summary>
    static ImageTexture DrawShadow()
    {
        var image = Image.CreateEmpty(24, 10, false, Image.Format.Rgba8);
        for (int y = 0; y < 10; y++)
        for (int x = 0; x < 24; x++)
            if (MathF.Pow((x - 11.5f) / 12f, 2) + MathF.Pow((y - 4.5f) / 5f, 2) <= 1) image.SetPixel(x, y, new Color(0.04f, 0.03f, 0.08f, 0.35f));
        return ImageTexture.CreateFromImage(image);
    }

    protected void SyncPosition()
    {
        float jumpHeight = 0;
        if (IsJumping)
        {
            float n = _jumpPeak - _jumpCount;
            jumpHeight = (_jumpPeak * _jumpPeak - n * n) / 2f;
        }
        Position = new Vector2(RealX * Tile + Tile / 2f, RealY * Tile + Tile + (Map?.StairDrop(RealX, RealY) ?? 0));
        ZIndex = PriorityType switch { 0 => 0, 2 => 3, _ => 1 };
        if (_sprite == null) return;
        _sprite.Visible = !Transparent && _sprite.Texture != null;
        _sprite.Modulate = new Color(1, 1, 1, Opacity / 255f);
        _shadow.Visible = _sprite.Visible && IsNormalPriority && TileId == 0 && !IsObjectCharacter;
        _shadow.Modulate = _sprite.Modulate;
        if (TileId > 0 || _sprite.Texture == null)
        {
            _sprite.Position = new Vector2(0, -jumpHeight);
            return;
        }
        var tex = _sprite.Texture;
        bool single = _sheet.Contains('$');
        int cw = tex.GetWidth() / (single ? 3 : 12);
        int ch = tex.GetHeight() / (single ? 4 : 8);
        int n2 = single ? 0 : _sheetIndex;
        int sx = (n2 % 4 * 3 + PatternFrame) * cw;
        int sy = (n2 / 4 * 4 + (Direction - 2) / 2) * ch;
        _sprite.RegionRect = new Rect2(sx, sy, cw, ch);
        int shiftY = IsObjectCharacter ? 0 : 4;
        _sprite.Offset = new Vector2(-cw / 2f, -ch);
        _sprite.Position = new Vector2(0, -shiftY - jumpHeight);
    }
}
