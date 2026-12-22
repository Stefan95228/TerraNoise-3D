using Silk.NET.SDL;
using TerraNoise3D;


unsafe class Program
{
   
    
    static void Main(string[] args)
    { 
        const int width = 800;
        const int height = 600;
        var sdl = Sdl.GetApi();
        if (sdl.Init(Sdl.InitVideo) != 0) 
            throw new InvalidOperationException($"SDL initialization failed: {sdl.GetErrorS()}");
         var window = sdl.CreateWindow("TerraNoise 3D - Perlin Noise visualizer", Sdl.WindowposCentered, Sdl.WindowposCentered, width, height, (uint)WindowFlags.Shown);
         var renderer = sdl.CreateRenderer(window, - 1, (uint)RendererFlags.Accelerated);
         var texture = sdl.CreateTexture(renderer, (uint)PixelFormatEnum.Argb8888, (int)TextureAccess.Streaming,
             width, height);
         if (window == null || renderer == null || texture == null) Console.WriteLine(sdl.GetErrorS());
         var fb = new Framebuffer(width, height);
         Random rng = new Random();
         int seed = 42;
         PerlinNoise perlin = new PerlinNoise(256, seed);
         double scale = 0.015, offsetX = 0.0, offsetY = 0.0, sliceZ = 0.0;
         bool animateZ = true, biomeColors = true, running = true;
         double dt = 0.016;
         int ocataves = 5;
         bool ridgeMode = false;
                                
         while (running)
         {
             Event ev;
             while (sdl.PollEvent(&ev) != 0)
             {
                 if (ev.Type == (uint)EventType.Quit) running = false;
                 if (ev.Type == (uint)EventType.Keydown)
                 {
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeR)
                     {
                         seed = rng.Next();
                         perlin = new PerlinNoise(256, seed);
                     }
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeT) animateZ = !animateZ;
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeC) biomeColors = !biomeColors;
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeM) ridgeMode = !ridgeMode;
                     if (ev.Key.Keysym.Scancode >= Scancode.Scancode1 && ev.Key.Keysym.Scancode <= Scancode.Scancode8)
                     {
                         ocataves = (int)(ev.Key.Keysym.Scancode - Scancode.Scancode1) + 1;
                     }
                 }
             }

             byte* keys = sdl.GetKeyboardState(null);
             if (keys[(int)Scancode.ScancodeW] != 0) offsetY -= 140.0 * scale * dt;
             if (keys[(int)Scancode.ScancodeS] != 0) offsetY += 140.0 * scale * dt;
             if (keys[(int)Scancode.ScancodeA] != 0) offsetX -= 140.0 * scale * dt;
             if (keys[(int)Scancode.ScancodeD] != 0) offsetX += 140.0 * scale * dt;
             if (keys[(int)Scancode.ScancodeQ] != 0) scale *= 1.02;
             if (keys[(int)Scancode.ScancodeE] != 0) scale *= 0.98;

             if (animateZ) sliceZ += 0.45 * dt;
             for (int py = 0; py < height - 1; py+= 2)
             {
                 
                 for (int px = 0; px < width - 1; px+= 2)
                 {
                     
                     double n = ridgeMode ? perlin.RidgeNoise(px * scale + offsetX, py * scale + offsetY, sliceZ, ocataves) : perlin.FractalNoise(px * scale + offsetX, py * scale + offsetY, sliceZ, ocataves);
                     uint color;
                     if (!biomeColors)
                     {
                         byte R = (byte)(n * 255);
                         byte G = (byte)(n * 255);
                         byte B = (byte)(n * 255);
                         byte b  = (byte)(n * 255);
                        color = Framebuffer.PackColor(b, b, b);
                         
                     }
                     else
                     {
                         if (n < 0.38) color = Framebuffer.PackColor(20, 60, 145);
                         else if (n < 0.44) color = Framebuffer.PackColor(40, 115, 200);
                         else if (n < 0.48) color = Framebuffer.PackColor(225, 205, 145);
                         else if (n < 0.68) color = Framebuffer.PackColor(65, 155, 65);
                         else if (n < 0.82) color = Framebuffer.PackColor(120, 115, 110);
                         else color = Framebuffer.PackColor(245, 248, 255);
                     }
                     
                     fb.FillBlock2x2(px, py, color);
                 }
                 

                
             }

             fixed (uint* ptr = fb.Pixels)
             {
                 sdl.UpdateTexture(texture, null, ptr, width * sizeof(uint));
             }

             sdl.RenderCopy(renderer, texture, null, null);
             sdl.RenderPresent(renderer);




         }
         sdl.DestroyTexture(texture);
         sdl.DestroyRenderer(renderer);
         sdl.DestroyWindow(window);        
         sdl.Quit();
    }
}