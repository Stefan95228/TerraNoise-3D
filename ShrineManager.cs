using System.Collections.Generic;
namespace TerraNoise3D;

public class ShrineManager
{
    private readonly HashSet<(int, int)> _activatedShrines = new();
    public int ActiveShrineCount => _activatedShrines.Count;
    public void ResetShrines() => _activatedShrines.Clear();
    
    public bool TryToGetShrineInRegion(PerlinNoise perlin, int seed, int regionX, int regionZ, double scale,
             int ocataves, bool ridgeMode, float heightScale, float seaLevel, out Vec3 shrinePos, out bool isActivated)
         {
             int hash = HashCode.Combine(seed, regionX, regionZ);
             var regionRNG = new Random(hash);

             float wx = regionX * 60f + (float)(regionRNG.NextDouble() * 50.0 + 5.0);
             float wz = regionZ * 60f + (float)(regionRNG.NextDouble() * 50.0 + 5.0);
             float groundY = TerrainMesh.SampleHeight(perlin, wx, wz, scale, ocataves, ridgeMode, heightScale, seaLevel);
             if (groundY <= 0.3f)
             {
                 shrinePos = default;
                 isActivated = false;
                 return false;
             }
             else
             {
                 shrinePos = new Vec3(wx, groundY, wz);
                 isActivated = true;
                 return true;
             }

         }
    
}
