namespace TerraNoise3D;

public class TerrainMesh
{
    private readonly Vec3[,] vertices = new Vec3[96, 96];
    public void GenerateMesh(PerlinNoise perlin, int centerGridX, int centerGridZ, double scale, int ocataves,
        bool ridgeMode, float heightScale, float seaLevel)
    {
        
        for (int gz = 0; gz < 96; gz++)
        {
            for (int gx = 0; gx < 96; gx++)
            {
                int worldGx = centerGridX + (gx - 48);
                int worldGz = centerGridZ + (gz - 48);
                double n = ridgeMode
                    ? perlin.RidgeNoise(worldGx * scale, worldGz * scale, 0.0, ocataves)
                    : perlin.FractalNoise(worldGx * scale, worldGz * scale, 0.0, ocataves);
                double elev = Math.Max(n, seaLevel);
                vertices[gx, gz] = new Vec3(worldGx * 1.2f, (float)((elev - seaLevel) * heightScale), worldGz * 1.2f);
            }
        }
    }

    private static Vec3 ToCameraSpace(Vec3 v, Vec3 camPos, float camYaw, float camPitch)
    {
        Vec3 d = v - camPos;
        float cosY = MathF.Cos(-camYaw), sinY = MathF.Sin(-camYaw);
        float rx = d.X * cosY - d.Z * sinY;
        float rz = d.X * sinY + d.Z * cosY;

        float cosP = MathF.Cos(-camPitch), sinP = MathF.Sin(camPitch);
        float ry = d.Y * cosP - rz * sinP;
        float fz = d.Y * sinP + rz * cosP;
        return new Vec3(rx, ry, fz);
    }

    public void RenderMesh(Framebuffer fb, Vec3 camPos, float camYaw, float camPitch, Vec3 sunDir)
    {
        for (int gz = 0; gz < 95; gz++)
        {
            for (int gx = 0; gx < 95; gx++)
            {
                Vec3 p00 = vertices[gx, gz];
                Vec3 p10 = vertices[gx + 1, gz];
                Vec3 p01 = vertices[gx, gz + 1];
                Vec3 p11 = vertices[gx + 1, gz + 1];
                DrawTerrainTri(fb, p00, p01, p11, camPos, camYaw, camPitch, sunDir);
                DrawTerrainTri(fb, p00, p11, p10, camPos, camYaw, camPitch, sunDir);
            }
        }
    }

    private static void DrawTerrainTri(Framebuffer fb, Vec3 a, Vec3 b, Vec3 c, Vec3 camPos, float camYaw,
        float camPitch, Vec3 sunDir)
    {
        Vec3 ca = ToCameraSpace(a, camPos, camYaw, camPitch);
        Vec3 cb = ToCameraSpace(b, camPos, camYaw, camPitch);
        Vec3 cc = ToCameraSpace(c, camPos, camYaw, camPitch);

        if (ca.Z <= 0.5f || cb.Z <= 0.5f || cc.Z <= 0.5f) return;

        Vec3 normal = Vec3.Cross(b - a, c - a).Normalize();
        if (normal.Y < 0f) normal = normal * -1f;
        float light = Math.Clamp(0.28f + 0.72f * Vec3.Dot(normal, sunDir), 0.25f, 1.0f);

        float avgY = (a.Y + b.Y + c.Y) / 3f;
        byte r, g, bCol;
        if (avgY <= 0.02f)
        {
            r = 30;
            g = 105;
            bCol = 195;
        }
        else if (avgY < 1.0f)
        {
            r = 225;
            g = 205;
            bCol = 145;
        }
        else if (avgY < 5.5f)
        {
            if (normal.Y < 0.72f)
            {
                r = 115;
                g = 110;
                bCol = 105;
            }
            else
            {
                r = 65;
                g = 155;
                bCol = 65;
            }
        }
        else if (avgY < 9.5f)
        {
            r = 125;
            g = 120;
            bCol = 115;
        }
        else
        {
            r = 245;
            g = 248;
            bCol = 255;
        }

        
        float avgZ = (ca.Z + cb.Z + cc.Z) / 3f;
        float fog = Math.Clamp((avgZ - 32f) / 24f, 0f, 1f);

        byte finalR = (byte)(r * light * (1f - fog) + 135f * fog);
        byte finalG = (byte)(g * light * (1f - fog) + 195f * fog);
        byte finalB = (byte)(bCol * light * (1f - fog) + 245f * fog);
        uint color = Framebuffer.PackColor(finalR, finalG, finalB);

        int x0 = (int)((ca.X / ca.Z) * 420f + fb.Width / 2f);
        int y0 = (int)((-ca.Y / ca.Z) * 420f + fb.Height / 2f);
        int x1 = (int)((cb.X / cb.Z) * 420f + fb.Width / 2f);
        int y1 = (int)((-cb.Y / cb.Z) * 420f + fb.Height / 2f);
        int x2 = (int)((cc.X / cc.Z) * 420f + fb.Width / 2f);
        int y2 = (int)((-cc.Y / cc.Z) * 420f + fb.Height / 2f);

        fb.DrawTriangle(x0, y0, ca.Z, x1, y1, cb.Z, x2, y2, cc.Z, color);
    }

    public static float SampleHeight(PerlinNoise perlin, float worldX, float worldZ, double scale, int ocataves, bool ridgeMode,
        float heightScale, float seaLevel)
    {
        double gx = worldX / 1.2;
        double gz = worldZ / 1.2;
        double n = ridgeMode ? perlin.RidgeNoise(gx * scale, gz * scale, 0.0, ocataves) : perlin.FractalNoise(gx * scale, gz * scale, 0.0, ocataves);
        double elev = Math.Max(n, seaLevel);
        return (float)((elev - seaLevel) * heightScale);

    }
    
}