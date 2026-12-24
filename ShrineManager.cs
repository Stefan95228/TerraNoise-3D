using System.Collections.Generic;
namespace TerraNoise3D;

public class ShrineManager
{
    private readonly HashSet<(int, int)> _activatedShrines = new();
    public int ActiveShrineCount => _activatedShrines.Count;
    public void ResetShrines() => _activatedShrines.Clear();
    
    
    public  bool TryToGetShrineInRegion(PerlinNoise perlin, int seed, int regionX, int regionZ, double scale,  
             int ocataves, bool ridgeMode, float heightScale, float seaLevel, out Vec3 shrinePos, out bool isActivated)
         {
             int hash = HashCode.Combine(seed, regionX, regionZ);
             var regionRNG = new Random(hash);

             float wx = regionX * 60f + (float)(regionRNG.NextDouble() * 50.0 + 5.0);
             float wz = regionZ * 60f + (float)(regionRNG.NextDouble() * 50.0 + 5.0);
             float groundY = TerrainMesh.SampleHeight(perlin, wx, wz, scale, ocataves, ridgeMode, heightScale, seaLevel);
             if (groundY <= 0.05f)
             {
                 shrinePos = default;
                 isActivated = false;
                 return false;
             }
             else
             {
                 shrinePos = new Vec3(wx, groundY, wz);
                 isActivated = _activatedShrines.Contains((regionX, regionZ));
                 return true;
             }
             

         }

    public bool UpdateShrines(PerlinNoise perlin, int seed, Vec3 camPos, int ocataves, double scale, bool ridgeMode, float heightScale, float seaLevel)
    {
        int playerlocX = (int)MathF.Floor(camPos.X / 60f);
        int playerlocZ = (int)MathF.Floor(camPos.Z / 60f);
        for (int rz = playerlocZ - 1; rz <= playerlocZ + 1; rz++)
        {
            for (int rx = playerlocX - 1; rx <= playerlocX + 1; rx++)
            {
                if ((TryToGetShrineInRegion(perlin, seed, rx, rz, scale, ocataves,  ridgeMode, heightScale, seaLevel, out Vec3 shrinePos, out bool isActivated)))
                {
                    float dx = camPos.X - shrinePos.X;
                    float dz = camPos.Z - shrinePos.Z;
                    if (dx * dx + dz * dz <= 4.5f * 4.5f)
                    {
                        _activatedShrines.Add((rx, rz));
                        return true;

                    }

                    


                }
            }
        }

        return false;

    }

    private void DrawWorld(Framebuffer fb, Vec3 camPos, float camYaw, float camPitch, Vec3 a, Vec3 b, Vec3 c, Vec3 sunDir,
        byte r, byte g, byte bShade, bool emmisive = false)
    {
        Vec3 ca = TerrainMesh.ToCameraSpace(a, camPos, camYaw, camPitch);
        Vec3 cb = TerrainMesh.ToCameraSpace(b, camPos, camYaw, camPitch);
        Vec3 cc = TerrainMesh.ToCameraSpace(c, camPos, camYaw, camPitch);
        Vec3 normal = Vec3.Cross(b - a, c - a).Normalize();
        if (ca.Z <= 0.5f || cb.Z <= 0.5f || cc.Z <= 0.5f)
            return;
       float light = emmisive ? 1.0f : Math.Clamp(Vec3.Dot(normal, sunDir), 0.35f, 1.0f);
        uint shadedColor = Framebuffer.PackColor((byte)( r * light), (byte)( g * light), (byte)(bShade * light));
        int x0 = (int)((ca.X / ca.Z) * 420f + fb.Width / 2f);
        int y0 = (int)((-ca.Y / ca.Z) * 420f + fb.Height / 2f);
        int x1 = (int)((cb.X / cb.Z) * 420f + fb.Width / 2f);
        int y1 = (int)((-cb.Y / cb.Z) * 420f + fb.Height / 2f);
        int x2 = (int)((cc.X / cc.Z) * 420f + fb.Width / 2f);
        int y2 = (int)((-cc.Y / cc.Z) * 420f + fb.Height / 2f);

        fb.DrawTriangle(x0, y0, ca.Z, x1, y1, cb.Z, x2, y2, cc.Z, shadedColor);
    }
    public void DrawShrines(Framebuffer fb, PerlinNoise perlin, int seed, Vec3 camPos, float camYaw, float camPitch, bool ridgeMode, float heightScale, float seaLevel, int ocataves, double scale, Vec3 sunDir,  float time)
    {
        int playerlocX = (int)MathF.Floor(camPos.X / 60f);
        int playerlocZ = (int)MathF.Floor(camPos.Z / 60f);
        for (int rz = playerlocZ - 1; rz <= playerlocZ + 1; rz++)
        {
            for (int rx = playerlocX - 1; rx <= playerlocX + 1; rx++)
            {
                if (!TryToGetShrineInRegion(perlin, seed, rx, rz, scale,  ocataves, ridgeMode, heightScale, seaLevel, out Vec3 shrinePos, out bool isActivated))
                    continue;
                uint stoneColor = Framebuffer.PackColor(5, 80, 90);
                Vec3 b0 = new Vec3(shrinePos.X + 1f, shrinePos.Y, shrinePos.Z - 1f);
                Vec3 b1 = new Vec3(shrinePos.X - 1f, shrinePos.Y, shrinePos.Z - 1f);
                Vec3 b2 = new Vec3(shrinePos.X - 1f, shrinePos.Y, shrinePos.Z + 1f);
                Vec3 b3 = new Vec3(shrinePos.X + 1f, shrinePos.Y, shrinePos.Z + 1f);
                Vec3 t0 = new Vec3(shrinePos.X + 0.6f, shrinePos.Y + 4.5f, shrinePos.Z - 0.6f);
                Vec3 t1 = new Vec3(shrinePos.X - 0.6f, shrinePos.Y + 4.5f, shrinePos.Z - 0.6f);
                Vec3 t2 = new Vec3(shrinePos.X - 0.6f, shrinePos.Y + 4.5f, shrinePos.Z + 0.6f);
                Vec3 t3 = new Vec3(shrinePos.X + 0.6f, shrinePos.Y + 4.5f, shrinePos.Z + 0.6f);
                
                DrawWorld(fb, camPos, camYaw, camPitch, b0, t0, t1, sunDir, 155, 160, 170);
                DrawWorld(fb, camPos, camYaw, camPitch, b0, t1, b1, sunDir, 155, 160, 170);
                DrawWorld(fb, camPos, camYaw, camPitch, b1, t1, t2, sunDir, 155, 160, 170);
                DrawWorld(fb, camPos, camYaw, camPitch, b1, t2, b2, sunDir, 155, 160, 170);
                DrawWorld(fb, camPos, camYaw, camPitch, b2, t2, t3, sunDir, 155, 160, 170);
                DrawWorld(fb, camPos, camYaw, camPitch, b2, t3, b3, sunDir, 155, 160, 170);
                DrawWorld(fb, camPos, camYaw, camPitch, b3, t3, t0, sunDir, 155, 160, 170);
                DrawWorld(fb, camPos, camYaw, camPitch, b3, t0, b0, sunDir, 155, 160, 170);
                DrawWorld(fb, camPos, camYaw, camPitch, t0, t1, t2, sunDir, 155, 160, 170);
                DrawWorld(fb, camPos, camYaw, camPitch, t0, t2, t3, sunDir, 155, 160, 170);
                
                float centerY = shrinePos.Y + 6.0f + MathF.Sin(time * 3f) * 0.35f;

                uint glowColor  = isActivated ? Framebuffer.PackColor(40, 235, 255) : Framebuffer.PackColor(255, 145, 30);
                
                Vec3 topTip = new Vec3(shrinePos.X, centerY + 1.1f, shrinePos.Z );
                Vec3 botTip = new Vec3(shrinePos.X, centerY - 1.1f, shrinePos.Z );

                for (int k = 0; k < 4; k++)
                {
                    float a0 = time * 2f + k * MathF.PI * 0.5f;
                    float a1 = a0 + MathF.PI * 0.5f;
                    (byte cr, byte cg, byte cb) =
                        isActivated ? ((byte)40, (byte)235, (byte)255) : ((byte)255, (byte)145, (byte)30);
                    
                    Vec3 r0 = new Vec3(shrinePos.X + MathF.Cos(a0) * 0.75f, centerY, shrinePos.Z + MathF.Sin(a0) * 0.75f);
                    Vec3 r1 = new Vec3(shrinePos.X + MathF.Cos(a1) * 0.75f, centerY, shrinePos.Z + MathF.Sin(a1) * 0.75f);
                    
                    DrawWorld(fb, camPos, camYaw, camPitch, r0, r1, topTip, sunDir, cr, cg, cb, emmisive: true);
                    DrawWorld(fb, camPos, camYaw, camPitch, r1, r0, botTip, sunDir, cr, cg, cb, emmisive: true);
                }

            }
        }
    }

    public List<(float anglediff, bool isActivated)> GetShrines(PerlinNoise perlin, int seed, Vec3 camPos, float camYaw,
        double scale, int ocataves, bool ridgeMode, float heightScale, float seaLevel )
    {
        var bearings = new List<(float anglediff, bool isActivated)>();
        int playerlocX = (int)MathF.Floor(camPos.X / 60f);
        int playerlocZ = (int)MathF.Floor(camPos.Z / 60f);
        for (int rz = playerlocZ - 2; rz <= playerlocZ + 2; rz++)
        {
            for (int rx = playerlocX - 2; rx <= playerlocX + 2; rx++)
            {
                
                if (!TryToGetShrineInRegion(perlin, seed, rx, rz, scale,  ocataves, ridgeMode, heightScale, seaLevel, out Vec3 shrinePos, out bool isActivated))
                    continue;
                float dx = shrinePos.X - camPos.X;
                float dz =  shrinePos.Z - camPos.Z;
                float targetAngle = MathF.Atan2(dx, dz);
                float difference = targetAngle - camYaw;
                difference = MathF.IEEERemainder(difference, 2f * MathF.PI);
                bearings.Add((difference, isActivated));
            }
        }
        return bearings;
    }
    
    
    
}
