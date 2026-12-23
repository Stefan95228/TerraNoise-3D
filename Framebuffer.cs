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
    

}