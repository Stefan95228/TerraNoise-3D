
namespace TerraNoise3D;

public class Arrows
{
    
    public void UpdateArrow(Vec3 camPos, float camYaw, float camPitch, int ocataves, float heightScale, float seaLevel, bool ridgeMode, double scale, float moveSpeed, float dt)
    {
        var playerLocX = (int)MathF.Floor(camPos.X / 24f);
        var playerLocZ = (int)MathF.Floor(camPos.Z / 24f);
        for (int rz = playerLocZ; rz < playerLocZ; rz++)
        {
            for (int rx = playerLocX; rx < playerLocX; rx++)
            {
                if (IsShooting( camPos,  camYaw,  camPitch,  ocataves,  heightScale,  seaLevel,  ridgeMode,   scale,  moveSpeed, dt, out Vec3 arrowPos, out float arrowScale))
                {
                    
                }
            }
        }
    }

    public bool IsShooting(Vec3 camPos, float camYaw, float camPitch, int ocataves, float heightScale, float seaLevel, bool ridgeMode,  double scale, float moveSpeed, float dt, out Vec3 arrowPos, out float arrowScale)
    {
        var playerLocX = (int)MathF.Floor(camPos.X / 24f);
        var playerLocY = (int)MathF.Floor(camPos.Y / 24f);
        var playerLocZ = (int)MathF.Floor(camPos.Z / 24f);
        arrowPos = new Vec3(playerLocX, playerLocY, playerLocZ);
        arrowScale = 0.4f;

        return true;
    }
   

    public void DrawArrow(Framebuffer fb, Vec3 camPos, float camYaw, float camPitch, int ocataves, float heightScale, float seaLevel, bool ridgeMode, double scale, Vec3 sunDir, float moveSpeed, float dt)
    {
        if (IsShooting(camPos, camYaw, camPitch, ocataves, heightScale, seaLevel, ridgeMode, scale, moveSpeed, dt,
                out Vec3 arrowPos, out float arrowScale))
        {
            var w = 0.22f * arrowScale;
            var h = arrowPos.Y + 2.0f * arrowScale;

            var r0 = new Vec3(arrowPos.X + w, arrowPos.Y, arrowPos.Z - w);
            var r1 = new Vec3(arrowPos.X - w, arrowPos.Y, arrowPos.Z - w);
            var r2 = new Vec3(arrowPos.X - w, arrowPos.Y, arrowPos.Z + w);
            var r3 = new Vec3(arrowPos.X + w, arrowPos.Y, arrowPos.Z + w);
            var a0 = new Vec3(arrowPos.X + w, h, arrowPos.Z - w);
            var a1 = new Vec3(arrowPos.X - w, h, arrowPos.Z - w);
            var a2 = new Vec3(arrowPos.X - w, h, arrowPos.Z + w);
            var a3 = new Vec3(arrowPos.X + w, h, arrowPos.Z + w);
            
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, r0, a0, a1, sunDir, 105, 70, 40);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, r0, a1, r1, sunDir, 105, 70, 40);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, r1, a1, a2, sunDir, 105, 70, 40);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, r1, a2, r2, sunDir, 105, 70, 40);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, r2, a2, a3, sunDir, 105, 70, 40);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, r2, a3, r3, sunDir, 105, 70, 40);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, r3, a3, a0, sunDir, 105, 70, 40);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, r3, a0, r0, sunDir, 105, 70, 40);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, a0, a2, a3, sunDir, 105, 70, 40);
            
            var lowY = arrowPos.Y + 1.6f * arrowScale;
            var lw = 1.4f * arrowScale;
            var l0 = new Vec3(arrowPos.X + lw, lowY, arrowPos.Z - lw);
            var l1 = new Vec3(arrowPos.X - lw, lowY, arrowPos.Z - lw);
            var l2 = new Vec3(arrowPos.X - lw, lowY, arrowPos.Z + lw);
            var l3 = new Vec3(arrowPos.X + lw, lowY, arrowPos.Z + lw);
            var lowPeak = new Vec3(arrowPos.X, arrowPos.Y + 4.2f * arrowScale, arrowPos.Z);
            
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, l0, l1, lowPeak, sunDir, 35, 115, 45);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, l1, l2, lowPeak, sunDir, 35, 115, 45);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, l2, l3, lowPeak, sunDir, 35, 115, 45);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, l3, l0, lowPeak, sunDir, 35, 115, 45);
        }
    }
}