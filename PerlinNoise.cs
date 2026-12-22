namespace TerraNoise3D;

public class PerlinNoise
{
    public static readonly (double x, double y, double z)[] PerlinTable =
    {
        (1, 1, 0), (-1, 1, 0), (1, -1, 0), (-1, -1, 0), (1, 0, 1), (-1, 0, 1), (1, 0, -1), (-1, 0, -1), (0, 1, 1),
        (0, -1, 1), (0, 1, -1), (0, -1, -1)
    };

    public readonly int[] shuffledNumbers;
    public readonly int tableSize;

    public PerlinNoise(int tableSize = 256, int seed = 0)
    {
        this.tableSize = tableSize;
        shuffledNumbers = new int[tableSize];
        for (var i = 0; i < tableSize; i++) shuffledNumbers[i] = i;

        var rand = new Random(seed);
        for (var i = tableSize - 1; i > 0; i--)
        {
            var randomIndex = rand.Next(i + 1);
            (shuffledNumbers[i], shuffledNumbers[randomIndex]) = (shuffledNumbers[randomIndex], shuffledNumbers[i]);
        }
    }

    public double Noise(double x, double y, double z)
    {
        var x0 = (int)Math.Floor(x);
        var x1 = x0 + 1;

        var y0 = (int)Math.Floor(y);
        var y1 = y0 + 1;

        var z0 = (int)Math.Floor(z);
        var z1 = z0 + 1;

        var localX = x - x0;
        var localY = y - y0;
        var localZ = z - z0;

        var c000 = GetCornerInfluence(x0, y0, z0, localX, localY, localZ);
        var c100 = GetCornerInfluence(x1, y0, z0, localX - 1.0, localY, localZ);
        var c010 = GetCornerInfluence(x0, y1, z0, localX, localY - 1.0, localZ);
        var c110 = GetCornerInfluence(x1, y1, z0, localX - 1.0, localY - 1.0, localZ);

        var c001 = GetCornerInfluence(x0, y0, z1, localX, localY, localZ - 1.0);
        var c101 = GetCornerInfluence(x1, y0, z1, localX - 1.0, localY, localZ - 1.0);
        var c011 = GetCornerInfluence(x0, y1, z1, localX, localY - 1.0, localZ - 1.0);
        var c111 = GetCornerInfluence(x1, y1, z1, localX - 1.0, localY - 1.0, localZ - 1.0);

        var smoothX = SmoothStep(localX);
        var smoothY = SmoothStep(localY);
        var smoothZ = SmoothStep(localZ);

        var bottomFront = Lerp(c000, c100, smoothX);
        var bottomBack = Lerp(c010, c110, smoothX);
        var topFront = Lerp(c001, c101, smoothX);
        var topBack = Lerp(c011, c111, smoothX);

        var bottom = Lerp(bottomFront, bottomBack, smoothY);
        var top = Lerp(topFront, topBack, smoothY);

        var finalResult = Lerp(bottom, top, smoothZ);
        return (finalResult + 1.0) / 2.0;
    }

    public double GetCornerInfluence(int gridX, int gridY, int gridZ, double distX, double distY, double distZ)
    {
        var hashX = shuffledNumbers[Wrap(gridX, tableSize)];
        var hashY = shuffledNumbers[Wrap(gridY + hashX, tableSize)];
        var hashZ = shuffledNumbers[Wrap(gridZ + hashY, tableSize)];

        var arrow = PerlinTable[hashZ % PerlinTable.Length];
        return arrow.x * distX + arrow.y * distY + arrow.z * distZ;
    }

    public static double SmoothStep(double t)
    {
        return t * t * t * (t * (t * 6 - 15) + 10);
    }

    public static double Lerp(double a, double b, double t)
    {
        return a + t * (b - a);
    }

    public static int Wrap(int index, int size)
    {
        return (index % size + size) % size;
    }

    public double FractalNoise(double x, double y, double z, int octaves = 5, double persistence = 0.5,
        double lacunarity = 2.0)
    {
        double total = 0.0;
        double frequency = 1.0;
        double amplitude = 1.0;
        double maxValue = 0.0;

        for (int i = 0; i < octaves; i++)
        {
            total += Noise(x + frequency, y * frequency, z) * amplitude;
            maxValue += amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;
        }
        return total / maxValue;
    }

    public double RidgeNoise(double x, double y, double z, int octaves = 5, double persistence = 0.5,
        double lacunarity = 2.0)
    {
        double total = 0.0;
        double frequency = 1.0;
        double amplitude = 1.0;
        double maxValue = 0.0;

        for (int i = 0; i < octaves; i++)
        {
            double n = Noise(x * frequency, y * frequency, z);
            double ridge = 1.0 - Math.Abs(n * 2.0 - 1.0);
            ridge *= ridge;
            total += ridge * amplitude;
            maxValue += amplitude;
            amplitude *= persistence;
            frequency *= lacunarity;

        }

        return total / maxValue;
    }
}