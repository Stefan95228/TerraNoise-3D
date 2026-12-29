using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using TerraNoise3D;

Console.WriteLine("TerraNoise3D Web Ready");

public partial class WebGame
{
    [JSImport("isKeyDown", "main.js")]
    internal static partial bool IsKeyDown(string code);


    [JSImport("blitFrame", "main.js")]
    internal static partial void BlitFrame([JSMarshalAs<JSType.MemoryView>] Span<byte> pixels);

    private const int width = 800;
    private const int height = 600;

    private static int seed = 42,
        ocataves = 5,
        playerHearts = 5,
        lastGridX = int.MaxValue,
        lastGridZ = int.MaxValue;

    private static readonly Random rng = new();
    private static PerlinNoise perlin = new(256, seed);

    private static float camYaw;

    private static readonly float heightScale = 18f;

    private static float seaLevel = 0.42f,
        camPitch = -.35f,
        verticalVel,
        stamina = 1.0f;

    private static float maxStamina = 1.0f;
    private static readonly float eyeHeight = 2.2f;
    private static float hitCoolDown;

    private static double lastTime = -1.0;

    private static readonly double scale = 0.025;
    private static double offsetX, offsetZ;
    private static readonly double sliceZ = 0.0;

    private static readonly Framebuffer fb = new(width, height);
    private static readonly TerrainMesh terrain = new();
    private static readonly ShrineManager shrines = new();
    private static readonly NatureManager nature = new();
    private static readonly Arrows arrows = new();
    private static readonly Enemy enemy = new();


    private static readonly Vec3 sunDir = new Vec3(0.5f, 0.8f, -0.3f).Normalize();
    private static Vec3 camPos = new(0f, 18f, -15f);

    private static bool animateZ = true,
        biomeColors = true,
        running = true,
        ridgeMode,
        view3D = true,
        needsRebuild = true,
        isGrounded,
        isGliding;

    private static bool staminaExhausted;

    private static bool gameOver,
        onTitleScreem = true;

    private static readonly HashSet<string> _prevKeys = new();

    private static bool JustPressed(string code)
    {
        if (IsKeyDown(code)) return _prevKeys.Add(code);

        _prevKeys.Remove(code);
        return false;
    }

    [JSExport]
    internal static void Tick(double now)
    {
        if (lastTime < 0) lastTime = now;
        var dt = (float)Math.Min(0.05f, now - lastTime);
        lastTime = now;


        if (JustPressed("KeyR"))
        {
            seed = rng.Next();
            perlin = new PerlinNoise(256, seed);
            needsRebuild = true;
            shrines.ResetShrines();
            enemy.EnemyReset();
        }

       
        if (JustPressed("KeyC")) biomeColors = !biomeColors;
        if (JustPressed("KeyM"))
        {
            ridgeMode = !ridgeMode;
            needsRebuild = true;
        }

        if (JustPressed("KeyV")) view3D = !view3D;
        if (JustPressed("Space"))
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

        for (var i = 1; i <= 8; i++)
        {
            if (JustPressed($"Digit{i}"))
            {
                ocataves = i;
                needsRebuild = true;
            }
        }

        if (JustPressed("KeyK"))
            arrows.IsShooting(camPos, camYaw, camPitch, now);

        if (JustPressed("Enter"))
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


        if (JustPressed("KeyT"))
        {
            onTitleScreem = false;
            camYaw = 0f;
            camPitch = -0.35f;
            camPos = new Vec3(0f, 18f, -15f);
            needsRebuild = true;
            enemy.EnemyReset();
            animateZ = !animateZ;
        }


        if (!gameOver)
        {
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
                    if (IsKeyDown("ArrowLeft")) camYaw -= turnSpeed;
                    if (IsKeyDown("ArrowRight")) camYaw += turnSpeed;
                    if (IsKeyDown("ArrowUp"))
                        camPitch = Math.Clamp(camPitch + turnSpeed, -1.3f, 1.3f);
                    if (IsKeyDown("ArrowDown"))
                        camPitch = Math.Clamp(camPitch - turnSpeed, -1.3f, 1.3f);

                    float moveSpeed;
                    var forward = new Vec3(MathF.Sin(camYaw), 0, MathF.Cos(camYaw));
                    var right = new Vec3(MathF.Cos(camYaw), 0, -MathF.Sin(camYaw));
                    var sprinting = isGrounded && IsKeyDown("ShiftLeft") && stamina > 0.05f;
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

                    if (IsKeyDown("KeyW")) camPos = camPos + forward * moveSpeed;
                    if (IsKeyDown("KeyS")) camPos = camPos - forward * moveSpeed;
                    if (IsKeyDown("KeyA")) camPos = camPos - right * moveSpeed;
                    if (IsKeyDown("KeyD")) camPos = camPos + right * moveSpeed;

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

                    if (IsKeyDown("KeyZ"))
                    {
                        seaLevel = Math.Clamp(seaLevel - 0.15f * dt, 0.1f, 0.8f);
                        needsRebuild = true;
                    }

                    if (IsKeyDown("KeyX"))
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
                    shrines.DrawShrines(fb, perlin, seed, camPos, camYaw + MathF.PI, camPitch, ridgeMode, heightScale,
                        seaLevel,
                        ocataves, scale, sunDir, (float)now);
                    nature.DrawNature(fb, perlin, seed, camPos, camYaw + MathF.PI, camPitch, ridgeMode, heightScale,
                        seaLevel,
                        scale, ocataves, sunDir, (float)now, 0f);
                    fb.DrawText("TERRANOISE 3D", 210, 175, 4, Framebuffer.PackColor(255, 220, 90));
                    fb.DrawText("PRESS T TO EXPLORE", 225, 255, 2, Framebuffer.PackColor(245, 245, 245));
                    fb.DrawText("WASD TO MOVE SPACE TO GLIDE K FOR BOW R FOR SEED AND M TO RIDGE", 28, 520, 2,
                        Framebuffer.PackColor(210, 235, 255));
                    ridgeMode = true;
                }

                if (stamina < maxStamina || isGliding) fb.DrawStaminaWheel(460, 260, stamina, maxStamina);
            }
            else
            {
                if (IsKeyDown("KeyW")) offsetZ -= 140.0 * scale * dt;
                if (IsKeyDown("KeyS")) offsetZ += 140.0 * scale * dt;
                if (IsKeyDown("KeyA")) offsetX -= 140.0 * scale * dt;
                if (IsKeyDown("KeyD")) offsetX += 140.0 * scale * dt;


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

        BlitFrame(MemoryMarshal.AsBytes(fb.Pixels.AsSpan()));
    }

}