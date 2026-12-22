namespace TerraNoise3D;

public class Framebuffer
{
    public int Width { get; }
    public int Height { get; }
    public uint[] Pixels { get; }

    public Framebuffer(int width, int height)
    {
        Width = width;
        Height = height;
        Pixels = new uint[width * height];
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
    
    
}