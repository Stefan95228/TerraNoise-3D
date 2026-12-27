using System.Diagnostics;
using System.Globalization;
using System.Net;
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
         double scale = 0.025, offsetX = 0.0, offsetZ = 0.0, sliceZ = 0.0;
         bool animateZ = true, biomeColors = true, running = true;
         int ocataves = 5;
         bool ridgeMode = false;
         bool view3D = true;
         bool needsRebuild = true;
         Vec3 camPos = new Vec3(0f, 18f, -15f);
         float camYaw = 0f;
         float heightScale = 18f;
         float seaLevel = 0.42f;
         float camPitch = -.35f;
         Vec3 sunDir = new Vec3(0.5f, 0.8f, -0.3f).Normalize();
         var terrain = new TerrainMesh();
         var shrines = new ShrineManager();
         var nature = new  NatureManager();
         var arrows = new Arrows();
         var enemy = new Enemy();
         var sw = Stopwatch.StartNew();
         double lastTime = 0.0;
         int lastGridX = int.MaxValue;
         int lastGridZ = int.MaxValue;
         float verticalVel = 0f;
         float stamina = 1.0f;
         float maxStamina = 1.0f;
         float eyeHeight = 2.2f;
         bool isGrounded = false;
         bool isGliding = false;
         bool staminaExhausted = false;
         int playerHearts = 5;
         float hitCoolDown = 0f;
         
         
         
                                
         while (running)
         {
             
             double now = sw.Elapsed.TotalSeconds;
             float dt = (float)Math.Min(0.05, now - lastTime);
             lastTime = now;
             
             Event ev;
             while (sdl.PollEvent(&ev) != 0)
             {
                 if (ev.Type == (uint)EventType.Quit) running = false;
                 if (ev.Type == (uint)EventType.Keydown)
                 {
                     if (ev.Key.Repeat != 0) continue;
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeR)
                     {
                         seed = rng.Next();
                         perlin = new PerlinNoise(256, seed);
                         needsRebuild = true;
                         shrines.ResetShrines();
                     }
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeT) animateZ = !animateZ;
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeC) biomeColors = !biomeColors;
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeM)
                     {
                         ridgeMode = !ridgeMode;
                         needsRebuild = true;
                     }
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeV) view3D = !view3D;
                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeSpace)
                     {
                         if (isGrounded)
                         {
                             verticalVel = 14f;
                             isGrounded = false;
                         }
                         else if (!isGliding && stamina > 0.05f && !staminaExhausted)
                         {
                             isGliding = !isGliding;
                         }
                     }
                     if (ev.Key.Keysym.Scancode >= Scancode.Scancode1 && ev.Key.Keysym.Scancode <= Scancode.Scancode8)
                     {
                         ocataves = (int)(ev.Key.Keysym.Scancode - Scancode.Scancode1) + 1;
                         needsRebuild = true;
                     }

                     if (ev.Key.Keysym.Scancode == Scancode.ScancodeK)
                     {
                         arrows.IsShooting(camPos, camYaw, camPitch, now);
                     }

                     
                 }
             }
             

             byte* keys = sdl.GetKeyboardState(null);

             if (view3D)
             {
                 int camGridX = (int)MathF.Floor(camPos.X / 1.2f);
                 int camGridZ = (int)MathF.Floor(camPos.Z / 1.2f);
                 if (Math.Abs(camGridX - lastGridX) >= 4 || Math.Abs(camGridZ - lastGridZ) >= 4)
                 {
                     needsRebuild = true;
                 }

                 float turnSpeed = 1.6f * dt;
                 if (keys[(int)Scancode.ScancodeLeft] != 0) camYaw -= turnSpeed;
                 if (keys[(int)Scancode.ScancodeRight] != 0) camYaw += turnSpeed;
                 if (keys[(int)Scancode.ScancodeUp] != 0) camPitch = Math.Clamp(camPitch + turnSpeed, -1.3f, 1.3f);
                 if (keys[(int)Scancode.ScancodeDown] != 0) camPitch = Math.Clamp(camPitch - turnSpeed, -1.3f, 1.3f);

                 float moveSpeed;
                 Vec3 forward = new Vec3(MathF.Sin(camYaw), 0, MathF.Cos(camYaw));
                 Vec3 right = new Vec3(MathF.Cos(camYaw), 0, -MathF.Sin(camYaw));
                 bool sprinting = isGrounded && keys[(int)Scancode.ScancodeLshift] != 0 && stamina > 0.05f;
                 if (isGliding) moveSpeed = 10f * dt;
                 else if (sprinting && !staminaExhausted)
                 {
                     moveSpeed = 11f * dt;
                     stamina = Math.Max(0f, stamina - 0.28f * dt);
                 } 
                 else moveSpeed = 6f * dt;
                 if (keys[(int)Scancode.ScancodeW] != 0) camPos = camPos + forward * moveSpeed;
                 if (keys[(int)Scancode.ScancodeS] != 0) camPos = camPos - forward * moveSpeed;
                 if (keys[(int)Scancode.ScancodeA] != 0) camPos = camPos - right * moveSpeed;
                 if (keys[(int)Scancode.ScancodeD] != 0) camPos = camPos +  right * moveSpeed;

                 if (isGliding && stamina > 0f && !staminaExhausted)
                 {
                     verticalVel = Math.Max(verticalVel - 12f * dt, -3.2f);
                     stamina = Math.Max(0f, stamina - 0.14f * dt);
                     if (stamina <= 0f)
                     {
                         isGliding = false;
                         staminaExhausted = true;
                     }
                 }
                 else
                 {
                     verticalVel -= 32f * dt;
                     if (isGrounded && !sprinting)
                     {
                         stamina = Math.Min(maxStamina, stamina + 0.35f * dt);
                         if (stamina >= maxStamina) staminaExhausted = false;
                     }

                 }
                 camPos.Y += verticalVel * dt;
                 float groundY = TerrainMesh.SampleHeight(perlin, camPos.X, camPos.Z, scale, ocataves, ridgeMode, heightScale, seaLevel) + eyeHeight;
                 if (camPos.Y <= groundY)
                 {
                     camPos.Y = groundY;
                     verticalVel = 0f;
                     isGrounded = true;
                     isGliding = false;
                 }
                 else
                 {
                     isGrounded = false;
                 }

                 if (shrines.UpdateShrines(perlin, seed, camPos, ocataves, scale, ridgeMode, heightScale, seaLevel))
                 {
                     maxStamina += 0.15f;
                     stamina = maxStamina;
                 }
                 nature.UpdateNature(perlin, seed, ref camPos, camYaw, scale, ocataves, ridgeMode, heightScale, seaLevel, ref stamina, maxStamina, ref staminaExhausted, dt);
                 arrows.UpdateArrows(perlin, camPos, camYaw, camPitch, ocataves, heightScale, seaLevel, ridgeMode, scale, now);
                 enemy.UpdateEnemy(perlin, seed, ref camPos, camYaw, camPitch, scale, ocataves, ridgeMode, heightScale, seaLevel, dt, arrows, now, ref playerHearts, ref hitCoolDown);
                 
                 if (keys[(int)Scancode.ScancodeZ] != 0)
                 {
                     seaLevel = Math.Clamp(seaLevel - 0.15f * dt, 0.1f, 0.8f);
                     needsRebuild = true;
                 }

                 if (keys[(int)Scancode.ScancodeX] != 0)
                 {
                     seaLevel  = Math.Clamp(seaLevel + 0.15f * dt, 0.1f, 0.8f);
                     needsRebuild = true;
                 }

                 if (needsRebuild)
                 {
                     terrain.GenerateMesh(perlin, camGridX, camGridZ, scale, ocataves, ridgeMode, heightScale, seaLevel);
                     lastGridX = camGridX;
                     lastGridZ = camGridZ;
                     needsRebuild = false;
                 }
                 
                 fb.Clear(Framebuffer.PackColor(135, 195, 245));
                 terrain.RenderMesh(fb, camPos, camYaw, camPitch, sunDir);
                 shrines.DrawShrines(fb, perlin, seed, camPos, camYaw, camPitch, ridgeMode, heightScale, seaLevel, ocataves, scale, sunDir, (float)now);
                 nature.DrawNature(fb, perlin, seed, camPos, camYaw, camPitch, ridgeMode, heightScale, seaLevel, scale, ocataves, sunDir, (float)now, groundY);
                 enemy.DrawEnemy(fb, perlin, camPos, camYaw, camPitch, scale, ocataves, ridgeMode, heightScale, seaLevel, sunDir, dt);
                 arrows.DrawArrows(fb, perlin, camPos, camYaw, camPitch, ocataves, heightScale, seaLevel, ridgeMode, scale, sunDir, now);
                 var bearings = shrines.GetShrines(perlin, seed, camPos, camYaw, scale, ocataves, ridgeMode,
                     heightScale, seaLevel);
                 fb.DrawHorizonCompass(camYaw, bearings);
                 fb.DrawText("SHRINES", 16, 16, 2, Framebuffer.PackColor(255, 220, 90));
                 fb.DrawNumber(shrines.ActiveShrineCount, 136, 16, 2, Framebuffer.PackColor(255, 245, 200));
                 fb.DrawText(ridgeMode ? "RIDGE" : "FBM", 16, 34, 2, Framebuffer.PackColor(220, 235, 250));
                 fb.DrawText("HP", 16, 52, 2, Framebuffer.PackColor(244, 232, 123));
                 fb.DrawNumber(playerHearts, 136, 52, 2, Framebuffer.PackColor(244, 232, 123));
                 if (stamina < maxStamina || isGliding) fb.DrawStaminaWheel(460, 260, stamina, maxStamina);
             }
             else
             {
                 if (keys[(int)Scancode.ScancodeW] != 0) offsetZ -= 140.0 * scale * dt;
                 if (keys[(int)Scancode.ScancodeS] != 0) offsetZ += 140.0 * scale * dt;
                 if (keys[(int)Scancode.ScancodeA] != 0) offsetX -= 140.0 * scale * dt;
                 if (keys[(int)Scancode.ScancodeD] != 0) offsetX += 140.0 * scale * dt;


                 for (int py = 0; py < height - 1; py += 2)
                 {

                     for (int px = 0; px < width - 1; px += 2)
                     {

                         double n = ridgeMode
                             ? perlin.RidgeNoise(px * scale + offsetX, py * scale + offsetZ, sliceZ, ocataves)
                             : perlin.FractalNoise(px * scale + offsetX, py * scale + offsetZ, sliceZ, ocataves);
                         uint color;
                         if (!biomeColors)
                         {
                             byte R = (byte)(n * 255);
                             byte G = (byte)(n * 255);
                             byte B = (byte)(n * 255);
                             byte b = (byte)(n * 255);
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