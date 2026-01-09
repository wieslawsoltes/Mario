using System.Numerics;

namespace GameEngine.Core;

/// <summary>
/// Represents a 2D vector with additional utility methods for game development.
/// </summary>
public struct Vector2D : IEquatable<Vector2D>
{
    public float X;
    public float Y;

    public static readonly Vector2D Zero = new(0, 0);
    public static readonly Vector2D One = new(1, 1);
    public static readonly Vector2D UnitX = new(1, 0);
    public static readonly Vector2D UnitY = new(0, 1);
    public static readonly Vector2D Up = new(0, -1);
    public static readonly Vector2D Down = new(0, 1);
    public static readonly Vector2D Left = new(-1, 0);
    public static readonly Vector2D Right = new(1, 0);

    public Vector2D(float x, float y)
    {
        X = x;
        Y = y;
    }

    public Vector2D(float value)
    {
        X = value;
        Y = value;
    }

    public readonly float Length() => MathF.Sqrt(X * X + Y * Y);
    
    public readonly float LengthSquared() => X * X + Y * Y;

    public readonly Vector2D Normalized()
    {
        float length = Length();
        if (length > 0)
            return new Vector2D(X / length, Y / length);
        return Zero;
    }

    public void Normalize()
    {
        float length = Length();
        if (length > 0)
        {
            X /= length;
            Y /= length;
        }
    }

    public static float Dot(Vector2D a, Vector2D b) => a.X * b.X + a.Y * b.Y;

    public static float Cross(Vector2D a, Vector2D b) => a.X * b.Y - a.Y * b.X;

    public static float Distance(Vector2D a, Vector2D b) => (a - b).Length();

    public static float DistanceSquared(Vector2D a, Vector2D b) => (a - b).LengthSquared();

    public static Vector2D Lerp(Vector2D a, Vector2D b, float t)
    {
        return new Vector2D(
            a.X + (b.X - a.X) * t,
            a.Y + (b.Y - a.Y) * t
        );
    }

    public static Vector2D MoveTowards(Vector2D current, Vector2D target, float maxDistance)
    {
        Vector2D direction = target - current;
        float distance = direction.Length();
        
        if (distance <= maxDistance || distance == 0)
            return target;
            
        return current + direction / distance * maxDistance;
    }

    public static Vector2D Clamp(Vector2D value, Vector2D min, Vector2D max)
    {
        return new Vector2D(
            Math.Clamp(value.X, min.X, max.X),
            Math.Clamp(value.Y, min.Y, max.Y)
        );
    }

    public static Vector2D Min(Vector2D a, Vector2D b)
    {
        return new Vector2D(MathF.Min(a.X, b.X), MathF.Min(a.Y, b.Y));
    }

    public static Vector2D Max(Vector2D a, Vector2D b)
    {
        return new Vector2D(MathF.Max(a.X, b.X), MathF.Max(a.Y, b.Y));
    }

    public static Vector2D Abs(Vector2D value)
    {
        return new Vector2D(MathF.Abs(value.X), MathF.Abs(value.Y));
    }

    public static Vector2D Floor(Vector2D value)
    {
        return new Vector2D(MathF.Floor(value.X), MathF.Floor(value.Y));
    }

    public static Vector2D Ceiling(Vector2D value)
    {
        return new Vector2D(MathF.Ceiling(value.X), MathF.Ceiling(value.Y));
    }

    public static Vector2D Round(Vector2D value)
    {
        return new Vector2D(MathF.Round(value.X), MathF.Round(value.Y));
    }

    public static Vector2D Reflect(Vector2D vector, Vector2D normal)
    {
        return vector - 2 * Dot(vector, normal) * normal;
    }

    public static Vector2D Perpendicular(Vector2D value)
    {
        return new Vector2D(-value.Y, value.X);
    }

    public readonly float Angle() => MathF.Atan2(Y, X);

    public static Vector2D FromAngle(float angle)
    {
        return new Vector2D(MathF.Cos(angle), MathF.Sin(angle));
    }

    public static Vector2D operator +(Vector2D a, Vector2D b) => new(a.X + b.X, a.Y + b.Y);
    public static Vector2D operator -(Vector2D a, Vector2D b) => new(a.X - b.X, a.Y - b.Y);
    public static Vector2D operator *(Vector2D a, Vector2D b) => new(a.X * b.X, a.Y * b.Y);
    public static Vector2D operator /(Vector2D a, Vector2D b) => new(a.X / b.X, a.Y / b.Y);
    public static Vector2D operator *(Vector2D a, float scalar) => new(a.X * scalar, a.Y * scalar);
    public static Vector2D operator *(float scalar, Vector2D a) => new(a.X * scalar, a.Y * scalar);
    public static Vector2D operator /(Vector2D a, float scalar) => new(a.X / scalar, a.Y / scalar);
    public static Vector2D operator -(Vector2D a) => new(-a.X, -a.Y);
    
    public static bool operator ==(Vector2D a, Vector2D b) => a.Equals(b);
    public static bool operator !=(Vector2D a, Vector2D b) => !a.Equals(b);

    public readonly bool Equals(Vector2D other) => X == other.X && Y == other.Y;
    
    public override readonly bool Equals(object? obj) => obj is Vector2D other && Equals(other);
    
    public override readonly int GetHashCode() => HashCode.Combine(X, Y);

    public override readonly string ToString() => $"({X}, {Y})";

    // Implicit conversion to/from System.Numerics.Vector2
    public static implicit operator Vector2(Vector2D v) => new(v.X, v.Y);
    public static implicit operator Vector2D(Vector2 v) => new(v.X, v.Y);
}

/// <summary>
/// Represents an axis-aligned bounding box (rectangle).
/// </summary>
public struct RectangleF : IEquatable<RectangleF>
{
    public float X;
    public float Y;
    public float Width;
    public float Height;

    public RectangleF(float x, float y, float width, float height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public RectangleF(Vector2D position, Vector2D size)
    {
        X = position.X;
        Y = position.Y;
        Width = size.X;
        Height = size.Y;
    }

    public readonly float Left => X;
    public readonly float Top => Y;
    public readonly float Right => X + Width;
    public readonly float Bottom => Y + Height;

    public readonly Vector2D Position => new(X, Y);
    public readonly Vector2D Size => new(Width, Height);
    public readonly Vector2D Center => new(X + Width / 2, Y + Height / 2);

    public readonly Vector2D TopLeft => new(X, Y);
    public readonly Vector2D TopRight => new(Right, Y);
    public readonly Vector2D BottomLeft => new(X, Bottom);
    public readonly Vector2D BottomRight => new(Right, Bottom);

    public static readonly RectangleF Empty = new(0, 0, 0, 0);

    public readonly bool Contains(Vector2D point)
    {
        return point.X >= X && point.X < Right &&
               point.Y >= Y && point.Y < Bottom;
    }

    public readonly bool Contains(RectangleF other)
    {
        return other.X >= X && other.Right <= Right &&
               other.Y >= Y && other.Bottom <= Bottom;
    }

    public readonly bool Intersects(RectangleF other)
    {
        return X < other.Right && Right > other.X &&
               Y < other.Bottom && Bottom > other.Y;
    }

    public readonly RectangleF Intersection(RectangleF other)
    {
        float x = MathF.Max(X, other.X);
        float y = MathF.Max(Y, other.Y);
        float right = MathF.Min(Right, other.Right);
        float bottom = MathF.Min(Bottom, other.Bottom);

        if (right > x && bottom > y)
            return new RectangleF(x, y, right - x, bottom - y);
        
        return Empty;
    }

    public readonly RectangleF Union(RectangleF other)
    {
        float x = MathF.Min(X, other.X);
        float y = MathF.Min(Y, other.Y);
        float right = MathF.Max(Right, other.Right);
        float bottom = MathF.Max(Bottom, other.Bottom);
        return new RectangleF(x, y, right - x, bottom - y);
    }

    public readonly RectangleF Inflate(float amount)
    {
        return new RectangleF(X - amount, Y - amount, Width + amount * 2, Height + amount * 2);
    }

    public readonly RectangleF Inflate(float horizontal, float vertical)
    {
        return new RectangleF(X - horizontal, Y - vertical, Width + horizontal * 2, Height + vertical * 2);
    }

    public readonly RectangleF Offset(Vector2D offset)
    {
        return new RectangleF(X + offset.X, Y + offset.Y, Width, Height);
    }

    public readonly RectangleF Offset(float x, float y)
    {
        return new RectangleF(X + x, Y + y, Width, Height);
    }

    public static RectangleF FromCenterSize(Vector2D center, Vector2D size)
    {
        return new RectangleF(center.X - size.X / 2, center.Y - size.Y / 2, size.X, size.Y);
    }

    public static RectangleF FromMinMax(Vector2D min, Vector2D max)
    {
        return new RectangleF(min.X, min.Y, max.X - min.X, max.Y - min.Y);
    }

    public readonly bool Equals(RectangleF other)
    {
        return X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;
    }

    public override readonly bool Equals(object? obj) => obj is RectangleF other && Equals(other);

    public override readonly int GetHashCode() => HashCode.Combine(X, Y, Width, Height);

    public static bool operator ==(RectangleF a, RectangleF b) => a.Equals(b);
    public static bool operator !=(RectangleF a, RectangleF b) => !a.Equals(b);

    public override readonly string ToString() => $"({X}, {Y}, {Width}, {Height})";
}

/// <summary>
/// Represents a color with red, green, blue, and alpha components.
/// </summary>
public struct Color : IEquatable<Color>
{
    public byte R;
    public byte G;
    public byte B;
    public byte A;

    public Color(byte r, byte g, byte b, byte a = 255)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    public Color(float r, float g, float b, float a = 1.0f)
    {
        R = (byte)(Math.Clamp(r, 0, 1) * 255);
        G = (byte)(Math.Clamp(g, 0, 1) * 255);
        B = (byte)(Math.Clamp(b, 0, 1) * 255);
        A = (byte)(Math.Clamp(a, 0, 1) * 255);
    }

    public Color(uint packedValue)
    {
        A = (byte)(packedValue >> 24);
        R = (byte)(packedValue >> 16);
        G = (byte)(packedValue >> 8);
        B = (byte)packedValue;
    }

    public readonly uint PackedValue => (uint)(A << 24 | R << 16 | G << 8 | B);

    public static Color FromHsv(float hue, float saturation, float value, float alpha = 1.0f)
    {
        hue %= 360;
        if (hue < 0) hue += 360;

        float c = value * saturation;
        float x = c * (1 - MathF.Abs(hue / 60 % 2 - 1));
        float m = value - c;

        float r, g, b;
        if (hue < 60) { r = c; g = x; b = 0; }
        else if (hue < 120) { r = x; g = c; b = 0; }
        else if (hue < 180) { r = 0; g = c; b = x; }
        else if (hue < 240) { r = 0; g = x; b = c; }
        else if (hue < 300) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }

        return new Color(r + m, g + m, b + m, alpha);
    }

    public static Color Lerp(Color a, Color b, float t)
    {
        return new Color(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t),
            (byte)(a.A + (b.A - a.A) * t)
        );
    }

    public readonly Color WithAlpha(byte alpha) => new(R, G, B, alpha);
    public readonly Color WithAlpha(float alpha) => new(R, G, B, (byte)(alpha * 255));

    // Common colors
    public static readonly Color Transparent = new(0, 0, 0, 0);
    public static readonly Color Black = new(0, 0, 0);
    public static readonly Color White = new(255, 255, 255);
    public static readonly Color Red = new(255, 0, 0);
    public static readonly Color Green = new(0, 255, 0);
    public static readonly Color Blue = new(0, 0, 255);
    public static readonly Color Yellow = new(255, 255, 0);
    public static readonly Color Cyan = new(0, 255, 255);
    public static readonly Color Magenta = new(255, 0, 255);
    public static readonly Color Orange = new(255, 165, 0);
    public static readonly Color Gray = new(128, 128, 128);
    public static readonly Color DarkGray = new(64, 64, 64);
    public static readonly Color LightGray = new(192, 192, 192);
    public static readonly Color CornflowerBlue = new(100, 149, 237);

    public readonly bool Equals(Color other) => R == other.R && G == other.G && B == other.B && A == other.A;
    public override readonly bool Equals(object? obj) => obj is Color other && Equals(other);
    public override readonly int GetHashCode() => HashCode.Combine(R, G, B, A);
    
    public static bool operator ==(Color a, Color b) => a.Equals(b);
    public static bool operator !=(Color a, Color b) => !a.Equals(b);

    public override readonly string ToString() => $"#{A:X2}{R:X2}{G:X2}{B:X2}";
}
