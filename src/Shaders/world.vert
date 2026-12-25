#version 330

// Shared deformation keeps the shadow and color passes in sync without per-frame mesh uploads.

// Per vertex, filled by MeshBuilder. The names are the ones raylib looks for.
in vec3 vertexPosition;
in vec3 vertexNormal;
in vec4 vertexColor;
in vec2 vertexTexCoord;     // solid: (sway, glow); birds: (part, how much it follows the head or foot)
in vec4 vertexTangent;      // birds only, see PosedMesh.cs
in vec2 vertexTexCoord2;    // birds only

uniform mat4 mvp;           // raylib: from the model to the screen (model, view and projection in one)
uniform mat4 matModel;      // raylib: from the model to the world
uniform mat4 matNormal;     // raylib supplies the inverse transpose of matModel
uniform float uTime;        // seconds

// The numbers of SurfaceKind in C#.
const int SOLID = 0;
const int BIRD = 1;
const int WATER = 2;
const int FLAKES = 3;
const int SMOKE = 4;
const int SURF = 6;
const int GLOSSY = 7;
const int SHEER = 8;
const int ICE = 9;
uniform int uKind;

// How a bird is posed, set by Renderer.DrawBird.
uniform vec4 uPose;         // flap angle, wing openness, head yaw, flying blend
uniform vec4 uWing;         // shoulder x, shoulder y, distance to the elbow, extra angle of the outer wing
uniform vec3 uNeck;         // where the head turns, in the perched pose
uniform float uNod;         // how far the head is pushed forward while walking
uniform float uReach;       // how far the head swings forward halfway between the poses; 0 for a straight line
uniform vec4 uFeet;         // left foot forward and up, right foot forward and up

uniform int uFlock;
uniform vec4 uBirds[84];    // 12 instances, seven vectors each (FlockBatch.cs)
vec4 birdPose, birdWing, birdFeet;
float birdNod;

// The numbers of BirdPart in C#.
const int BODY = 0;
const int WING = 1;
const int LEFT_LEG = 2;
const int RIGHT_LEG = 3;

// How bright every light switch of the scene is, 0 to 1. A corner knows the number of its switch, and that is all it
// takes to switch a window off without touching the mesh. See Switchboard.cs.
const int NO_SWITCH = 255;
const int PANE = 128;           // added to the number for a pane of glass
uniform float uSwitches[127];

uniform vec3 uBoxCorner;    // the box in which snow and leaves fall
uniform vec3 uBoxSize;
uniform vec3 uFall;         // meters per second

// Passed on to world.frag, blended between the three corners of each triangle.
out vec3 worldPosition;
out vec3 worldNormal;
out vec4 baseColor;            // the fourth number is 1, except for a window without light behind it: 0
out float glow;

// Turns a vector in the flat plane of two axes. Angles in radians.
vec2 rotate(vec2 v, float angle)
{
    float c = cos(angle);
    float s = sin(angle);
    return vec2(c * v.x - s * v.y, s * v.x + c * v.y);
}

// Beats a spread wing: the inner part turns about the shoulder, the outer part about the elbow, at its own angle.
void flap(inout vec3 wing, inout vec3 normal)
{
    float side = wing.x < 0.0 ? -1.0 : 1.0;
    float fromShoulder = max(abs(wing.x) - birdWing.x, 0.0);
    float inner = min(fromShoulder, birdWing.z);
    float outer = max(fromShoulder - birdWing.z, 0.0);
    float innerAngle = birdPose.x;
    float outerAngle = birdPose.x + birdWing.w;
    wing.x = side * (birdWing.x + cos(innerAngle) * inner + cos(outerAngle) * outer);
    wing.y += sin(innerAngle) * inner + sin(outerAngle) * outer;
    normal.xy = rotate(normal.xy, side * (outer > 0.0 ? outerAngle : innerAngle));
}

// Turns a point of the head about the neck. The neck itself follows for a part.
void turnHead(inout vec3 head, inout vec3 normal, float share)
{
    float angle = -birdPose.z * share;
    head.xz = uNeck.xz + rotate(head.xz - uNeck.xz, angle);
    head.z += birdNod * share;
    normal.xz = rotate(normal.xz, angle);
}

// The two-pose trick. A bird is stored in two poses at once: perched in the position slot and flying in the normal
// slot (see PosedMesh.cs). Blending between the two gives every stage of taking off and landing. The normals of both
// poses are blended in the same way.
void poseBird(out vec3 position, out vec3 normal)
{
    vec3 perched = vertexPosition;
    vec3 flying = vertexNormal;
    vec3 perchedNormal = vertexTangent.xyz;
    vec3 flyingNormal = vec3(vertexTexCoord2, vertexTangent.w);
    float blend = birdPose.w;
    int part = int(vertexTexCoord.x + 0.5);
    if (part == WING)
    {
        flap(flying, flyingNormal);
        blend = birdPose.y;        // wings open and fold at their own pace
    }
    else if (part == LEFT_LEG || part == RIGHT_LEG)
    {
        // The hip stays where it is, the foot goes all the way, and the ankle about half.
        vec2 step = part == LEFT_LEG ? birdFeet.xy : birdFeet.zw;
        perched.zy += step * vertexTexCoord.y;
    }
    else
    {
        turnHead(perched, perchedNormal, vertexTexCoord.y);
    }
    position = mix(perched, flying, blend);
    if (part == BODY) position.z += uReach * 4.0 * blend * (1.0 - blend) * vertexTexCoord.y;
    normal = mix(perchedNormal, flyingNormal, blend);
}

// The position slot holds three random numbers per flake, the normal slot the offset of this corner (see
// SceneMeshes.cs). mod() wraps around: a flake that falls out of the bottom of the box comes back in at the top.
vec3 placeFlake()
{
    vec3 random = vertexPosition;
    bool isRain = vertexTexCoord.x > 0.5;
    if (isRain)
    {
        // Rain does not flutter or tumble: a strip, pulled out along the way it falls.
        vec3 drop = uBoxCorner + mod(random * uBoxSize + uFall * uTime, uBoxSize);
        return drop + vec3(vertexNormal.x, 0.0, 0.0) - normalize(uFall) * vertexNormal.y;
    }
    vec3 flutter = vec3(sin(uTime * 0.9 + random.y * 40.0), 0.0, cos(uTime * 0.7 + random.x * 40.0)) * 0.35;
    vec3 center = uBoxCorner + mod(random * uBoxSize + uFall * uTime + flutter, uBoxSize);

    float spin = uTime * (1.0 + random.z * 2.0) + random.x * 60.0;
    vec3 corner = vertexNormal;
    corner.xy = vec2(cos(spin) * corner.x - sin(spin) * corner.y, sin(spin) * corner.x + cos(spin) * corner.y);
    return center + corner;
}

// Every place on a shore counts its own waves, or the whole coast would be hit at the same moment.
float wavesSoFar(float along)
{
    const float SECONDS = 6.5;      // from one wave to the next
    return uTime / SECONDS + 0.30 * sin(along * 0.17) + 0.12 * sin(along * 0.43 + 2.0);
}

// Surf comes in two sorts (see Surf.cs). Both are nothing but a function of the time; no drop is remembered anywhere.
// The sheet lies on the sea, swells under the wave and climbs the rock when it hits. A drop of spray is thrown from the
// rock at that same moment, and follows the path of anything thrown: up, slower, over, and down ever faster.
vec3 placeSurf(vec3 position, out vec3 forFragment, out float opacity)
{
    float along = vertexTexCoord.y;
    float waves = wavesSoFar(along);
    float phase = fract(waves);
    bool isSheet = vertexTexCoord.x > -5.0;
    if (isSheet)
    {
        const float WIDTH = 7.0;
        float offshore = vertexTexCoord.x;
        float fromCrest = (offshore - WIDTH * (1.0 - phase)) / 1.6;
        float swell = 0.45 * exp(-fromCrest * fromCrest) * (1.0 - smoothstep(WIDTH * 0.6, WIDTH, offshore));
        float climb = 1.3 * exp(-max(offshore, 0.0) * 1.1) * phase * exp(-5.0 * phase) * 13.0;
        position.y += swell + climb;
        forFragment = vec3(offshore, along, waves);
        opacity = 0.0;
        return position;
    }
    const float SECONDS = 6.5;
    float random = vertexColor.b;
    float age = phase * SECONDS - 0.25 * random;
    float force = 0.45 + 0.55 * fract(sin(floor(waves) * 12.9 + along) * 43758.5);     // no two waves are the same
    vec2 outward = vertexColor.rg * 2.0 - 1.0;
    float life = 1.5 + 0.7 * random;
    float share = clamp(age / life, 0.0, 1.0);
    float size = -vertexTexCoord.x - 5.0;
    vec3 speed = vec3(outward.x, 0.0, outward.y) * (0.8 + 1.5 * fract(random * 7.0)) * force;
    speed.y = (3.5 + 8.0 * fract(random * 13.0)) * force;
    position += speed * age - vec3(0.0, 3.6 * age * age, 0.0);
    position.xz += vec2(0.9, 0.2) * age * age;                  // and the wind takes it
    bool isMist = size > 0.35;
    position.xy += vertexNormal.xy * size * (isMist ? 0.5 + 1.6 * share : 1.0);     // mist spreads, a drop does not
    forFragment = vec3(vertexNormal.xy, 0.0);
    float thickness = isMist ? 0.42 : 0.95;
    opacity = (age > 0.0 ? 1.0 : 0.0) * (1.0 - share) * thickness + 0.0001;
    return position;
}

// Wind: two waves that travel over the scene, so neighboring trees move almost, but not quite, together.
vec3 swayInWind(vec3 position, float sway)
{
    vec3 world = (matModel * vec4(position, 1.0)).xyz;
    float gust = sin(uTime * 1.1 + world.x * 0.35 + world.z * 0.2) + 0.5 * sin(uTime * 2.7 + world.y);
    position.x += sway * 0.05 * gust;
    return position;
}

void main()
{
    vec3 position = vertexPosition;
    vec3 normal = vertexNormal;
    glow = 0.0;

    if (uKind == BIRD)
    {
        if (uFlock != 0)
        {
            int i = gl_InstanceID * 7;
            mat4 model = mat4(uBirds[i], uBirds[i+1], uBirds[i+2], uBirds[i+3]);
            birdNod = model[0].w;
            model[0].w = 0.0;
            birdPose = uBirds[i+4];
            birdWing = uBirds[i+5];
            birdFeet = uBirds[i+6];
            poseBird(position, normal);
            worldPosition = (model * vec4(position, 1.0)).xyz;
            // Bird.Transform uses a uniform scale. The pass supplies view-projection alone.
            worldNormal = dot(normal, normal) < 0.01 ? vec3(0.0) : normalize(mat3(model) * normal);
            baseColor = vertexColor;
            gl_Position = mvp * vec4(worldPosition, 1.0);
            return;
        }
        birdPose = uPose;
        birdWing = uWing;
        birdFeet = uFeet;
        birdNod = uNod;
        poseBird(position, normal);
    }
    else if (uKind == FLAKES)
    {
        position = placeFlake();
        normal = vec3(0.0, 1.0, 0.0);
        glow = vertexTexCoord.y;
    }
    else if (uKind == SOLID || uKind == GLOSSY)
    {
        float sway = vertexTexCoord.x;
        if (sway > 0.0) position = swayInWind(position, sway);
        glow = vertexTexCoord.y;
    }
    else if (uKind == SHEER || uKind == ICE)
    {
        glow = vertexTexCoord.y;
    }
    else if (uKind == SURF)
    {
        worldPosition = placeSurf(position, worldNormal, glow);
        baseColor = vec4(1.0);
        gl_Position = mvp * vec4(worldPosition, 1.0);
        return;
    }

    worldPosition = (matModel * vec4(position, 1.0)).xyz;
    worldNormal = dot(normal, normal) < 0.01 ? vec3(0.0) : normalize(mat3(matNormal) * normal);
    baseColor = vertexColor;
    int number = int(vertexColor.a * 255.0 + 0.5);
    if (number != NO_SWITCH)
    {
        float level = uSwitches[number % PANE];
        glow *= level;
        baseColor.a = number >= PANE ? level : 1.0;
    }
    gl_Position = mvp * vec4(position, 1.0);
}
