using System.Security.Cryptography;

namespace TerraNoise3D;

public class NatureManager
{
    public void UpdateNature(PerlinNoise perlin, int seed, ref Vec3 camPos, float camYaw, double scale, int ocataves,
        bool ridgeMode, float heightScale, float seaLevel, ref float stamina, float maxStamina,
        ref bool staminaExhausted, float dt)
    {
        var playerlocX = (int)MathF.Floor(camPos.X / 24f);
        var playerlocZ = (int)MathF.Floor(camPos.Z / 24f);

        for (var rz = playerlocZ - 2; rz <= playerlocZ + 2; rz++)
        for (var rx = playerlocX - 2; rx <= playerlocX + 2; rx++)
        {
            for (int t = 0; t < 6; t++)
            {
                if (TryToGetTreeInRegion(perlin, seed, rx, rz, scale, ocataves, ridgeMode, heightScale, seaLevel,
                        t, out var treePos, out var treeScale))
                {
                    var dx = camPos.X - treePos.X;
                    var dz = camPos.Z - treePos.Z;
                    if (dx * dx + dz * dz <= 0.85f * 0.85f)
                    {
                        var distance = MathF.Sqrt(dx * dx + dz * dz);
                        if (distance > 0.001f)
                        {
                            camPos.X = treePos.X + dx / distance * 0.85f;
                            camPos.Z = treePos.Z + dz / distance * 0.85f;
                        }
                    }
                }
            }
            
            if (TryToGetCampFireInRegion(perlin, seed, rx, rz, scale, ocataves, ridgeMode, heightScale, seaLevel,
                    out var campPos))
            {
                var cdx = camPos.X - campPos.X;
                var cdz = camPos.Z - campPos.Z;

                if (cdx * cdx + cdz * cdz <= 5.0f * 5.0f)
                {
                    stamina = Math.Min(maxStamina, stamina + 0.85f * dt);
                    if (stamina >= maxStamina)
                        staminaExhausted = false;
                }
            }
        }
            
    }

    public bool TryToGetTreeInRegion(PerlinNoise perlin, int seed, int regionX, int regionZ, double scale,
        int ocataves, bool ridgeMode, float heightScale, float seaLevel, int treeAmount,  out Vec3 treePos, out float treeScale)
    {
        var hash = HashCode.Combine(seed, regionX, regionZ, treeAmount);
        var regionRNG = new Random(hash);

        var wx = regionX * 24f + (float)(regionRNG.NextDouble() * 20.0 + 2.0);
        var wz = regionZ * 24f + (float)(regionRNG.NextDouble() * 20.0 + 2.0);
        var groundY = TerrainMesh.SampleHeight(perlin, wx, wz, scale, ocataves, ridgeMode, heightScale, seaLevel);
        if (groundY < 0.8f || groundY > 6.5f)
        {
            treePos = default;
            treeScale = default;
            return false;
        }
       
        
            treePos = new Vec3(wx, groundY, wz);
            treeScale = 0.8f + (float)(regionRNG.NextDouble() * 0.6f);
            return true;
        
       

        
    }

    public bool TryToGetCampFireInRegion(PerlinNoise perlin, int seed, int regionX, int regionZ, double scale,
        int ocataves,
        bool ridgeMode, float heightScale, float seaLevel, out Vec3 campPos)
    {
        var RegionRNG = new Random(HashCode.Combine(seed, regionX, regionZ, 999));
        var cfx = regionX * 24f + (float)(RegionRNG.NextDouble() * 20.0f + 2.0f);
        var cfz = regionZ * 24f + (float)(RegionRNG.NextDouble() * 20.0f + 2.0f);
        float h1 = TerrainMesh.SampleHeight(perlin, cfx + 3.0f, cfz, scale, ocataves, ridgeMode, heightScale, seaLevel);
        float h2 = TerrainMesh.SampleHeight(perlin, cfx - 3.0f, cfz, scale, ocataves, ridgeMode, heightScale, seaLevel);
        float h3 = TerrainMesh.SampleHeight(perlin, cfx, cfz + 3.0f, scale, ocataves, ridgeMode, heightScale, seaLevel);
        float h4 = TerrainMesh.SampleHeight(perlin, cfx, cfz - 3.0f, scale, ocataves, ridgeMode, heightScale, seaLevel);
        var groundYcf = TerrainMesh.SampleHeight(perlin, cfx, cfz, scale, ocataves, ridgeMode, heightScale, seaLevel);
        var hasCampfire = RegionRNG.NextDouble() < 0.65 && groundYcf >= 0.15f && groundYcf <= 4.0f;
        bool isOpeningClear = MathF.Abs(h1 - groundYcf) < 1.1f && MathF.Abs(h2 - groundYcf) < 1.1f && MathF.Abs(h3 - groundYcf) < 1.1f  && MathF.Abs(h4 - groundYcf) < 1.1f && h1 >= 0.10f && h2 >= 0.10f && h3 >= 0.10f && h4 >= 0.10f;
        if (!hasCampfire || !isOpeningClear)
        {
            campPos = default;
            return false;
        }

        campPos = new Vec3(cfx, groundYcf, cfz);
        return true;
    }


    public void DrawNature(Framebuffer fb, PerlinNoise perlin, int seed, Vec3 camPos, float camYaw, float camPitch,  
        bool ridgeMode, float heightScale, float seaLevel, double scale, int ocataves, Vec3 sunDir, float time, float groundY)
    {
        var playerlocX = (int)MathF.Floor(camPos.X / 24f);
        var playerlocZ = (int)MathF.Floor(camPos.Z / 24f);
        for (var rz = playerlocZ - 2; rz <= playerlocZ + 2; rz++)
        for (var rx = playerlocX - 2; rx <= playerlocX + 2; rx++)
        {
            groundY = TerrainMesh.SampleHeight(perlin, rx, rz, scale, ocataves, ridgeMode, heightScale, seaLevel);
            for (int t = 0; t < 6; t++)
            {
                 if (TryToGetTreeInRegion(perlin, seed, rx, rz, scale, ocataves, ridgeMode, heightScale, seaLevel,
                    t, out var treePos, out var treeScale))
            {
                var w = 0.22f * treeScale;
                var trunkTop = treePos.Y + 2.0f * treeScale;
                var b0 = new Vec3(treePos.X + w, treePos.Y, treePos.Z - w);
                var b1 = new Vec3(treePos.X - w, treePos.Y, treePos.Z - w);
                var b2 = new Vec3(treePos.X - w, treePos.Y, treePos.Z + w);
                var b3 = new Vec3(treePos.X + w, treePos.Y, treePos.Z + w);
                var t0 = new Vec3(treePos.X + w, trunkTop, treePos.Z - w);
                var t1 = new Vec3(treePos.X - w, trunkTop, treePos.Z - w);
                var t2 = new Vec3(treePos.X - w, trunkTop, treePos.Z + w);
                var t3 = new Vec3(treePos.X + w, trunkTop, treePos.Z + w);

                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, b0, t0, t1, sunDir, 105, 70, 40);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, b0, t1, b1, sunDir, 105, 70, 40);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, b1, t1, t2, sunDir, 105, 70, 40);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, b1, t2, b2, sunDir, 105, 70, 40);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, b2, t2, t3, sunDir, 105, 70, 40);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, b2, t3, b3, sunDir, 105, 70, 40);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, b3, t3, t0, sunDir, 105, 70, 40);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, b3, t0, b0, sunDir, 105, 70, 40);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, t0, t1, t2, sunDir, 105, 70, 40);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, t0, t2, t3, sunDir, 105, 70, 40);

                var lowY = treePos.Y + 1.6f * treeScale;
                var lw = 1.4f * treeScale;
                var l0 = new Vec3(treePos.X + lw, lowY, treePos.Z - lw);
                var l1 = new Vec3(treePos.X - lw, lowY, treePos.Z - lw);
                var l2 = new Vec3(treePos.X - lw, lowY, treePos.Z + lw);
                var l3 = new Vec3(treePos.X + lw, lowY, treePos.Z + lw);
                var lowPeak = new Vec3(treePos.X, treePos.Y + 4.2f * treeScale, treePos.Z);

                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, l0, l1, lowPeak, sunDir, 35, 115, 45);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, l1, l2, lowPeak, sunDir, 35, 115, 45);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, l2, l3, lowPeak, sunDir, 35, 115, 45);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, l3, l0, lowPeak, sunDir, 35, 115, 45);

                if (treePos.Y > 4.5f)
                {
                    var upY = treePos.Y + 3.2f * treeScale;
                    var uw = 1.0f * treeScale;
                    var u0 = new Vec3(treePos.X + uw, upY, treePos.Z - uw);
                    var u1 = new Vec3(treePos.X - uw, upY, treePos.Z - uw);
                    var u2 = new Vec3(treePos.X - uw, upY, treePos.Z + uw);
                    var u3 = new Vec3(treePos.X + uw, upY, treePos.Z + uw);
                    var highPeak = new Vec3(treePos.X, treePos.Y + 5.6f * treeScale, treePos.Z);

                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u0, u1, highPeak, sunDir, 245, 248, 255);
                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u1, u2, highPeak, sunDir, 245, 248, 255);
                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u2, u3, highPeak, sunDir, 245, 248, 255);
                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u3, u0, highPeak, sunDir, 245, 248, 255);
                }
                else if (groundY < 0.8f || groundY > 6.5)
                {
                    var upY = treePos.Y + 3.2f * treeScale;
                    var uw = 1.0f * treeScale;
                    var u0 = new Vec3(treePos.X + uw, upY, treePos.Z - uw);
                    var u1 = new Vec3(treePos.X - uw, upY, treePos.Z - uw);
                    var u2 = new Vec3(treePos.X - uw, upY, treePos.Z + uw);
                    var u3 = new Vec3(treePos.X + uw, upY, treePos.Z + uw);
                    var highPeak = new Vec3(treePos.X, treePos.Y + 5.6f * treeScale, treePos.Z);

                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u0, u1, highPeak, sunDir, 50, 140, 55);
                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u1, u2, highPeak, sunDir, 50, 140, 55);
                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u2, u3, highPeak, sunDir, 50, 140, 55);
                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u3, u0, highPeak, sunDir, 50, 140, 55);
                }
                else
                {
                    var upY = treePos.Y + 3.2f * treeScale;
                    var uw = 1.0f * treeScale;
                    var u0 = new Vec3(treePos.X + uw, upY, treePos.Z - uw);
                    var u1 = new Vec3(treePos.X - uw, upY, treePos.Z - uw);
                    var u2 = new Vec3(treePos.X - uw, upY, treePos.Z + uw);
                    var u3 = new Vec3(treePos.X + uw, upY, treePos.Z + uw);
                    var highPeak = new Vec3(treePos.X, treePos.Y + 5.6f * treeScale, treePos.Z);

                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u0, u1, highPeak, sunDir, 50, 140, 55);
                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u1, u2, highPeak, sunDir, 50, 140, 55);
                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u2, u3, highPeak, sunDir, 50, 140, 55);
                    ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u3, u0, highPeak, sunDir, 50, 140, 55);
                }

               
                
                
            }
            }

            if (TryToGetCampFireInRegion(perlin, seed, rx, rz, scale, ocataves, ridgeMode, heightScale, seaLevel,
                    out Vec3 CampPos))
            {
                float cw = 0.55f;
                var c0 = new Vec3(CampPos.X + cw, CampPos.Y, CampPos.Z - cw);
                var c1 = new Vec3(CampPos.X - cw, CampPos.Y, CampPos.Z - cw);
                var c2 = new Vec3(CampPos.X - cw, CampPos.Y, CampPos.Z + cw);
                var c3 = new Vec3(CampPos.X + cw, CampPos.Y, CampPos.Z + cw);

                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, c0, c1, c2, sunDir, 65, 65, 70);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, c0, c2, c3, sunDir, 65, 65, 70);

                float fw = 0.42f;
                var f0 = new Vec3(CampPos.X + fw, CampPos.Y, CampPos.Z - fw);
                var f1 = new Vec3(CampPos.X - fw, CampPos.Y, CampPos.Z - fw);
                var f2 = new Vec3(CampPos.X - fw, CampPos.Y, CampPos.Z + fw);
                var f3 = new Vec3(CampPos.X + fw, CampPos.Y, CampPos.Z + fw);

                float flameY = CampPos.Y + 1.15f + MathF.Sin(time * 12f) * 0.22f;
                Vec3 flameTip = new Vec3(CampPos.X, flameY, CampPos.Z);
                byte fg = (byte)(145 + (int)(MathF.Sin(time * 15f) * 45f));

                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, f0, f1, flameTip, sunDir, 255, fg, 25, true);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, f1, f2, flameTip, sunDir, 255, fg, 25, true);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, f2, f3, flameTip, sunDir, 255, fg, 25, true);
                ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, f3, f0, flameTip, sunDir, 255, fg, 25, true);
            }
        }
    }
}