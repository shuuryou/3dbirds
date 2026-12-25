// GLSL requires the lower edge first, even for a descending ramp.
float fadeOut(float start, float end, float value)
{
    return 1.0 - smoothstep(start, end, value);
}

// Shared by the sky and world shaders so fog converges to the sky color.

uniform vec3 uSunDirection;     // length 1, toward the sun
uniform vec3 uGlowDirection;    // where the sky is brightest: the sun, also when it has set and the light is another's
uniform vec3 uSunColor;
uniform vec3 uZenith;
uniform vec3 uHorizon;
uniform vec4 uMiddle;           // a color halfway up, and how high it lies; that is 0 for a sky without
uniform vec3 uGlow;
uniform float uExposure;
uniform float uTime;            // seconds

uniform float uAurora;          // brightness; 0 on nights without
uniform vec3 uAuroraLow;        // colors of the lower edge and the top of the curtains
uniform vec3 uAuroraHigh;
uniform vec3 uAuroraFlare;      // a stretch that burns brighter: from, to, how much. See Aurora.cs

// The clear sky in a direction (length 1): from horizon to zenith, with a glow around the sun.
vec3 skyColor(vec3 direction)
{
    float height = clamp(direction.y, 0.0, 1.0);
    float above = max(height - uMiddle.w, 0.0) / (1.0 - uMiddle.w);
    vec3 color = mix(uMiddle.w > 0.0 ? uMiddle.rgb : uHorizon, uZenith, 1.0 - pow(1.0 - above, 3.2));
    if (height < uMiddle.w) color = mix(uHorizon, uMiddle.rgb, smoothstep(0.0, 1.0, height / uMiddle.w));
    // The dot product of two directions is 1 when they are equal and drops as they part. A high power of it leaves
    // only a small spot.
    float towardSun = max(dot(direction, uGlowDirection), 0.0);
    float wideHaze = 0.55 * pow(towardSun, 5.0);
    float brightCore = 0.6 * pow(towardSun, 40.0);
    return color + uGlow * (wideHaze + brightCore);
}

uniform vec2 uDiscEdge;         // cosines of the angles at which the sun itself begins, and is at full strength
uniform vec3 uDiscColor;
uniform float uDiscRadius;      // of a sun that one can look at, in radians; 0 for the usual dazzling spot
uniform float uDiscSeas;        // above 0 it is the moon: how dark its seas are

float noise(vec2 p);            // further down; GLSL wants to hear of a function before it is used

// The dark plains of the moon, which the first people with a telescope took for seas: middle and radius of each, on a
// disc that runs from -1 to 1. This is the real map, as seen from Europe.
const int SEAS = 9;
const vec4 SEA[SEAS] = vec4[](
    vec4(-0.36, 0.44, 0.38, 0.32), vec4(-0.64, 0.04, 0.26, 0.42), vec4(0.22, 0.46, 0.22, 0.20),
    vec4(0.42, 0.14, 0.27, 0.22), vec4(0.62, -0.12, 0.15, 0.22), vec4(0.43, -0.28, 0.11, 0.11),
    vec4(0.74, 0.33, 0.09, 0.13), vec4(-0.24, -0.34, 0.25, 0.19), vec4(-0.57, -0.42, 0.13, 0.13));

// How bright the moon is at a place on its disc. A ball that the sun shines on should be darker toward its edge, but
// the full moon is not: its dust throws the light straight back to where it came from. That is why it looks like a
// coin.
float moonFace(vec2 place, float darkness)
{
    float ragged = 0.30 * (noise(place * 7.0 + 3.0) - 0.5) + 0.22 * (noise(place * 17.0) - 0.5);
    float sea = 0.0;
    for (int i = 0; i < SEAS; i++)
    {
        float fromMiddle = length((place - SEA[i].xy) / SEA[i].zw);
        sea = max(sea, fadeOut(0.70, 1.15, fromMiddle + ragged));
    }
    // One young crater in the south, with bright dust all around it.
    float fromCrater = length(place - vec2(-0.12, -0.70));
    float dust = exp(-5.0 * fromCrater) * (0.5 + 0.5 * noise(place * 9.0 + 50.0));
    float highland = 0.90 + 0.16 * noise(place * 11.0 + 20.0) + 0.22 * dust;
    return highland * (1.0 - darkness * sea);
}

// The sun, in front of the given sky. The usual one adds its light to the sky and burns out to white. A low one hangs
// in it like a lantern: it hides the sky, and its lower half is redder, because that light came through even more air.
vec3 addSun(vec3 sky, vec3 direction)
{
    float disc = smoothstep(uDiscEdge.x, uDiscEdge.y, dot(direction, uGlowDirection));
    if (uDiscRadius <= 0.0) return sky + uDiscColor * disc;
    float up = clamp((direction.y - uGlowDirection.y) / uDiscRadius, -1.0, 1.0);     // -1 at the bottom, 1 at the top
    if (uDiscSeas > 0.0)
    {
        if (disc <= 0.0) return sky;
        vec3 right = normalize(cross(uGlowDirection, vec3(0.0, 1.0, 0.0)));
        return mix(sky, uDiscColor * moonFace(vec2(dot(direction, right) / uDiscRadius, up), uDiscSeas), disc);
    }
    return mix(sky, uDiscColor * mix(vec3(0.80, 0.42, 0.40), vec3(1.0, 1.15, 1.3), 0.5 + 0.5 * up), disc);
}

uniform vec4 uMoon;             // direction, and radius in radians; that is 0 if there is none. See MoonInSky.cs
uniform vec3 uMoonLitFrom;      // toward the sun
uniform vec3 uMoonColor;

// The moon of a scene that follows the clock. It is a ball: a little to the right on its disc it also faces a little to
// the right. The dot product with the direction of the sun says which half is lit, and because we see that half from
// the side, it looks like a crescent, or an egg, or a full moon. The dark half is not black but as blue as the sky by
// day, since all that blue air hangs in front of it. So the moon only ever adds light.
vec3 addMoon(vec3 sky, vec3 direction)
{
    if (dot(direction, uMoon.xyz) < 0.999) return sky;      // the shortest way out, for nearly every pixel
    vec3 right = normalize(cross(uMoon.xyz, vec3(0.0, 1.0, 0.0)));
    vec3 up = cross(right, uMoon.xyz);
    vec2 place = vec2(dot(direction, right), dot(direction, up)) / uMoon.w;
    float fromMiddle = length(place);
    if (fromMiddle > 1.0) return sky;
    vec3 facing = right * place.x + up * place.y - uMoon.xyz * sqrt(1.0 - fromMiddle * fromMiddle);
    float lit = smoothstep(-0.02, 0.10, dot(facing, uMoonLitFrom)) * fadeOut(0.93, 1.0, fromMiddle);
    return sky + uMoonColor * lit * moonFace(place, 0.45);
}

// ---- Rainbow ----------------------------------------------------------------------------------------------------

uniform float uRainbow;         // brightness; 0 without

// The colors in their order: t = 0 is violet, 1 is red. The eye has three kinds of cells, for red, green and blue
// light, and the colors in between are only two of them answering at once. So three soft bumps are enough.
vec3 spectrum(float t)
{
    vec3 distances = (vec3(t) - vec3(0.80, 0.52, 0.24)) / vec3(0.24, 0.22, 0.22);
    vec3 bumps = exp(-distances * distances);
    bumps.r += 0.35 * exp(-pow((t - 0.08) / 0.10, 2.0));    // violet is blue with a little red
    return bumps * smoothstep(0.0, 0.08, t) * fadeOut(0.92, 1.0, t);
}

// A raindrop throws sunlight back at an angle of 42 degrees, each color at a slightly different one. So a rainbow is
// not a thing in a place. It is every direction that makes this angle with the line from the sun through your head,
// and that is a circle. Light that bounces twice inside the drop makes the second bow, wider, fainter and reversed.
vec3 rainbowLight(vec3 direction)
{
    if (uRainbow <= 0.0) return vec3(0.0);
    float angle = degrees(acos(clamp(dot(direction, -uSunDirection), -1.0, 1.0)));
    vec3 light = vec3(0.12 * fadeOut(38.0, 42.0, angle));    // all colors together: the sky within is paler
    if (angle > 39.4 && angle < 43.0) light += spectrum((angle - 39.4) / 3.6);
    if (angle > 50.0 && angle < 54.6) light += spectrum((54.6 - angle) / 4.6) * 0.22;
    float aboveGround = smoothstep(-0.02, 0.05, direction.y);
    return light * uRainbow * 0.30 * aboveGround;
}

// ---- Noise ------------------------------------------------------------------------------------------------------

// A shader has no random numbers. This scrambles a position into a value between 0 and 1 that looks random, but is
// always the same for the same position.
float hash(vec2 p)
{
    vec3 q = fract(vec3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return fract((q.x + q.y) * q.z);
}

// Smooth random hills between 0 and 1; the twin of Mathematics.Noise in C#.
float noise(vec2 p)
{
    vec2 cell = floor(p);
    vec2 inCell = fract(p);
    vec2 t = inCell * inCell * (3.0 - 2.0 * inCell);
    float near = mix(hash(cell), hash(cell + vec2(1, 0)), t.x);
    float far = mix(hash(cell + vec2(0, 1)), hash(cell + vec2(1, 1)), t.x);
    return mix(near, far, t.y);
}

// ---- Northern lights --------------------------------------------------------------------------------------------

// How much light there is at a place on the map of the sky, seen from straight below. Smooth noise is a landscape of
// hills. All places at half its height form long, winding lines, like the contour lines on a hiking map, and those
// are the curtains. "wander" pushes the landscape about, so that the lines fold and drift.
float curtainsAt(vec2 place, float wander)
{
    vec2 onMap = place * vec2(0.30, 0.62) + vec2(wander * 1.5, wander * 0.8 - uTime * 0.012);
    float nearLine = 1.0 - abs(noise(onMap) * 2.0 - 1.0);       // 1 on the line, less beside it
    if (nearLine < 0.62) return 0.0;                            // most of the sky is empty: skip the rest
    float line = pow(nearLine, 11.0);
    // The light runs down in rays. They are thin, and they shimmer along the curtain.
    float rays = noise(vec2(place.x * 6.0 + wander * 7.0 + uTime * 0.10, uTime * 0.22 + place.y * 0.6));
    return line * (0.2 + 2.0 * rays * rays * rays);
}

float wanderAt(vec2 place)
{
    return noise(place * 0.55 + vec2(uTime * 0.021, 11.0));
}

// All the light of the aurora in one direction. A curtain hangs in the air like cloth, so one look goes through many
// heights. Walk along the line of sight in small steps, ask at each height whether there is a curtain, and add it
// all up. This is called ray marching, and it is how fog, fire and clouds are drawn as well. It is also expensive,
// since all of this happens for every pixel: whatever changes slowly is worked out at both ends only.
vec3 auroraLight(vec3 direction, int steps)
{
    const float FOOT = 0.045;                                   // lower than this the haze swallows everything
    if (direction.y < FOOT) return vec3(0.0);
    vec2 perHeight = direction.xz / direction.y;                // how far we get for every unit that we climb
    float wanderLow = wanderAt(perHeight);
    float wanderHigh = wanderAt(perHeight * 1.9);

    // Every pixel starts its steps a little earlier or later. That turns visible stripes into fine grain. These
    // three numbers are a well-known recipe that spreads the grain evenly, where pure chance would make clumps.
    float offset = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715))));
    vec3 sum = vec3(0.0);
    for (int i = 0; i < steps; i++)
    {
        float t = (float(i) + offset) / float(steps);
        float up = t * t;                                       // most steps at the bottom, where most light is
        float fade = smoothstep(0.0, 0.05, up) * exp(-3.4 * up) * t;
        vec3 color = mix(uAuroraLow, uAuroraHigh, smoothstep(0.08, 0.65, up));
        sum += color * fade * curtainsAt(perHeight * (1.0 + 0.9 * up), mix(wanderLow, wanderHigh, up));
    }
    float toTheSide = direction.x / max(-direction.z, 0.2);
    float flare = smoothstep(uAuroraFlare.x - 0.16, uAuroraFlare.x + 0.10, toTheSide)
        * fadeOut(uAuroraFlare.y - 0.10, uAuroraFlare.y + 0.12, toTheSide) * uAuroraFlare.z;
    float haze = smoothstep(FOOT, 0.20, direction.y);
    return sum * (20.0 / float(steps)) * (uAurora + flare) * haze;
}

// From amounts of light (which have no upper limit) to a color the screen can show.
vec3 toScreen(vec3 light)
{
    vec3 c = light * uExposure;
    // A curve borrowed from film: bright areas fade gently to white instead of being cut off.
    c = (c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14);
    // Back from linear light to screen values; the opposite of ToLinear in Paint.cs.
    c = pow(clamp(c, 0.0, 1.0), vec3(1.0 / 2.2));
    // A screen has only 256 steps per color, which shows as bands in a smooth sky. A little noise hides them.
    return c + (hash(gl_FragCoord.xy) - 0.5) / 255.0;
}

