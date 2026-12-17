using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Luminance.Core.Graphics;

namespace DivineRoot.Content.Projectiles.BloodBow;

internal static class BloodVisuals
{
    private static readonly Color Crimson = new(125, 0, 15);
    private static readonly Color Scarlet = new(255, 12, 25);

    private static void Ribbon(IReadOnlyList<Vector2> points, Func<float, float> width,
        Color color, float opacity, bool additive = false, float roughness = 0.22f,
        float heat = 0f, float phase = 0f)
    {
        if (Main.dedServ || points.Count < 3 || opacity <= 0f || !ShaderManager.HasFinishedLoading)
            return;
        if (!ShaderManager.TryGetShader("DivineRoot.BloodFlow", out ManagedShader shader))
            shader = ShaderManager.GetShader("Luminance.StandardPrimitiveShader");
        shader.TrySetParameter("edgeRoughness", roughness);
        shader.TrySetParameter("coreHeat", heat);
        shader.TrySetParameter("flowPhase", phase);

        GraphicsDevice device = Main.instance.GraphicsDevice;
        BlendState oldBlend = device.BlendState;
        RasterizerState oldRasterizer = device.RasterizerState;
        Rectangle oldScissor = device.ScissorRectangle;
        DepthStencilState oldDepth = device.DepthStencilState;
        try
        {
            device.BlendState = additive ? BlendState.Additive : BlendState.AlphaBlend;
            device.DepthStencilState = DepthStencilState.None;
            PrimitiveRenderer.RenderTrail(points,
                new PrimitiveSettings(t => Math.Max(0.04f, width(t)),
                    t => color * (opacity * (0.82f + 0.18f * MathF.Sin(t * MathHelper.Pi))),
                    Smoothen: false, Shader: shader), Math.Clamp(points.Count, 24, 84));
        }
        finally
        {
            device.BlendState = oldBlend;
            device.RasterizerState = oldRasterizer;
            device.ScissorRectangle = oldScissor;
            device.DepthStencilState = oldDepth;
        }
    }

    private static float TrailShape(float t, float phase)
    {
        float nose = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(t / 0.095f, 0f, 1f));
        float tail = MathF.Pow(Math.Max(0f, 1f - t), 0.7f);
        return nose * tail * (1f + MathF.Sin(t * 31f + phase) * 0.14f +
            MathF.Sin(t * 71f - phase * 1.7f) * 0.08f);
    }

    public static void Trail(Projectile projectile, float scale = 1f)
    {
        Vector2 direction = projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 normal = direction.RotatedBy(MathHelper.PiOver2);
        var points = new List<Vector2>(projectile.oldPos.Length + 2)
        {
            projectile.Center + direction * 22f * scale,
            projectile.Center
        };
        float length = 22f * scale;
        Vector2 last = projectile.Center;
        float maxLength = 330f * scale;
        foreach (Vector2 old in projectile.oldPos)
        {
            if (old == Vector2.Zero)
                break;
            Vector2 next = old + projectile.Size * 0.5f;
            float distance = Vector2.Distance(last, next);
            if (distance < 0.1f)
                continue;
            if (length + distance >= maxLength)
            {
                points.Add(Vector2.Lerp(last, next, (maxLength - length) / distance));
                break;
            }
            points.Add(next);
            length += distance;
            last = next;
        }
        if (points.Count < 3)
            return;
        float phase = Main.GlobalTimeWrappedHourly * 5f + projectile.identity * 0.73f;
        float size = scale * MathHelper.Clamp(length / (70f * scale), 0.35f, 1f);

        Ribbon(points, t => 38f * size * TrailShape(t, phase), new Color(60, 0, 9), 0.85f,
            roughness: 0.33f, phase: phase);
        Ribbon(points, t => 46f * size * TrailShape(t, phase), Crimson, 0.42f, true,
            0.2f, 0f, phase);
        Ribbon(points, t => 27f * size * TrailShape(t, phase), Scarlet, 0.96f,
            roughness: 0.28f, heat: 0.16f, phase: phase);
        for (int side = -1; side <= 1; side += 2)
        {
            var torn = new Vector2[points.Count];
            for (int i = 0; i < torn.Length; i++)
            {
                float t = i / (float)(torn.Length - 1);
                float wave = MathF.Sin(t * 15f + phase * side) * 7f;
                torn[i] = points[i] + normal * side *
                    (MathF.Sin(t * MathHelper.Pi) * 18f +
                    MathF.Pow(t, 1.7f) * MathF.Sin(t * MathHelper.Pi * 0.8f) * 48f +
                    wave * t * 1.4f) * scale;
            }
            Ribbon(torn, t => 6f * size * TrailShape(t, phase + side), Crimson, 0.78f,
                roughness: 0.42f, phase: phase + side);
        }
        for (int drop = 0; drop < 4; drop++)
        {
            float travel = (phase * 0.11f + drop * 0.231f) % 1f;
            float t = 0.18f + travel * 0.7f;
            int index = Math.Clamp((int)(t * (points.Count - 1)), 1, points.Count - 1);
            float side = drop % 2 == 0 ? -1f : 1f;
            Vector2 center = points[index] + normal * side * (22f + travel * 35f) * scale;
            var fleck = new Vector2[5];
            for (int i = 0; i < fleck.Length; i++)
                fleck[i] = center - direction * i * 4f * scale +
                    normal * side * i * i * 0.2f * scale;
            Ribbon(fleck, x => MathF.Sin(x * MathHelper.Pi) * (2.6f - travel) * scale,
                drop % 2 == 0 ? Scarlet : Crimson, (1f - travel) * 0.8f,
                roughness: 0.25f, phase: drop);
        }
        Ribbon(points, t => 9f * size * TrailShape(t, phase), new Color(255, 35, 42),
            0.65f, true, 0.12f, 0.35f, phase);
    }

    private static void Orb(Vector2 center, Vector2 direction, float radius, float opacity)
    {
        var points = new Vector2[17];
        for (int i = 0; i < points.Length; i++)
            points[i] = center + direction * MathHelper.Lerp(-radius * 1.8f, radius * 1.8f, i / 16f);
        Ribbon(points, t => MathF.Sin(t * MathHelper.Pi) * radius, Scarlet, opacity,
            true, 0.05f, 0.5f);
        Ribbon(points, t => MathF.Sin(t * MathHelper.Pi) * radius * 0.3f,
            new Color(255, 140, 125), opacity * 0.8f, true, 0f, 0.6f);
    }

    public static void Spiral(Vector2 tip, Vector2 direction, float charge)
    {
        charge = MathHelper.Clamp(charge, 0f, 1f);
        Vector2 normal = direction.RotatedBy(MathHelper.PiOver2);
        float phase = charge * 12f + charge * charge * charge * 38f;
        float pulse = 0.85f + 0.15f * MathF.Sin(phase * 1.8f);
        for (int strand = 0; strand < 3; strand++)
        {
            var points = new Vector2[81];
            float sign = strand == 1 ? -1f : 1f;
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / (float)(points.Length - 1);
                float radius = MathHelper.Lerp(70f, 24f, charge) *
                    MathF.Pow(1f - t, 0.85f) + 3f;
                float angle = t * MathHelper.TwoPi * (2.3f + charge * 0.7f) +
                    phase * sign + strand * MathHelper.TwoPi / 3f;
                points[i] = tip + direction * (MathF.Cos(angle) * radius * 0.72f -
                    (1f - t) * (20f + charge * 15f)) +
                    normal * MathF.Sin(angle) * radius;
            }
            float strength = (0.4f + charge * 0.6f) * pulse;
            Ribbon(points, t => (3f + charge * 4f) * MathF.Sin(t * MathHelper.Pi),
                Crimson, strength * 0.9f, roughness: 0.25f, phase: strand * 2f);
            Ribbon(points, t => (5f + charge * 6f) * MathF.Sin(t * MathHelper.Pi),
                Scarlet, strength * 0.38f, true, 0.12f, 0.2f, strand * 2f);
            Ribbon(points, t => (1f + charge * 1.6f) * MathF.Sin(t * MathHelper.Pi),
                new Color(255, 80, 80), strength * 0.9f, true, 0.15f, 0.25f, strand * 2f);
        }
        Orb(tip, direction, (6f + charge * charge * 19f) * pulse, 0.35f + charge * 0.5f);
        for (int arc = 0; arc < 3; arc++)
        {
            var points = new Vector2[25];
            float radius = (48f - charge * 22f) * pulse;
            for (int i = 0; i < points.Length; i++)
            {
                float a = i / 24f * 1.1f - phase * 0.7f + arc * MathHelper.TwoPi / 3f;
                points[i] = tip + a.ToRotationVector2() * radius;
            }
            Ribbon(points, t => MathF.Sin(t * MathHelper.Pi) * (1f + charge * 2f),
                Scarlet, 0.3f + charge * 0.5f, true, 0.15f, 0.1f);
        }
    }

    public static void Flash(Vector2 tip, Vector2 direction, float progress)
    {
        if (progress < 0f || progress >= 1f)
            return;
        float fade = (1f - progress) * (1f - progress);
        Orb(tip, direction, 14f + progress * 65f, fade);
        Orb(tip, direction.RotatedBy(MathHelper.PiOver2), 8f + progress * 38f, fade * 0.6f);
    }

    public static void Burst(Vector2 center, float maxRadius, float progress)
    {
        progress = MathHelper.Clamp(progress, 0f, 1f);
        float fade = MathF.Pow(1f - progress, 1.15f);
        for (int ring = 0; ring < 3; ring++)
        {
            var points = new Vector2[81];
            float radius = MathHelper.Lerp(6f, maxRadius * (1f - ring * 0.17f),
                MathF.Sqrt(progress));
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i / 80f * MathHelper.TwoPi;
                float rough = 1f + MathF.Sin(angle * 11f + ring * 2f) * 0.04f +
                    MathF.Sin(angle * 19f - progress * 11f) * 0.035f;
                points[i] = center + angle.ToRotationVector2() * radius * rough;
            }
            Ribbon(points, t => (13f - ring * 3f) * fade + 0.1f,
                ring == 0 ? new Color(200, 0, 20) : Scarlet, fade * 0.9f, ring != 0,
                0.32f, 0.2f, ring * 2f);
        }
        for (int ray = 0; ray < 12; ray++)
        {
            float angle = ray * 2.399963f;
            Vector2 direction = angle.ToRotationVector2();
            float length = maxRadius * (0.65f + 0.3f * MathF.Sin(ray * 7f));
            var points = new Vector2[9];
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / 8f;
                points[i] = center + direction.RotatedBy(MathF.Sin(t * 5f + ray) * 0.11f) *
                    (MathF.Sqrt(progress) * length + t * length * 0.45f);
            }
            Ribbon(points, t => MathF.Sin(t * MathHelper.Pi) * 6f * fade,
                Scarlet, fade * 0.8f, true, 0.38f, 0.1f, ray);
        }
        if (progress < 0.4f)
            Flash(center, Vector2.UnitX, progress / 0.4f);
    }
}
