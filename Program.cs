using System.Diagnostics;
using Silk.NET.SDL;
using TerraNoise3D;

internal unsafe  class Program
{
    private static void Main(string[] args)
    {
        const int width = 800;
        const int height = 600;
        var sdl = Sdl.GetApi();
        if (sdl.Init(Sdl.InitVideo) != 0)
            throw new InvalidOperationException($"SDL initialization failed: {sdl.GetErrorS()}");
        var window = sdl.CreateWindow("TerraNoise 3D - Perlin Noise visualizer", Sdl.WindowposCentered,
            Sdl.WindowposCentered, width, height, (uint)WindowFlags.Shown);
        var renderer = sdl.CreateRenderer(window, -1, (uint)(RendererFlags.Accelerated | RendererFlags.Presentvsync));
        var texture = sdl.CreateTexture(renderer, (uint)PixelFormatEnum.Argb8888, (int)TextureAccess.Streaming,
            width, height);
        if (window == null || renderer == null || texture == null) Console.WriteLine(sdl.GetErrorS());


        var seed = 42;
        var ocataves = 5;
        var playerHearts = 5;
        var lastGridX = int.MaxValue;
        var lastGridZ = int.MaxValue;

        var rng = new Random();
        var perlin = new PerlinNoise(256, seed);

        var camYaw = 0f;
        var heightScale = 18f;
        var seaLevel = 0.42f;
        var camPitch = -.35f;
        var verticalVel = 0f;
        var stamina = 1.0f;
        var maxStamina = 1.0f;
        var eyeHeight = 2.2f;
        var hitCoolDown = 0f;

        var lastTime = 0.0;
        double scale = 0.025, offsetX = 0.0, offsetZ = 0.0, sliceZ = 0.0;

        var fb = new Framebuffer(width, height);
        var terrain = new TerrainMesh();
        var shrines = new ShrineManager();
        var nature = new NatureManager();
        var arrows = new Arrows();
        var enemy = new Enemy();
        var sw = Stopwatch.StartNew();

        var sunDir = new Vec3(0.5f, 0.8f, -0.3f).Normalize();
        var camPos = new Vec3(0f, 18f, -15f);

        var animateZ = true;
        var biomeColors = true;
        var running = true;
        var ridgeMode = false;
        var view3D = true;
        var needsRebuild = true;
        var isGrounded = false;
        var isGliding = false;
        var staminaExhausted = false;
        var gameOver = false;
        var onTitleScreem = true;


        while (running)
        {
            var now = sw.Elapsed.TotalSeconds;
            var dt = (float)Math.Min(0.05, now - lastTime);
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
                        enemy.EnemyReset();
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

                    if (ev.Key.Keysym.Scancode >= Scancode.Scancode1 &&
                        ev.Key.Keysym.Scancode <= Scancode.Scancode8)
                    {
                        ocataves = ev.Key.Keysym.Scancode - Scancode.Scancode1 + 1;
                        needsRebuild = true;
                    }

                    if (ev.Key.Keysym.Scancode == Scancode.ScancodeK)
                        arrows.IsShooting(camPos, camYaw, camPitch, now);

                    if (ev.Key.Keysym.Scancode == Scancode.ScancodeReturn)
                    {
                        if (gameOver)
                        {
                            playerHearts = 5;
                            camPos = new Vec3(0f, 18f, -15f);
                            enemy.EnemyReset();
                            shrines.ResetShrines();
                            stamina = maxStamina;
                            gameOver = false;
                        }
                        else if (onTitleScreem)
                        {
                            onTitleScreem = false;
                            camYaw = 0f;
                            camPitch = -0.35f;
                            camPos = new Vec3(0f, 18f, -15f);
                            needsRebuild = true;
                            enemy.EnemyReset();
                        }
                    }
                        
                        

                    if (ev.Key.Keysym.Scancode == Scancode.ScancodeT)
                    {
                        onTitleScreem = false;
                        camYaw = 0f;
                        camPitch = -0.35f;
                        camPos = new Vec3(0f, 18f, -15f);
                        needsRebuild = true;
                        enemy.EnemyReset();
                    }
                }
            }

            if (!gameOver)
            {
                var keys = sdl.GetKeyboardState(null);

                if (view3D)
                {
                    var camGridX = (int)MathF.Floor(camPos.X / 1.2f);
                    var camGridZ = (int)MathF.Floor(camPos.Z / 1.2f);
                    if (Math.Abs(camGridX - lastGridX) >= 4 || Math.Abs(camGridZ - lastGridZ) >= 4)
                        needsRebuild = true;
                    if (needsRebuild)
                    {
                        terrain.GenerateMesh(perlin, camGridX, camGridZ, scale, ocataves, ridgeMode, heightScale,
                            seaLevel);
                        lastGridX = camGridX;
                        lastGridZ = camGridZ;
                        needsRebuild = false;
                    }
                    if (!onTitleScreem)
                    {
                        

                        var turnSpeed = 1.6f * dt;
                        if (keys[(int)Scancode.ScancodeLeft] != 0) camYaw -= turnSpeed;
                        if (keys[(int)Scancode.ScancodeRight] != 0) camYaw += turnSpeed;
                        if (keys[(int)Scancode.ScancodeUp] != 0)
                            camPitch = Math.Clamp(camPitch + turnSpeed, -1.3f, 1.3f);
                        if (keys[(int)Scancode.ScancodeDown] != 0)
                            camPitch = Math.Clamp(camPitch - turnSpeed, -1.3f, 1.3f);

                        float moveSpeed;
                        var forward = new Vec3(MathF.Sin(camYaw), 0, MathF.Cos(camYaw));
                        var right = new Vec3(MathF.Cos(camYaw), 0, -MathF.Sin(camYaw));
                        var sprinting = isGrounded && keys[(int)Scancode.ScancodeLshift] != 0 && stamina > 0.05f;
                        if (isGliding)
                        {
                            moveSpeed = 10f * dt;
                        }
                        else if (sprinting && !staminaExhausted)
                        {
                            moveSpeed = 11f * dt;
                            stamina = Math.Max(0f, stamina - 0.28f * dt);
                        }
                        else
                        {
                            moveSpeed = 6f * dt;
                        }

                        if (keys[(int)Scancode.ScancodeW] != 0) camPos = camPos + forward * moveSpeed;
                        if (keys[(int)Scancode.ScancodeS] != 0) camPos = camPos - forward * moveSpeed;
                        if (keys[(int)Scancode.ScancodeA] != 0) camPos = camPos - right * moveSpeed;
                        if (keys[(int)Scancode.ScancodeD] != 0) camPos = camPos + right * moveSpeed;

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
                        var groundY = TerrainMesh.SampleHeight(perlin, camPos.X, camPos.Z, scale, ocataves, ridgeMode,
                            heightScale, seaLevel) + eyeHeight;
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

                        if (shrines.UpdateShrines(perlin, seed, camPos, ocataves, scale, ridgeMode, heightScale,
                                seaLevel))
                        {
                            maxStamina += 0.15f;
                            stamina = maxStamina;
                        }

                        nature.UpdateNature(perlin, seed, ref camPos, camYaw, scale, ocataves, ridgeMode, heightScale,
                            seaLevel, ref stamina, maxStamina, ref staminaExhausted, dt);
                        arrows.UpdateArrows(perlin, camPos, camYaw, camPitch, ocataves, heightScale, seaLevel,
                            ridgeMode,
                            scale, now);
                        enemy.UpdateEnemy(perlin, seed, ref camPos, camYaw, camPitch, scale, ocataves, ridgeMode,
                            heightScale, seaLevel, dt, arrows, now, ref playerHearts, ref hitCoolDown, ref gameOver);

                        if (keys[(int)Scancode.ScancodeZ] != 0)
                        {
                            seaLevel = Math.Clamp(seaLevel - 0.15f * dt, 0.1f, 0.8f);
                            needsRebuild = true;
                        }

                        if (keys[(int)Scancode.ScancodeX] != 0)
                        {
                            seaLevel = Math.Clamp(seaLevel + 0.15f * dt, 0.1f, 0.8f);
                            needsRebuild = true;
                        }
                        fb.Clear(Framebuffer.PackColor(135, 195, 245));
                        terrain.RenderMesh(fb, camPos, camYaw, camPitch, sunDir);
                        shrines.DrawShrines(fb, perlin, seed, camPos, camYaw, camPitch, ridgeMode, heightScale, seaLevel,
                            ocataves, scale, sunDir, (float)now);
                        nature.DrawNature(fb, perlin, seed, camPos, camYaw, camPitch, ridgeMode, heightScale, seaLevel,
                            scale, ocataves, sunDir, (float)now, groundY);
                        enemy.DrawEnemy(fb, perlin, camPos, camYaw, camPitch, scale, ocataves, ridgeMode, heightScale,
                            seaLevel, sunDir, dt);
                        arrows.DrawArrows(fb, perlin, camPos, camYaw, camPitch, ocataves, heightScale, seaLevel, ridgeMode,
                            scale, sunDir, now);
                        var bearings = shrines.GetShrines(perlin, seed, camPos, camYaw, scale, ocataves, ridgeMode,
                            heightScale, seaLevel);
                        fb.DrawHorizonCompass(camYaw, bearings);
                        fb.DrawText("SHRINES", 16, 16, 2, Framebuffer.PackColor(255, 220, 90));
                        fb.DrawNumber(shrines.ActiveShrineCount, 136, 16, 2, Framebuffer.PackColor(255, 245, 200));
                        fb.DrawText(ridgeMode ? "RIDGE" : "FBM", 16, 34, 2, Framebuffer.PackColor(220, 235, 250));
                        fb.DrawText("HP", 16, 52, 2, Framebuffer.PackColor(244, 232, 123));
                        fb.DrawNumber(playerHearts, 136, 52, 2, Framebuffer.PackColor(244, 232, 123));
                        
                        
                    }
                    else
                    {
                        camYaw += 0.22f * dt;
                        camPos = new Vec3(MathF.Sin(camYaw) * 28f, 34f, MathF.Cos(camYaw) * 28f);
                        camPitch = -0.52f;
                        fb.Clear(Framebuffer.PackColor(135, 195, 245));
                        terrain.RenderMesh(fb, camPos, camYaw + MathF.PI, camPitch, sunDir);
                        shrines.DrawShrines(fb, perlin, seed, camPos, camYaw + MathF.PI, camPitch, ridgeMode, heightScale, seaLevel,
                            ocataves, scale, sunDir, (float)now);
                        nature.DrawNature(fb, perlin, seed, camPos, camYaw + MathF.PI, camPitch, ridgeMode, heightScale, seaLevel,
                            scale, ocataves, sunDir, (float)now, 0f);
                        fb.DrawText("TERRANOISE 3D", 210, 175, 4, Framebuffer.PackColor(255, 220, 90));
                        fb.DrawText("PRESS T TO EXPLORE", 225, 255, 2, Framebuffer.PackColor(245, 245, 245));
                        fb.DrawText("WASD TO MOVE SPACE TO GLIDE K FOR BOW R FOR SEED AND M TO RIDGE", 28, 520, 2, Framebuffer.PackColor(210, 235, 255));
                        ridgeMode = true;

                    }
                    
                    if (stamina < maxStamina || isGliding) fb.DrawStaminaWheel(460, 260, stamina, maxStamina);

                    
                }
                else
                {
                    if (keys[(int)Scancode.ScancodeW] != 0) offsetZ -= 140.0 * scale * dt;
                    if (keys[(int)Scancode.ScancodeS] != 0) offsetZ += 140.0 * scale * dt;
                    if (keys[(int)Scancode.ScancodeA] != 0) offsetX -= 140.0 * scale * dt;
                    if (keys[(int)Scancode.ScancodeD] != 0) offsetX += 140.0 * scale * dt;


                    for (var py = 0; py < height - 1; py += 2)
                    for (var px = 0; px < width - 1; px += 2)
                    {
                        var n = ridgeMode
                            ? perlin.RidgeNoise(px * scale + offsetX, py * scale + offsetZ, sliceZ, ocataves)
                            : perlin.FractalNoise(px * scale + offsetX, py * scale + offsetZ, sliceZ, ocataves);
                        uint color;
                        if (!biomeColors)
                        {
                            var R = (byte)(n * 255);
                            var G = (byte)(n * 255);
                            var B = (byte)(n * 255);
                            var b = (byte)(n * 255);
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
            else
            {
                fb.DrawText("GAME OVER", 300, 250, 5, Framebuffer.PackColor(235, 55, 65));
                fb.DrawText("PRESS ENTER TO RESTART", 300, 300, 2, Framebuffer.PackColor(240, 240, 240));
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