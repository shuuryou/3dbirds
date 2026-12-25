// What a footprint looks like. Pasted behind world.frag, so that prints get the same light, shadows, lamps and fog
// as everything else. Yet it is a program of its own, because it throws pixels away (discard). Whether a pixel is thrown
// away is only known at the end, so for a program that does this the card has to give up its best trick: looking first
// whether something else stands in front, and then not running the program at all. As one more kind of surface in
// world.frag, a few footprints made every tree in every scene slower.
//
// Nothing here is a picture. Every shape is a formula that answers one question: how far is this point from the edge of
// the mark? Below zero it is inside. That is called a signed distance, and it is handy: the smaller of two distances is
// both shapes together, and the same number gives a sharp edge up close, a soft one far away, and a rim all around.
//
// A place on a print is (to the right, forward), in foot lengths, with the middle of the foot at (0, 0).

uniform vec3 uGroundColor;

in vec2 onPrint;                // the place on the print, in foot lengths
flat in int shape;              // "flat": the same number for all pixels of a print, not blended between its corners
flat in float size;             // meters
flat in float strength;         // 0..1

// The numbers of PrintShape in C#.
const int SONGBIRD = 0;
const int CRANE = 1;
const int PARROT = 2;
const int WEBBED = 3;
const int PELICAN = 4;
const int CAT = 5;
const int DOG = 6;
const int HOOF = 7;
const int TORTOISE = 8;
const int SLIPPER = 9;
const int BOOT = 10;
const int LANTERN = 11;
const int TIRE = 12;

// A toe: a line from one point to another, with a round end.
float toe(vec2 place, vec2 from, vec2 to, float radius)
{
    vec2 line = to - from;
    float along = clamp(dot(place - from, line) / dot(line, line), 0.0, 1.0);
    return length(place - from - line * along) - radius;
}

// Not the exact distance to an oval, but close enough near its edge.
float oval(vec2 place, vec2 middle, vec2 radii)
{
    return (length((place - middle) / radii) - 1.0) * min(radii.x, radii.y);
}

vec2 mirrored(vec2 place) { return vec2(abs(place.x), place.y); }       // whatever is on the right is on the left too

float birdToes(vec2 place, vec2 outerToe, float hindToe)
{
    const vec2 HEEL = vec2(0.0, -0.12);
    float middle = toe(place, HEEL, vec2(0.0, 0.48), 0.045);
    float outer = toe(mirrored(place), HEEL, outerToe, 0.045);
    float hind = hindToe > 0.0 ? toe(place, HEEL, HEEL - vec2(0.0, hindToe), 0.040) : 1.0;
    return min(min(middle, outer), hind);
}

// Skin leaves a shallower mark than the toes that carry the weight. "Depth" is how deep it is inside the edge.
float webbedFoot(vec2 place, vec2 outerToe, float hindToe, out float depth)
{
    float toes = birdToes(place, outerToe, hindToe);
    // Between two toes: on the inner side of the outer one, and behind a line that hangs in between their tips.
    vec2 side = mirrored(place);
    vec2 heel = vec2(0.0, -0.12);
    vec2 alongOuter = normalize(outerToe - heel);
    float outside = dot(side - heel, vec2(alongOuter.y, -alongOuter.x));
    float sag = 0.10 * sin(clamp(side.x / outerToe.x, 0.0, 1.0) * 3.14159);
    float front = side.y - mix(0.44, outerToe.y, clamp(side.x / outerToe.x, 0.0, 1.0)) + sag;
    float skin = max(outside, front);
    depth = mix(1.0, 0.55, smoothstep(-0.01, 0.04, toes));
    return min(toes, skin);
}

// Where a paw goes into soft ground, it takes the ground around it down as well: a shallow bowl with the pads in it.
// From a distance the bowl is all one sees of it.
float inBowl(float pads, vec2 place, vec2 radii, out float depth)
{
    depth = mix(1.0, 0.62, smoothstep(-0.02, 0.03, pads));
    return min(pads, oval(place, vec2(0.0), radii));
}

float paw(vec2 place, bool hasClaws)
{
    vec2 side = mirrored(place);
    float pad = min(oval(place, vec2(0.0, -0.20), vec2(0.25, 0.15)), oval(side, vec2(0.14, -0.27), vec2(0.12, 0.11)));
    float inner = oval(side, vec2(0.115, 0.22), vec2(0.085, 0.13));
    float outer = oval(side, vec2(0.30, 0.03), vec2(0.080, 0.125));
    float all = min(pad, min(inner, outer));
    if (!hasClaws) return all;
    float claws = min(oval(side, vec2(0.10, 0.44), vec2(0.028, 0.06)), oval(side, vec2(0.32, 0.25), vec2(0.028, 0.06)));
    return min(all, claws);
}

float hoof(vec2 place)
{
    vec2 side = mirrored(place);
    side.x -= 0.035 * (0.45 - side.y);                      // the two halves lean toward each other in front
    float narrow = 0.17 * sqrt(clamp(0.62 - side.y, 0.02, 1.0));
    float clove = oval(side, vec2(0.165, 0.06), vec2(narrow, 0.40));
    return min(clove, oval(side, vec2(0.20, -0.50), vec2(0.055, 0.07)));     // and two small toes at the back
}

float tortoise(vec2 place)
{
    float nails = 1.0;
    for (int i = 0; i < 4; i++)
    {
        float angle = (float(i) - 1.5) * 0.48;
        nails = min(nails, oval(place, vec2(sin(angle), cos(angle)) * 0.45, vec2(0.045, 0.085)));
    }
    return min(oval(place, vec2(0.0, -0.06), vec2(0.38, 0.36)), nails);
}

float sixSided(vec2 place, float radius)
{
    vec2 side = abs(place);
    return max(side.y * 0.866 + side.x * 0.5, side.x) - radius * 0.866;
}

// Returns the distance to the edge, in foot lengths, and how deep it is inside (1 is as deep as it gets).
float distanceToPrint(vec2 place, out float depth)
{
    depth = 1.0;
    if (shape == SONGBIRD) return birdToes(place, vec2(0.30, 0.33), 0.36);
    if (shape == CRANE) return birdToes(place, vec2(0.46, 0.24), 0.0);
    if (shape == PARROT)
    {
        vec2 side = mirrored(place);
        float front = toe(side, vec2(0.04, 0.0), vec2(0.17, 0.42), 0.055);
        float back = toe(side, vec2(0.04, 0.0), vec2(0.20, -0.36), 0.055);
        return min(front, back);
    }
    if (shape == WEBBED) return webbedFoot(place, vec2(0.36, 0.30), 0.0, depth);
    if (shape == PELICAN) return webbedFoot(place, vec2(0.40, 0.22), 0.30, depth);
    if (shape == CAT) return inBowl(paw(place, false), place, vec2(0.42, 0.44), depth);
    // A fox has a narrower foot than a cat.
    if (shape == DOG) return inBowl(paw(place * vec2(1.18, 1.0), true), place, vec2(0.38, 0.50), depth);
    if (shape == HOOF) return inBowl(hoof(place), place, vec2(0.36, 0.52), depth);
    if (shape == TORTOISE) return tortoise(place);
    if (shape == SLIPPER)
        return min(oval(place, vec2(0.0, 0.14), vec2(0.23, 0.34)), oval(place, vec2(0.0, -0.24), vec2(0.19, 0.24)));
    if (shape == BOOT)
        return min(oval(place, vec2(0.0, 0.17), vec2(0.19, 0.31)), oval(place, vec2(0.0, -0.33), vec2(0.15, 0.15)));
    if (shape == LANTERN)
    {
        depth = 0.75 + 0.25 * smoothstep(-0.10, -0.03, sixSided(place, 0.5));       // deepest under its edge
        return sixSided(place, 0.5);
    }
    if (shape == TIRE)
    {
        // The tread: grooves in the rubber that leave ridges in the snow, slanting to both sides.
        float grooves = abs(fract(place.y * 0.7 + abs(place.x) * 0.8) - 0.5) * 2.0;
        depth = 0.55 + 0.45 * smoothstep(0.25, 0.55, grooves);
    }
    return abs(place.x) - 0.5;
}

// ---- Light ------------------------------------------------------------------------------------------------------

// How high the ground is at a place on a print, in foot lengths: below zero in the hollow, a little above it on the rim
// that was pushed up around it. Also returns how far inside the mark the place is, and how much on the rim, 0..1.
float heightOfPrint(vec2 place, float pixel, out float inside, out float rim)
{
    const float RIM = 0.11;             // the width of the rim
    float depth;
    float dist = distanceToPrint(place, depth);
    // Far away a toe is thinner than a pixel. Then the edge has to be as soft as a pixel is wide, and the mark fainter.
    float soft = max(pixel, 0.03);
    depth = mix(depth, 0.85, smoothstep(0.06, 0.16, pixel));        // nor can one count the toes from there
    inside = fadeOut(-soft, soft, dist) * depth * min(1.0, 0.16 / soft + 0.25);
    rim = fadeOut(0.0, RIM + soft, dist) * (1.0 - inside) * min(1.0, 0.06 / soft);
    return 0.035 * rim - 0.09 * inside;
}

// A dent without a dent. The rectangle is flat, but its normal is tilted as if there were a hollow with a raised rim,
// and the light falls for it: the wall that faces the sun is bright, the one opposite is dark. This is called bump
// mapping. The slope says how much the height changes to the right and forward on the print. dFdx and dFdy know how
// far one pixel takes us, both on the print and in the world, and that is enough to lean the normal over.
vec3 bumpedNormal(vec3 normal, vec2 place, vec2 slope)
{
    vec3 across = dFdx(worldPosition);
    vec3 down = dFdy(worldPosition);
    vec3 sideX = cross(down, normal);
    vec3 sideY = cross(normal, across);
    float area = dot(across, sideX);
    vec3 uphill = sign(area) * (dot(slope, dFdx(place)) * sideX + dot(slope, dFdy(place)) * sideY);
    return normalize(abs(area) * normal - uphill);
}

void main()
{
    float pixel = 0.5 * length(fwidth(onPrint));        // the size of one pixel, in foot lengths
    float inside, rim, ignored;
    float height = heightOfPrint(onPrint, pixel, inside, rim);
    float opacity = min(inside * 1.3 + 0.6 * rim, 1.0) * strength;
    if (opacity < 0.01) discard;

    // Look a little to the right and a little forward: that is how one finds out which way is uphill.
    const float STEP = 0.02;
    vec2 slope = vec2(
        heightOfPrint(onPrint + vec2(STEP, 0.0), pixel, ignored, ignored) - height,
        heightOfPrint(onPrint + vec2(0.0, STEP), pixel, ignored, ignored) - height) / STEP * size;
    slope *= min(1.0, 0.08 / pixel);                    // walls narrower than a pixel would only sparkle

    vec3 toEye = uEye - worldPosition;
    float dist = length(toEye);
    toEye /= dist;
    vec3 normal = bumpedNormal(normalize(worldNormal), onPrint, slope);
    vec3 ambient = ambientLight(normal);
    vec3 ground = pow(uGroundColor, vec3(2.2));
    // Down in a hollow one sees less of the sun and less of the sky. Of the two the sky lasts longest, and it is blue.
    const vec3 IN_HOLLOW = vec3(0.26, 0.35, 0.52);
    vec3 color = shadeSolid(ground, normal, ambient, toEye) * mix(vec3(1.0 + 0.10 * rim), IN_HOLLOW, inside);
    finalColor = vec4(toScreen(addFog(color, toEye, dist)), opacity);
}
