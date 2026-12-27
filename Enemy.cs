namespace TerraNoise3D;

public class Enemy
{
    private readonly List<(int Hp, Vec3 enemyVel, Vec3 attackVel)> _enemies = new();
    public void UpdateEnemy(PerlinNoise perlin, Vec3 camPos, float camYaw, float camPitch, double scale, int ocataves, bool ridgeMode, 
        float heightScale, float seaLevel, float now)
    {
        var playerlocX = (int)MathF.Floor(camPos.X / 24f);
        var playerLocZ = (int)MathF.Floor(camPos.Z / 24f);
        // logic for when player is in 14 meter radius call HelperFunc. with if (dx * dx + dz * dz <= 14.0f * 14.0f)
    }

    public void HelperFunc(PerlinNoise perlin, Vec3 camPos, float camYaw, float camPitch, double scale, int ocataves,
        bool ridgeMode, float heightScale, float seaLevel, float now)
    {
        // logic for enemy running towards player and when colliding player loses life. Also when hit by arrow 3x enemy dies.
       
        
    }

    public void DrawEnemy(Framebuffer fb, PerlinNoise perlin, Vec3 camPos, float camYaw, float camPitch, double scale, int ocataves, 
        bool ridgeMode, float heightScale, float seaLevel, Vec3 sunDir, float now)
    {
        // logiv=c for drawing enemy as a paramide
    }
}