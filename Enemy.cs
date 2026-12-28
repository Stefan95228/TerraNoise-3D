namespace TerraNoise3D;

public class Enemy
{
    private readonly List<EnemyData> _enemies = new();
    private readonly HashSet<(int, int)> _enemiesSpawned = new();

    public void UpdateEnemy(PerlinNoise perlin, int seed, ref Vec3 camPos, float camYaw, float camPitch, double scale,
        int ocataves, bool ridgeMode,
        float heightScale, float seaLevel, float dt, Arrows arrowManager, double now, ref int playerHearts,
        ref float hitCoolDown, ref bool gameOver)
    {
        var playerLocX = (int)MathF.Floor(camPos.X / 60f);
        var playerLocZ = (int)MathF.Floor(camPos.Z / 60f);
        for (var rz = playerLocZ - 1; rz <= playerLocZ + 1; rz++)
        for (var rx = playerLocX - 1; rx <= playerLocX + 1; rx++)
        {
            if (_enemiesSpawned.Contains((rx, rz)))
            {
                continue;
            }

            if (ShrineManager.TryToGetShrineInRegion(perlin, seed, rx, rz, scale, ocataves, ridgeMode, heightScale,
                    seaLevel, out var shrinePos, out var isActivated) && !isActivated)
            {
                _enemiesSpawned.Add((rx, rz));
                Vec3 spawnPos = new Vec3(shrinePos.X + 6f, shrinePos.Y, shrinePos.Z);
                _enemies.Add(new EnemyData { enemyPos = spawnPos, Hp = 3 });
            }

        }

        hitCoolDown = Math.Max(0f, hitCoolDown - dt);
    for (int i = _enemies.Count - 1; i >= 0; i--)
        {
            
            
                float dx = camPos.X - _enemies[i].enemyPos.X;
                float dz = camPos.Z - _enemies[i].enemyPos.Z;
                float distSqr = dx * dx + dz * dz;
                if (distSqr <= 14.0f * 14.0f && distSqr > 1.2f * 1.2f)
                {
                    float distance = MathF.Sqrt(distSqr);
                    _enemies[i].enemyPos.X += (dx / distance) * 4.2f * dt;
                    _enemies[i].enemyPos.Z += (dz / distance) * 4.2f * dt;
                
                    _enemies[i].enemyPos.Y = TerrainMesh.SampleHeight(perlin, _enemies[i].enemyPos.X, _enemies[i].enemyPos.Z, scale, ocataves, ridgeMode, heightScale, seaLevel);
                }

                Vec3 chestPos = _enemies[i].enemyPos + new Vec3(0f, 1.3f, 0f);
                if (arrowManager.CheckHit(chestPos, 1.6f, now))
                {
                    _enemies[i].Hp -= 1;
                    if (_enemies[i].Hp <= 0)
                    {
                        _enemies.RemoveAt(i);
                        continue;
                    }
                }
                if (distSqr <= 1.6f * 1.6f && hitCoolDown <= 0)
                {
                    playerHearts -= 1;
                    hitCoolDown = 1.2f;
                    if (playerHearts <= 0)
                    {
                        playerHearts = 5;
                        gameOver =  true;
                    }
                }
            
        }
        // logic for when player is in 14 meter radius call HelperFunc. with if (dx * dx + dz * dz <= 14.0f * 14.0f)
    }

    public void HelperFunc(PerlinNoise perlin, int seed, int regionX, int regionZ, Vec3 camPos, float camYaw,
        float camPitch, double scale, int ocataves,
        bool ridgeMode, float heightScale, float seaLevel, float now)
    {
        // logic for enemy running towards player and when colliding player loses life. Also when hit by arrow 3x enemy dies.
        for (var i = _enemies.Count - 1; i >= 0; i--)
        {
           
        }
    }

    public void DrawEnemy(Framebuffer fb, PerlinNoise perlin, Vec3 camPos, float camYaw, float camPitch, double scale,
        int ocataves,
        bool ridgeMode, float heightScale, float seaLevel, Vec3 sunDir, float dt)
    {
        // logiv=c for drawing enemy as a paramide
        foreach (var enemy in _enemies)
        {
            float w = 0.9f;
            
            var u0 = new Vec3(enemy.enemyPos.X + w, enemy.enemyPos.Y, enemy.enemyPos.Z - w);
            var u1 = new Vec3(enemy.enemyPos.X - w, enemy.enemyPos.Y, enemy.enemyPos.Z - w);
            var u2 = new Vec3(enemy.enemyPos.X - w, enemy.enemyPos.Y, enemy.enemyPos.Z + w);
            var u3 = new Vec3(enemy.enemyPos.X + w, enemy.enemyPos.Y, enemy.enemyPos.Z + w);
            var highPeak = new Vec3(enemy.enemyPos.X, enemy.enemyPos.Y + 2.6f, enemy.enemyPos.Z);

            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u0, u1, highPeak, sunDir, 50, 140, 55);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u1, u2, highPeak, sunDir, 50, 140, 55);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u2, u3, highPeak, sunDir, 50, 140, 55);
            ShrineManager.DrawWorld(fb, camPos, camYaw, camPitch, u3, u0, highPeak, sunDir, 50, 140, 55);
        }
    }

    public class EnemyData
    {
        public Vec3 enemyPos;
        public int Hp = 3;
    }

    public void EnemyReset()
    {
        _enemies.Clear();
        _enemiesSpawned.Clear();
    }
}