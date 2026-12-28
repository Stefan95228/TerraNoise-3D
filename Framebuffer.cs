using System.Collections.Generic;
using System.Reflection.Emit;

namespace TerraNoise3D;

public class Framebuffer
{
    public int Width { get; }
    public int Height { get; }
    public uint[] Pixels { get; }
    public readonly float[] _zBuffer;

    public Framebuffer(int width, int height)
    {
        Width = width;
        Height = height;
        Pixels = new uint[width * height];
        _zBuffer = new float [ width * height ];
    }

    public static uint PackColor(byte r, byte g, byte b) => (uint)(255 << 24 | r << 16 | g << 8 | b);

    public void SetPixel(int x, int y, uint color)
    {
        if ((uint)x < (uint)Width && (uint)y < (uint)Height)
        {
            Pixels[y * Width + x] = color;
        }
    }

    public void FillBlock2x2(int x, int y, uint color)
    {
        SetPixel(x, y, color);
        SetPixel(x +1, y, color);
        SetPixel(x, y + 1, color);
        SetPixel(x + 1, y + 1, color);
    }

    public void Clear(uint skyColor)
    {
        Pixels[0] = skyColor;
       Array.Fill(Pixels, skyColor);
       Array.Fill(_zBuffer, float.MaxValue);
    }

    void SetPixel(int x, int y, float z, uint color)
    {
        if ((uint)x < (uint)Width && (uint)y < (uint)Height)
        {
            int idx = y * Width + x;
            if (z < _zBuffer[idx])
            {
                _zBuffer[idx] = z;
                Pixels[idx] = color;
            }
        }
        
    }

   public void DrawTriangle(int x0, int y0, float z0, int x1, int y1, float z1, int x2, int y2, float z2, uint color)
    {
        int minX = Math.Max(0, Math.Min(x0, Math.Min(x1, x2)));
        int maxX = Math.Min(Width - 1, Math.Max(x0, Math.Max(x1, x2)));
        int minY = Math.Max(0, Math.Min(y0, Math.Min(y1, y2)));
        int maxY = Math.Min(Height - 1, Math.Max(y0, Math.Max(y1, y2)));
        float area = Edge(x0, y0, x1, y1, x2, y2);


        if (Math.Abs(area) < 0.001f)
        {
            return;
        }

        for (int py = minY; py <= maxY; py++)
        {
            for (int px = minX; px <= maxX; px++)
            {
                float cx = px + 0.5f;
                float cy = py + 0.5f;
                float w0 = Edge(x1, y1, x2, y2, cx, cy);
                float w1 = Edge(x2, y2, x0, y0, cx, cy);
                float w2 = Edge(x0, y0, x1, y1, cx, cy);

                if ((w0 >= 0 && w1 >= 0 && w2 >= 0) || (w0 <= 0 && w1 <= 0 && w2 <= 0))
                {
                    w0 /= area;
                    w1 /= area;
                    w2 /= area;
                    float depth = w0 * z0 + w1 * z1 + w2 * z2;
                    SetPixel(px, py, depth, color);
                }
            }
        }

        if (area <= 0) return;
    }
    private static float Edge(float ax, float ay, float bx, float by, float px, float py)
    {
       
        return ((px - ax) * (by - ay) - (py - ay) * (bx - ax));
        
    }

    public void DrawStaminaWheel(int cx, int cy, float stamina, float maxStamina)
    {
        float ratio = Math.Clamp(stamina / maxStamina, 0f, 1f);
        uint activeCol = ratio < 0.25f ? PackColor(235, 65, 55) : PackColor(75, 235, 110);
        uint bgCol = PackColor(25, 35, 30);
        for (int i = 0; i < 360; i++)
        {
            
            if (ratio < 0.25f)
            {
                PackColor(235, 65, 55);
            }
            else 
            { 
                PackColor(75, 235, 110);
            }
            
            float angle = (i / 360f) * 2f * (float)Math.PI - (float)Math.PI / 2f;
            bool filled = (i / 360f) <= ratio;
            uint col = filled ? activeCol : bgCol;
            for (int r = 16; r <= 18; r++)
            {
                int px = cx + (int)MathF.Round(MathF.Cos(angle) * r);
                int py = cy + (int)MathF.Round(MathF.Sin(angle) * r);
                SetPixel(px, py, col);
            }
        }

        
    }

    public void DrawRect(int x, int y, int w, int h, uint color)
    {
       
        for (int py = y; py < y + h; py++)
        {
            for (int px = x; px < x + w; px++)
            {
                if (px >= 0 && px < Width && py >= 0 && py < Height)
                {
                    Pixels[py * Width + px] = color;
                }
            }
        }
        
    }
    static readonly string[] Font3x5 = {"111101101101111", "010110010010111","111001111100111", "111001111001111", "101101111001001", "111100111001111", "111100111101111", "111001001001001", "111101111101111", "111101111001111"};

    
     public void DrawDigit(int digit, int x, int y, int scale, uint color)
    {
        for (int row = 0; row < 5; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                if (Font3x5[digit][row * 3 + col] == '1')
                {
                    DrawRect(x + col * scale , y + row * scale, scale, scale, color);
                }
            }
        }
    }

    public void DrawNumber(int number, int x, int y, int scale, uint color)
    {
        string s = number.ToString();
        for (int i = 0; i < s.Length; i++)
        {
            int d = s[i] - '0';
            DrawDigit(d, x + i * (4 * scale), y, scale, color);
        }
    }

    private static string GetGlyph3x5(char c)
    {
        if (c >= '0' && c <= '9')
            return Font3x5[c - '0'];
        return char.ToUpperInvariant(c)
            switch 
            {
                'A' => "010101111101101", 'B' => "110101110101110", 'C' => "111100100100111", 'D' => "110101101101110", 'E' => "111100111100111", 'F' => "111100111100100", 'G' => "111100101101111",
                'H' => "101101111101101", 'I' => "111010010010111", 'K' => "101101110101101", 'L' =>"100100100100111", 'M' => "101111111101101", 'N' => "111101101101101",
                'O' => "111101101101111", 'P' => "111101111100100", 'R' => "110101110101101", 'S' => "111100111001111", 'T' => "111010010010010",
                'U' => "101101101101111", 'V' => "101101101101010", 'W' => "101101111111101", 'Y' => "101101010010010", 'X' => "101101010101101", _ => "000000000000000"
            };
    }

    public void DrawText(string text, int x, int y, int scale, uint color)
    {
        for (int i = 0; i < text.Length; i++)
        {
            string glyph = GetGlyph3x5(text[i]);
            for (int row = 0; row < 5; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (glyph[row * 3 + col] == '1')
                    {
                        DrawRect(x + i * (4 * scale) + col * scale, y + row * scale, scale, scale, color);
                    }
                }
            }
        }
    }

    public void DrawHorizonCompass(float camYaw, List<(float angledDiff, bool isActivated)> shrinesBearings)
    {
        DrawRect(240, 16, 320, 22, PackColor(20, 28, 38));
        DrawRect(399, 14, 2, 26, PackColor(240, 245, 255));
        var cardinals = new (string Label, float angle)[]
            { ("N", 0f), ("E", MathF.PI * 0.5f), ("S", MathF.PI), ("W", -MathF.PI * 0.5f) };
        foreach (var (label, dirAngle) in cardinals)
        {
            float difference = dirAngle - camYaw;
            difference = MathF.IEEERemainder(difference, 2f * MathF.PI);
            if (MathF.Abs(difference) <= 1.1f)
            {
                int tx = 400 + (int)((difference / 1.1f) * 150f);
                DrawText(label, tx - 3, 22, 2, PackColor(210, 220, 235));
                
            }
        }

        foreach (var (angleDiff, isActivated) in shrinesBearings)
        {
            float clamped = Math.Clamp(angleDiff, -1.1f, 1.1f);
            int mx = 400 + (int)((clamped / 1.1f) * 150f);
            uint col = isActivated ? PackColor(40, 235, 255) : PackColor(255, 145, 30);
            DrawRect(mx - 3, 24, 6, 6, col);
            

        }
    }
}