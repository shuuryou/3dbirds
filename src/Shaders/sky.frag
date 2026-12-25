// Paints the sky: every pixel is a direction, and every direction has a color.
// common.glsl is pasted in front of this file.

in vec2 screenPosition;         // -1 to 1, interpolated between the corners

uniform vec3 uCameraForward;
uniform vec3 uCameraRight;      // scaled to reach the right edge of the screen
uniform vec3 uCameraUp;         // scaled to reach the top edge
uniform float uClouds;          // cover, 0 to 1
uniform float uStars;           // brightness
uniform vec4 uShootingStar;     // direction of the head, and the brightness: 0 nearly always
uniform vec3 uShootingTail;     // direction of the end of the tail

out vec4 finalColor;

// Several layers of noise, each twice as fine and half as strong. That is what makes clouds look like clouds.
float layeredNoise(vec2 p)
{
    float sum = 0.0;
    float strength = 0.5;
    for (int i = 0; i < 5; i++)
    {
        sum += strength * noise(p);
        p = p * 2.03 + 17.1;
        strength *= 0.5;
    }
    return sum;
}

vec3 addStars(vec3 color, vec3 direction)
{
    // Divide the sky into small cells and put a star in the few whose random number is high enough.
    vec2 position = direction.xy / (abs(direction.z) + 0.2) * 140.0;
    float isStar = step(0.994, hash(floor(position)));
    float disc = fadeOut(0.0, 0.45, length(fract(position) - 0.5));
    float aboveHaze = smoothstep(0.1, 0.5, direction.y);
    color += min(uStars, 1.0) * isStar * disc * aboveHaze;
    if (uStars <= 1.0) return color;

    // Far from any city there are many more: the same again, finer, and every one with a brightness of its own.
    vec2 fine = position * 2.3 + 40.0;
    float number = hash(floor(fine));
    float brightness = pow(smoothstep(0.965, 1.0, number), 3.0);
    float point = fadeOut(0.0, 0.42, length(fract(fine) - 0.5));
    return color + (uStars - 1.0) * brightness * point * smoothstep(0.06, 0.25, direction.y);
}

// Over such a short piece of the sky, directions are as good as points on a flat sheet. So this asks for every pixel:
// how far am I from the line between the tail and the head? The answer makes a thin streak, wide and bright in front.
vec3 addShootingStar(vec3 color, vec3 direction)
{
    vec3 fromTail = direction - uShootingTail;
    vec3 streak = uShootingStar.xyz - uShootingTail;
    float along = clamp(dot(fromTail, streak) / max(dot(streak, streak), 1e-8), 0.0, 1.0);     // 0 tail, 1 head
    float distance = length(fromTail - streak * along);
    float line = fadeOut(0.0, mix(0.0004, 0.0013, along), distance) * along * along;
    float sparkle = 0.35 * exp(-length(direction - uShootingStar.xyz) / 0.0030);
    vec3 light = mix(vec3(0.55, 0.80, 1.00), vec3(1.00, 0.97, 0.88), along);
    return color + light * (line * 1.6 + sparkle) * uShootingStar.w;
}

vec3 addClouds(vec3 color, vec3 direction, float towardSun)
{
    // Where the line of sight meets a flat ceiling. Dividing by the height makes clouds smaller near the horizon.
    vec2 position = direction.xz / (direction.y + 0.12) * 1.3 + vec2(uTime * 0.006, 0.0);
    vec2 stretched = position * vec2(0.8, 1.5);
    float density = layeredNoise(stretched);
    float cover = smoothstep(1.0 - uClouds, 1.25 - uClouds * 0.75, density + 0.22);
    cover *= smoothstep(0.0, 0.12, direction.y);        // none right at the horizon
    if (cover <= 0.0) return color;

    // Looking up the noise again, a step toward the sun, tells how much cloud the light had to pass.
    float shade = layeredNoise(stretched + uGlowDirection.xz * 0.25);
    vec3 sunlit = uHorizon * 0.9 + uSunColor * 0.22 + uGlow * pow(towardSun, 3.0);
    vec3 shaded = uZenith * 0.7 + uHorizon * 0.35;
    return mix(color, mix(sunlit, shaded, smoothstep(0.35, 0.8, shade)), cover * 0.8);
}

void main()
{
    vec3 direction = normalize(uCameraForward + uCameraRight * screenPosition.x + uCameraUp * screenPosition.y);
    float towardSun = max(dot(direction, uGlowDirection), 0.0);

    vec3 color = skyColor(direction);
    color = addSun(color, direction);
    if (direction.y > 0.0)
    {
        if (uStars > 0.0) color = addStars(color, direction);
        if (uShootingStar.w > 0.0) color = addShootingStar(color, direction);
        if (uMoon.w > 0.0) color = addMoon(color, direction);
        if (uAurora > 0.0) color += auroraLight(direction, 15);
        if (uClouds > 0.0) color = addClouds(color, direction, towardSun);
    }
    color += rainbowLight(direction);                      // the rain falls in front of the clouds
    finalColor = vec4(toScreen(color), 1.0);
}
