// World lighting and fog. ShaderProgram sources include common.glsl before this file.
// The footprint variant appends prints.frag with its own entry point.

in vec3 worldPosition;
in vec3 worldNormal;
in vec4 baseColor;
in float glow;

// The numbers of SurfaceKind in C#.
const int SOLID = 0;
const int BIRD = 1;
const int WATER = 2;
const int FLAKES = 3;
const int SMOKE = 4;
const int HALO = 5;
const int SURF = 6;
const int GLOSSY = 7;
const int SHEER = 8;
const int ICE = 9;
uniform int uKind;

uniform vec4 uTint;             // color and opacity; for water: sheen, chop and rain
uniform vec3 uEye;              // position of the camera
uniform vec3 uAmbientSky;
uniform vec3 uAmbientGround;
uniform vec3 uBrightSide;       // light from the half of the sky where the sun is; 0 for a sky that is equal all around
uniform float uFog;
uniform float uMist;            // extra fog hugging the ground
uniform float uMistFall;        // how quickly that thins out with height, per meter
uniform float uWetness;         // 0 is dry
uniform float uNightVision;     // the share of color that is lost, 0 by day
uniform float uRimLight;        // the bright edge of birds with the light behind them, 0 for none
uniform float uCloudShadows;    // 0 for none
uniform float uGlassShine;      // how much of the sky a dark window mirrors
uniform float uShadeHouses;     // width of the houses that make this shade, in meters; 0 if it is hills with trees
uniform vec2 uShade;            // top of the shade at daybreak and how soft its edge is, in meters; 0 for none

uniform sampler2D uShadowMap;   // distances as seen from the sun
uniform mat4 matModel;           // center of a smoke puff in column 3
uniform mat4 uLightMatrix;      // from the world to the shadow map
uniform float uShadowTexel;     // size of one pixel of the shadow map, where the whole map is 1

const int MOST_LAMPS = 8;       // Lamp.Most in C#
uniform int uLampCount;
uniform vec4 uLampPlace[MOST_LAMPS];    // position, and how far it reaches
uniform vec3 uLampColor[MOST_LAMPS];

uniform int uHasMirror;         // 1 if the water reflects more than the sky
uniform sampler2D uMirror;      // the world as seen from under the water; transparent where there is only sky
uniform vec2 uScreenSize;       // pixels

const int MOST_WAKES = 48;      // Wake.Most in C#
uniform int uWakeCount;
uniform vec4 uWakes[MOST_WAKES];    // whoever swims: place (x, z) and velocity (x, z)

#ifdef IN_MIRROR
uniform float uWaterLevel;
#endif

out vec4 finalColor;

// ---- Shadow -----------------------------------------------------------------------------------------------------

// For the four pixels of the shadow map around a point: 1 if the sun saw something at least this far away there, 0 if
// something is in front. In the order top left, top right, bottom right, bottom left. Nearly every graphics card can
// fetch the four in one go ("gather"), which makes this a good deal faster; the others do it one by one.
vec4 litAround(vec2 point, float depth)
{
#ifdef GL_ARB_texture_gather
    return step(depth, textureGather(uShadowMap, point));
#else
    vec2 toMiddle = vec2(0.5, -0.5) * uShadowTexel;
    return step(depth, vec4(
        texture(uShadowMap, point + toMiddle.yx).r, texture(uShadowMap, point + toMiddle.xx).r,
        texture(uShadowMap, point + toMiddle.xy).r, texture(uShadowMap, point + toMiddle.yy).r));
#endif
}

// How much sunlight reaches a point: 0 is full shadow, 1 is full sun.
float sunlightAt(vec3 position, vec3 normal)
{
    // Move away from the surface a little before looking. Without that and the bias below, rounding errors make a
    // surface cast a pattern of shadows on itself.
    vec4 projected = uLightMatrix * vec4(position + normal * 0.06, 1.0);
    vec3 inMap = projected.xyz / projected.w * 0.5 + 0.5;       // from -1..1 to 0..1
    if (inMap.x < 0.0 || inMap.x > 1.0 || inMap.y < 0.0 || inMap.y > 1.0 || inMap.z > 1.0) return 1.0;
    float depth = inMap.z - 0.0006;

    // One look gives hard, blocky edges. Take nine around the point, each blended between four pixels. In a mirror that
    // the waves shake all the time, nobody can see the difference.
#ifdef IN_MIRROR
    const int REACH = 0;
#else
    const int REACH = 1;
#endif
    float lit = 0.0;
    for (int y = -REACH; y <= REACH; y++)
    {
        for (int x = -REACH; x <= REACH; x++)
        {
            vec2 pixel = inMap.xy / uShadowTexel + vec2(x, y) * 1.2 - 0.5;
            vec2 between = fract(pixel);
            vec4 four = litAround((floor(pixel) + 1.0) * uShadowTexel, depth);
            float top = mix(four.x, four.y, between.x);
            float bottom = mix(four.w, four.z, between.x);
            lit += mix(bottom, top, between.y);
        }
    }

    // Fade out near the border of the map, so shadows do not end in a straight line.
    vec2 fade = smoothstep(vec2(0.0), vec2(0.06), min(inMap.xy, 1.0 - inMap.xy));
    return mix(1.0, lit / float((2 * REACH + 1) * (2 * REACH + 1)), fade.x * fade.y);
}

// How much sunlight the clouds let through. They are not the clouds in the sky, only noise that slides over the land;
// nobody can compare the two. A shadow falls along the rays of the sun, so a cliff has to be darkened together with the
// sea at the place where the ray that passes it would end.
float throughClouds()
{
    if (uCloudShadows <= 0.0) return 1.0;
    vec2 place = worldPosition.xz - uSunDirection.xz / max(uSunDirection.y, 0.1) * worldPosition.y;
    place = place * 0.021 + vec2(-uTime * 0.13, uTime * 0.03);
    float cloud = 0.7 * noise(place) + 0.3 * noise(place * 2.7 + 9.0);
    return 1.0 - uCloudShadows * smoothstep(0.46, 0.62, cloud);
}

// The outline of a row of houses, as a height in meters to be taken off the light. Counted in houses along the street:
// the number before the point says which house it is, the rest where on its gable we are.
float gables(float along)
{
    float house = floor(along);
    float roof = 1.0 - abs(fract(along) * 2.0 - 1.0);       // 0 at the eaves, 1 at the ridge
    float size = hash(vec2(house, 7.0));
    return -(1.5 * size + (3.0 + 3.0 * size) * roof);
}

// Early in the morning only what is high up gets any sun, see Daybreak.cs. Follow the ray back toward the sun until it
// is above the middle of the scene; how high it is there decides whether it has come over the hills or not.
float outOfTheShade()
{
    if (uShade.y <= 0.0) return 1.0;
    float climbs = uSunDirection.y / dot(uSunDirection.xz, uSunDirection.xz);
    float height = worldPosition.y - dot(worldPosition.xz, uSunDirection.xz) * climbs;
    if (uShadeHouses > 0.0)
    {
        float alongStreet = dot(worldPosition.xz, vec2(-uSunDirection.z, uSunDirection.x)) / uShadeHouses;
        return smoothstep(uShade.x, uShade.x + uShade.y, height + gables(alongStreet));
    }
    float ragged = 2.4 * (noise(worldPosition.xz * 0.11) - 0.5);
    return smoothstep(uShade.x, uShade.x + uShade.y, height + ragged);
}

// ---- Surfaces ---------------------------------------------------------------------------------------------------

// Which way the surface faces. A normal of zero means "faceted": dFdx and dFdy tell how the position changes from this
// pixel to the next, which gives two directions in the triangle, and their cross product stands upright on it.
vec3 surfaceNormal(vec3 toEye)
{
    bool isSmooth = dot(worldNormal, worldNormal) >= 0.01;
    if (isSmooth && uKind != BIRD) return normalize(worldNormal);
    vec3 facet = normalize(cross(dFdx(worldPosition), dFdy(worldPosition)));
    if (dot(facet, toEye) < 0.0) facet = -facet;
    if (!isSmooth) return facet;
    // A feather is seen from both sides but has one normal. The facet tells which side this is.
    return normalize(dot(worldNormal, facet) < 0.0 ? -worldNormal : worldNormal);
}

// The light of all lamps on a surface. Twice as far from a lamp the same light covers four times the area, so it is
// four times weaker; the "2.0 +" keeps the lamp itself from burning a hole in the picture.
vec3 lampLight(vec3 normal)
{
    vec3 sum = vec3(0.0);
    for (int i = 0; i < uLampCount; i++)
    {
        vec3 toLamp = uLampPlace[i].xyz - worldPosition;
        float squared = dot(toLamp, toLamp);
        float reach = uLampPlace[i].w;
        if (squared > reach * reach) continue;
        float fade = 1.0 - squared / (reach * reach);       // smoothly to nothing at the end of its reach
        // A lantern is not a point, so its light also creeps a little around the edge.
        float facing = max(dot(normal, toLamp) / sqrt(squared) * 0.85 + 0.15, 0.0);
        sum += uLampColor[i] * facing * fade * fade / (2.0 + squared);
    }
    return sum;
}

// A dry leaf scatters light in all directions. A wet one has a skin of water, and that is a mirror: it shows the sun to
// whoever stands at the right angle, and the sky to everybody who looks along it.
vec3 wetShine(vec3 normal, vec3 toEye, float sunlight)
{
    vec3 reflected = reflect(-toEye, normal);
    float glint = pow(max(dot(reflected, uSunDirection), 0.0), 40.0) * 0.5;
    if (glint > 0.004)
    {
        // Water gathers here and runs off there. Without these patches everything looks like plastic.
        vec2 place = worldPosition.xz * 6.1 + worldPosition.y * vec2(4.3, 5.7);
        glint *= smoothstep(0.50, 0.80, noise(place));
    }
    float edge = pow(1.0 - abs(dot(normal, toEye)), 4.0);
    vec3 sky = mix(uHorizon, uZenith, clamp(reflected.y, 0.0, 1.0)) * step(0.0, reflected.y);
    return uWetness * (uSunColor * glint * sunlight + sky * (0.02 + 0.10 * edge));
}

// Lacquer and glazed pottery: paint with a layer of clear varnish on top. Most light goes through to the paint, which
// scatters it in its own color. The varnish returns the rest like a mirror, in the color of the light and not of the
// paint. That is why the bright spot on a red ball is white. The higher the power, the smaller and sharper that spot.
vec3 varnishShine(vec3 normal, vec3 toEye, float sunlight)
{
    const float SHARPNESS = 90.0;
    const float STRENGTH = 9.0;
    vec3 reflected = reflect(-toEye, normal);
    vec3 spots = uSunColor * sunlight * pow(max(dot(reflected, uSunDirection), 0.0), SHARPNESS);
    for (int i = 0; i < uLampCount; i++)
    {
        vec3 toLamp = uLampPlace[i].xyz - worldPosition;
        float squared = dot(toLamp, toLamp);
        float reach = uLampPlace[i].w;
        float fade = max(1.0 - squared / (reach * reach), 0.0);
        float spot = pow(max(dot(reflected, toLamp) / sqrt(squared), 0.0), SHARPNESS);
        spots += uLampColor[i] * spot * fade * fade / (2.0 + squared);
    }
    // Everything else around it is mirrored too, but hardly, except along the edges (Fresnel again, as in the water).
    float mirror = 0.05 + 0.95 * pow(1.0 - max(dot(normal, toEye), 0.0), 5.0);
    vec3 around = mix(uAmbientGround * 0.3, skyColor(reflected), smoothstep(-0.15, 0.10, reflected.y));
    return spots * STRENGTH + around * mirror;
}

// A window with nobody at home. By day a room is darker than the street, so one looks at a dark pane, and in it hangs a
// pale picture of the sky and of the houses across the square. Old glass is not flat, and every pane was put in a
// little askew, so no two of them show the same piece of it. Now and then one of them catches the sun, and blinds us.
vec3 paneMirror(vec3 normal, vec3 toEye)
{
    vec3 across = vec3(normal.z, 0.0, -normal.x);
    vec2 pane = floor(vec2(dot(worldPosition, across) * 0.9, worldPosition.y * 0.55));
    vec2 askew = (vec2(hash(pane), hash(pane + 31.0)) - 0.5) * 0.10;
    askew += (vec2(noise(worldPosition.xy * 2.3), noise(worldPosition.xy * 2.3 + 9.0)) - 0.5) * 0.05;
    vec3 reflected = reflect(-toEye, normalize(normal + across * askew.x + vec3(0.0, askew.y, 0.0)));
    float overTheRoofs = smoothstep(0.02, 0.09, reflected.y);
    vec3 image = mix(uAmbientGround * 0.25, skyColor(reflected), overTheRoofs);
    float flash = pow(max(dot(reflected, uSunDirection), 0.0), 350.0);
    return image * 0.75 + uSunColor * flash * 5.0;
}

// The light in the shade: from the sky above, and thrown back by the ground below.
vec3 ambientLight(vec3 normal)
{
    vec3 light = mix(uAmbientGround, uAmbientSky, normal.y * 0.5 + 0.5);
    if (uBrightSide.r <= 0.0) return light;
    float towardGlow = 0.5 + 0.5 * dot(normal, uGlowDirection);
    return light + uBrightSide * towardGlow * towardGlow;
}

vec3 shadeSolid(vec3 albedo, vec3 normal, vec3 ambient, vec3 toEye)
{
    // Light that falls straight on a surface is strongest; at a slant it is spread thinner. That is the dot product.
    float facingSun = dot(normal, uSunDirection);
    float sunlight = facingSun > 0.0 ? sunlightAt(worldPosition, normal) * throughClouds() * outOfTheShade() : 0.0;
    // How bright a color looks: we are most sensitive to green, and hardly to blue.
    vec3 seen = uNightVision > 0.0 ? mix(albedo, vec3(dot(albedo, vec3(0.21, 0.72, 0.07))), uNightVision) : albedo;
    vec3 color = seen * (ambient + uSunColor * max(facingSun, 0.0) * sunlight);
    // Thin feathers let a little sun through.
    if (uKind == BIRD) color += seen * uSunColor * 0.18 * max(-facingSun, 0.0);
    if (uKind == BIRD && uRimLight > 0.0)
    {
        // At the edge of a round body we look along the surface, so its normal is at a right angle to our view.
        float edge = 1.0 - max(dot(normal, toEye), 0.0);
        float fromBehind = max(-dot(toEye, uSunDirection), 0.0);
        color += uSunColor * uRimLight * edge * edge * edge * fromBehind;
    }
    if (uLampCount > 0) color += albedo * lampLight(normal);
#ifndef IN_MIRROR
    if (uWetness > 0.0 && uKind == SOLID) color += wetShine(normal, toEye, sunlight);
#endif
    if (uKind == GLOSSY) color += varnishShine(normal, toEye, sunlight);
    return color + albedo * glow;
}

// Ice and snow are the same stuff, and neither has a color. Snow is white because light bounces off thousands of tiny
// surfaces and comes straight back. In a block of old ice there is nothing to bounce off, so light goes in, wanders
// about for meters, and comes out somewhere else, and on the way water swallows red ten times as fast as blue. What
// comes out of a deep crack is turquoise. So the only thing to know is how many meters the light has come through, and
// that was worked out for every corner of the ice when it was made (Ice.cs). Here it arrives in the slot for glow.
vec3 shadeIce(vec3 albedo, vec3 normal, vec3 ambient, vec3 toEye, float meters)
{
    const vec3 SWALLOWED = vec3(0.60, 0.085, 0.045);        // the share of red, green and blue that is lost per meter
    // Every meter takes the same share of what is left, and that makes it an exponent. This is the law of Beer and
    // Lambert, and it also explains why tea gets darker in a deeper cup.
    vec3 left = exp(-SWALLOWED * meters);
    float facingSun = dot(normal, uSunDirection);
    float sunlight = facingSun > 0.0 ? sunlightAt(worldPosition, normal) : 0.0;
    vec3 fromOutside = albedo * (ambient + uSunColor * max(facingSun, 0.0) * sunlight);
    // Light from within does not care which way the surface faces, and no shadow falls on it.
    float isOldIce = 1.0 - exp(-0.7 * meters);
    vec3 fromWithin = left * (uAmbientSky * 0.45 + uSunColor * 0.20);
    vec3 color = mix(fromOutside, fromOutside * mix(vec3(1.0), left, 0.75) * 0.55 + fromWithin, isOldIce);
    // Where the melting has polished it, it mirrors a little of the sky.
    float edge = pow(1.0 - max(dot(normal, toEye), 0.0), 5.0);
    return mix(color, skyColor(reflect(-toEye, normal)), 0.30 * edge * isOldIce);
}

// Rings of raindrops, as a slope of the water. The surface is divided into square cells, and in every cell one drop
// falls after the other, each time in another spot. A ring is a short wave train around a circle that
// grows and dies down.
vec2 rainRings(vec2 position)
{
    vec2 slope = vec2(0.0);
    for (int layer = 0; layer < 2; layer++)         // two sets, so that nobody sees the cells
    {
        vec2 place = position * (1.7 + 0.8 * float(layer)) + 17.3 * float(layer);
        vec2 cell = floor(place);
        float drops = uTime * 0.9 + 7.0 * hash(cell);
        float age = fract(drops);
        float number = floor(drops);
        vec2 spot = cell + 0.35 + 0.30 * vec2(hash(cell + number * 1.7), hash(cell - number * 2.3));
        vec2 away = place - spot;
        float radius = length(away);
        float fromRing = (radius - 0.34 * age) * 17.0;
        float wave = sin(fromRing * 2.0) * exp(-fromRing * fromRing) * (1.0 - age);
        slope += away / max(radius, 0.001) * wave;
    }
    return slope;
}

// The waves of everybody who swims, as a slope of the water. Whoever floats without moving makes faint rings. Whoever
// moves draws a V, and that has a surprise in it: a duck and an ocean liner make the same V. Lord Kelvin worked out in
// 1887 that it always opens by 19.5 degrees on either side, whatever the speed, and the tangent of that is 0.354.
vec2 wakeSlope(vec2 position)
{
    vec2 slope = vec2(0.0);
    for (int i = 0; i < uWakeCount; i++)
    {
        vec2 away = position - uWakes[i].xy;
        float speed = length(uWakes[i].zw);
        float reach = 1.8 + 3.2 * min(speed, 3.0);
        float squared = dot(away, away);
        if (squared > reach * reach) continue;          // most of the lake is nowhere near

        float dist = sqrt(squared) + 0.001;
        slope += away / dist * sin(dist * 11.0 - uTime * 3.6) * exp(-dist * 2.2) * 0.09;
        if (speed < 0.03) continue;

        vec2 ahead = uWakes[i].zw / speed;
        vec2 aside = vec2(-ahead.y, ahead.x);
        float behind = -dot(away, ahead) + 0.35;
        float sideways = dot(away, aside);
        float fromArm = abs(sideways) - 0.354 * behind;
        float fade = smoothstep(0.0, 0.5, behind) * fadeOut(reach * 0.2, reach, behind);
        // A few crests side by side along each arm, the outermost the highest.
        float wave = sin(fromArm * 13.0) * exp(-fromArm * fromArm * 9.0) * fade * min(speed * 0.55, 0.42);
        slope += (aside * sign(sideways) * 0.9 + ahead * 0.35) * wave;
    }
    return slope;
}

// Two heels at five meters per second tear the water open: a white trail between the arms of the wake.
float wakeFoam(vec2 position)
{
    float foam = 0.0;
    for (int i = 0; i < uWakeCount; i++)
    {
        float speed = length(uWakes[i].zw);
        if (speed < 1.2) continue;
        vec2 away = position - uWakes[i].xy;
        vec2 ahead = uWakes[i].zw / speed;
        float behind = -dot(away, ahead) + 0.4;
        float sideways = abs(dot(away, vec2(-ahead.y, ahead.x)));
        if (behind < 0.0 || behind > 5.0 || sideways > 1.5) continue;
        float width = 0.16 + 0.10 * behind;
        float torn = noise(position * vec2(5.0, 7.0)) + 0.5 * noise(position * 13.0);
        float trail = fadeOut(width * 0.3, width, sideways + 0.12 * torn) * fadeOut(0.6, 5.0, behind);
        foam = max(foam, trail * smoothstep(1.2, 3.0, speed) * smoothstep(0.25, 0.85, torn));
    }
    return foam;
}

// The water is flat; only its normal is tilted, as if there were waves. Reflections do the rest.
vec3 waveNormal(float dist)
{
    vec2 position = worldPosition.xz;
    vec2 slope = vec2(0.0);
    for (int i = 0; i < 5; i++)         // five waves, each shorter and in another direction
    {
        float frequency = 0.35 * pow(1.9, float(i));
        float angle = 0.6 + float(i) * 1.9;
        vec2 direction = vec2(cos(angle) * 0.45, sin(angle));
        float phase = dot(position, direction) * frequency + uTime * sqrt(frequency) * 1.6 + float(i);
        slope += direction * cos(phase) * 0.055;
    }
    vec2 ripples = vec2(noise(position * 1.7 + uTime * 0.6), noise(position * 1.7 + 37.0 - uTime * 0.5));
    slope += (ripples - 0.5) * 0.22;

    float chop = uTint.g;
    float calmer = 1.0 / (1.0 + dist * 0.02);       // far waves are too small to see and would only flicker
    slope *= chop;
    float rain = uTint.b;
    if (rain > 0.0) slope += rainRings(position) * rain * 0.10 * calmer;
    if (uWakeCount > 0) slope += wakeSlope(position);
    return normalize(vec3(-slope.x * calmer, 1.0, -slope.y * calmer));
}

// What the water shows in place of the sky. The waves shake the picture, and because we look along the water and not
// down on it, they shake it far more up and down than sideways: that is why lights become long streaks.
vec3 reflectWorld(vec3 sky, vec3 normal, float dist)
{
    const int LOOKS = 9;
    vec2 place = gl_FragCoord.xy / uScreenSize;
    place.y = 1.0 - place.y;
    place += normal.xz * vec2(0.25, -1.1);
    float spread = 0.075 * smoothstep(10.0, 90.0, dist);    // far away many waves share one pixel: blur instead
    vec4 sum = vec4(0.0);
    for (int i = 0; i < LOOKS; i++)
    {
        float offset = (float(i) / float(LOOKS - 1) - 0.5) * spread;
        sum += texture(uMirror, place + vec2(0.0, offset));
    }
    sum /= float(LOOKS);
    return sum.rgb + sky * (1.0 - sum.a);
}

// Foam scatters all light that falls on it, from above and from the side.
vec3 foamLight(float sunlight)
{
    return 0.80 * (uAmbientSky + uSunColor * 0.42 * sunlight);
}

// "White horses": where the wind is strong, the tops of the waves break. A chop of more than 1 sets them loose.
vec3 addWhiteHorses(vec3 color, float sunlight, float dist)
{
    vec2 place = worldPosition.xz + vec2(-uTime * 1.6, uTime * 0.5);
    float gust = smoothstep(0.42, 0.78, noise(place * 0.045));              // they come in troops
    float wave = noise(place * vec2(0.22, 0.75));
    float torn = noise(place * vec2(1.1, 2.9) + uTime * 0.4);
    float foam = smoothstep(0.66, 0.86, wave + 0.22 * torn - 0.10) * gust;
    foam *= fadeOut(60.0, 320.0, dist) * min(uTint.g - 1.0, 1.0);
    return mix(color, foamLight(sunlight), foam * 0.85);
}

vec3 shadeWater(vec3 toEye, float dist)
{
    vec3 normal = waveNormal(dist);
    vec3 reflected = reflect(-toEye, normal);
    reflected.y = abs(reflected.y);
    // Fresnel: water is a mirror when seen at a low angle, and almost clear from above.
    float mirror = 0.03 + 0.97 * pow(1.0 - max(dot(normal, toEye), 0.0), 5.0);
    mirror = max(mirror, uTint.r);
    float sunlight = sunlightAt(worldPosition, vec3(0, 1, 0)) * throughClouds() * outOfTheShade();
    vec3 deep = pow(baseColor.rgb, vec3(2.2)) * (uAmbientSky + uSunColor * 0.35 * (0.4 + 0.6 * sunlight));
    vec3 image = skyColor(reflected);
    if (uAurora > 0.0) image += auroraLight(reflected, 6);
    image += rainbowLight(reflected);
    if (uDiscRadius > 0.0) image = addSun(image, reflected);
    if (uHasMirror == 1) image = reflectWorld(image, normal, dist);
    vec3 color = mix(deep, image, clamp(mirror, 0.0, 1.0));
    float glitter = pow(max(dot(reflected, uSunDirection), 0.0), 260.0) * 3.0;
    if (uDiscRadius > 0.0) glitter *= 0.12;         // this sun shows its own face in the water, and dazzles nobody
    color += uSunColor * glitter * sunlight;
    if (uWakeCount > 0) color = mix(color, foamLight(sunlight), 0.85 * wakeFoam(worldPosition.xz));
    return uTint.g > 1.0 ? addWhiteHorses(color, sunlight, dist) : color;
}

// ---- Surf -------------------------------------------------------------------------------------------------------

// The sheet of white water around a rock. For this kind the normal slot carries something else: how far this pixel is
// from the rock (meters), its place along the shore (meters), and the number of waves so far. The part of that number
// behind the point tells how far the next wave has come: at 0 one has just hit, just before 1 the next is about to.
vec4 shadeSurf()
{
    const float WIDTH = 7.0;                                // meters; Surf.Width in C#
    float offshore = max(worldNormal.x, 0.0);
    float along = worldNormal.y;
    float phase = fract(worldNormal.z);

    // Foam is a net: bright lines around dark holes. Noise is a landscape, and its lines of middle height are the net.
    vec2 place = vec2(along, offshore - 2.5 * phase);       // drawn along toward the rock and back
    float holes = noise(place * 0.9) * 0.6 + noise(place * 2.3 + 5.0) * 0.4;
    float net = 1.0 - abs(holes * 2.0 - 1.0);

    float crest = WIDTH * (1.0 - phase);                    // where the wave is now
    float breaking = fadeOut(0.0, 1.3, abs(offshore - crest)) * smoothstep(0.15, 0.7, phase);
    float churn = exp(-3.2 * phase) * fadeOut(0.0, WIDTH * 0.75, offshore);      // just after it hit
    float leftOver = 0.60 * fadeOut(0.0, WIDTH * 0.8, offshore);
    float cover = clamp(max(max(breaking, churn * 1.4), leftOver), 0.0, 1.0);
    // The more foam, the smaller the holes.
    float white = smoothstep(1.0 - cover, 1.25 - cover * 0.9, net);
    return vec4(foamLight(sunlightAt(worldPosition, vec3(0, 1, 0)) * throughClouds() * outOfTheShade()), white * 0.95);
}

// A drop, or a cloud of drops too small to tell apart: a soft disc. The normal slot holds the place on the disc.
vec4 shadeSpray()
{
    float edge = fadeOut(0.25, 1.0, length(worldNormal.xy));
    return vec4(foamLight(throughClouds()), edge * glow);
}

vec3 shadeFlake(vec3 albedo)
{
    return albedo * (uAmbientSky * 1.1 + uSunColor * 0.45 + glow);
}

vec3 shadeSmoke(vec3 albedo, vec3 normal, vec3 ambient)
{
    float sunlight = 0.35 + 0.35 * max(dot(normal, uSunDirection), 0.0);
    return albedo * (ambient * 1.1 + uSunColor * sunlight * outOfTheShade());
}

// Thin cloth, such as a curtain or a ghost. It glows a little on both sides, whichever side the light is on, because
// most of the light goes right through.
vec3 shadeSheer(vec3 albedo, vec3 normal, vec3 ambient)
{
    float facing = abs(dot(normal, uSunDirection));
    vec3 color = albedo * (ambient + uSunColor * (0.10 + 0.32 * facing));
    if (uLampCount > 0) color += albedo * 0.6 * (lampLight(normal) + lampLight(-normal));
    return color + pow(baseColor.rgb, vec3(2.2)) * glow;
}

// If one layer lets a share of the light pass, two layers let that share of a share pass: the shares multiply. Whoever
// looks along the cloth instead of straight at it has more of it in the way, as if it were several layers thick. So the
// edges of a ghost are dense and its middle is thin, and that is all the outline it needs.
float sheerOpacity(float opacity, float facingEye)
{
    float layers = 1.0 / max(facingEye, 0.16);
    return 1.0 - pow(1.0 - opacity, layers);
}

// ---- Air --------------------------------------------------------------------------------------------------------

// Far things take the color of the sky behind them, so the edge of the world never shows. That is why the fog has no
// color of its own.
vec3 addFog(vec3 color, vec3 toEye, float dist)
{
    float haze = 1.0 - exp(-pow(dist * uFog, 1.4));
    float nearGround = exp(-max(worldPosition.y, 0.0) * uMistFall);
    float mist = uMist * nearGround * (1.0 - exp(-max(dist - 18.0, 0.0) * 0.018));
    float fog = clamp(max(haze, mist), 0.0, 1.0);

    vec3 lineOfSight = -toEye;
    lineOfSight.y = max(lineOfSight.y, 0.015);              // below the horizon there is no sky to look up
    float shinesThrough = uKind == ICE ? 1.0 : 1.0 - 0.7 * clamp(glow, 0.0, 1.0);
    vec3 behind = skyColor(normalize(lineOfSight));
    if (fog > 0.1) behind += rainbowLight(-toEye) * smoothstep(0.1, 0.5, fog);  // near us it does not rain any more
    return mix(color, behind, fog * shinesThrough);
}

#ifndef IN_PRINTS
const vec3 DARK_ROOM = vec3(0.00837, 0.01345, 0.02778);     // what one sees through a window without a light, 0x1D2432

void main()
{
#ifdef IN_MIRROR
    // "discard" throws a pixel away. The card then can no longer skip hidden pixels before it has worked them out, so
    // it must stay out of the main picture. The mirror is a small one, and a program of its own.
    if (worldPosition.y < uWaterLevel) discard;             // what is under water is not in the reflection
#endif
    vec3 toEye = uEye - worldPosition;
    float dist = length(toEye);
    toEye /= dist;

    // Albedo: the color of the thing itself, before any light falls on it, in linear light.
    vec3 albedo = pow(baseColor.rgb * uTint.rgb, vec3(2.2));
    float opacity = uTint.a;
    vec3 normal = surfaceNormal(toEye);
    vec3 ambient = ambientLight(normal);

    bool isDarkPane = baseColor.a < 0.99;
    if (isDarkPane) albedo = mix(DARK_ROOM, albedo, baseColor.a);

    vec3 color;
    if (uKind == WATER)
    {
        color = shadeWater(toEye, dist);
        opacity = 1.0;
    }
    else if (uKind == FLAKES)
    {
        color = shadeFlake(albedo);
        opacity *= smoothstep(4.0, 9.0, dist);              // none right in front of the camera
    }
    else if (uKind == SMOKE)
    {
        color = shadeSmoke(albedo, normal, ambient);
        // The density follows the radius from the center, even for a flattened bank of mist.
        vec3 radial = normalize(worldPosition - matModel[3].xyz);
        opacity *= pow(max(dot(radial, toEye), 0.0), 1.6);
    }
    else if (uKind == SURF)
    {
        vec4 foam = glow > 0.0 ? shadeSpray() : shadeSurf();
        color = foam.rgb;
        opacity = foam.a;
    }
    else if (uKind == SHEER)
    {
        color = shadeSheer(albedo, normal, ambient);
        opacity = sheerOpacity(opacity, abs(dot(normal, toEye)));
    }
    else if (uKind == ICE)
    {
        color = shadeIce(albedo, normal, ambient, toEye, glow);
    }
    else if (uKind == HALO)
    {
        color = albedo * 1.6;
        opacity *= pow(max(dot(normal, toEye), 0.0), 4.0);
    }
    else
    {
        color = shadeSolid(albedo, normal, ambient, toEye);
        if (isDarkPane && uGlassShine > 0.0)
            color += paneMirror(normal, toEye) * uGlassShine * (1.0 - baseColor.a);
    }

    color = addFog(color, toEye, dist);
#ifdef IN_MIRROR
    finalColor = vec4(color, 1.0);     // still amounts of light; the water makes screen colors of it
#else
    finalColor = vec4(toScreen(color), opacity);
#endif
}
#endif
