
namespace TerraNoise3D;

public class Arrows
{
    private readonly List<(Vec3 startPos, Vec3 startVel, double spawnTime)> _arrows = new();

    public void UpdateArrows(PerlinNoise perlin, Vec3 camPos, float camYaw, float camPitch, int ocataves, float heightScale,
        float seaLevel, bool ridgeMode, double scale, double now)
    {
        for (int i = _arrows.Count - 1; i >= 0; i--)
        {
            float t = (float)(now - _arrows[i].spawnTime);
            if (t > 6.0f)
            {
                _arrows.RemoveAt(i);
                continue;
            }
            Vec3 pos = new Vec3(_arrows[i].startPos.X + _arrows[i].startVel.X * t, _arrows[i].startPos.Y + _arrows[i].startVel.Y * t - 0.5f * 22f * t * t, _arrows[i].startPos.Z +  _arrows[i].startVel.Z * t);
            float gy = TerrainMesh.SampleHeight(perlin, pos.X, pos.Z, scale, ocataves, ridgeMode, heightScale, seaLevel);
            if (pos.Y <= gy)
            {
                _arrows.RemoveAt(i);
                continue;
            }
        }
    }

    public void IsShooting(Vec3 camPos, float camYaw, float camPitch, double now)
    {
        
        
            float cosPitch = MathF.Cos(camPitch);
            Vec3 dir = new Vec3(MathF.Sin(camYaw) * cosPitch, MathF.Sin(camPitch),
                MathF.Cos(camYaw) * cosPitch).Normalize();
            Vec3 right = new Vec3(MathF.Cos(camYaw), 0, -MathF.Sin(camYaw));
            Vec3 spawn = camPos + dir * 1.2f + right * 0.35f - new Vec3(0f, 0.2f, 0f);
            Vec3 launchVel = dir * 38f + new Vec3(0f, 3f, 0f);
            _arrows.Add((spawn, launchVel, now));
        
    }
    

    public void DrawArrows(Framebuffer fb, PerlinNoise perlin, Vec3 camPos, float camYaw, float camPitch,
        int ocataves, float heightScale, float seaLevel, bool ridgeMode, double scale, Vec3 sunDir, double now)
    {
        for (int i = _arrows.Count - 1; i >= 0; i--)
                 {
                     float t = (float)(now - _arrows[i].spawnTime);
                     Vec3 pos = new Vec3(_arrows[i].startPos.X + _arrows[i].startVel.X * t, _arrows[i].startPos.Y + _arrows[i].startVel.Y * t - 0.5f * 22f * t * t, _arrows[i].startPos.Z +  _arrows[i].startVel.Z * t);

                     Vec3 fwd = new Vec3(_arrows[i].startVel.X, _arrows[i].startVel.Y - 22f * t, _arrows[i].startVel.Z)
                         .Normalize();
                     Vec3 side = Vec3.Cross(fwd, new Vec3(0f, 1f, 0f)).Normalize() * 0.08f;
                     Vec3 Up = Vec3.Cross(side, fwd).Normalize() * 0.08f;
                     var tip = pos + fwd * 0.95f;
                     var baseCenter = pos + fwd * 0.4f;
                     var tail = pos - fwd * 0.65f;
                     var c0 = baseCenter + side + Up;
                     var c1 = baseCenter - side + Up;
                     var c2 = baseCenter + side - Up;
                     var c3  = baseCenter - side - Up;
                     ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, c1, c0, tail, sunDir, 135, 90, 45);
                     ShrineManager.DrawWorld(fb , camPos, camYaw, camPitch, c2, c1, tail, sunDir, 135, 90, 45);
                     ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, c3, c2, tail, sunDir, 135, 90, 45);
                     ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, c0, c3, tail, sunDir, 135, 90, 45);
                     
                     ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, c0, c1, tip, sunDir, 255, 145, 30, true);
                     ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, c1, c2, tip, sunDir, 255, 145, 30, true);
                     ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, c2, c3, tip, sunDir, 255, 145, 30, true);
                     ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, c3, c0, tip, sunDir, 255, 145, 30, true);
                 }
    }
    
    public bool CheckHit(Vec3 targetCenter, float hitradius, double now)
    {
        for (int i = _arrows.Count - 1; i >= 0; i--)
        {
            float t = (float)(now - _arrows[i].spawnTime);
            Vec3 pos = new Vec3(_arrows[i].startPos.X + _arrows[i].startVel.X * t, _arrows[i].startPos.Y + _arrows[i].startVel.Y * t - 0.5f * 22f * t * t, _arrows[i].startPos.Z +  _arrows[i].startVel.Z * t);
            float dx = pos.X - targetCenter.X;
            float dy = pos.Y - targetCenter.Y;
            float dz = pos.Z - targetCenter.Z;
            if (dx * dx + dy * dy + dz * dz <= hitradius * hitradius)
            {
                _arrows.RemoveAt(i);
                return true;
            }
        }
        return false;
    }
}