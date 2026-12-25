#version 330

// Runs once for every corner of every footprint. The slots are filled by PrintMesh.cs.

in vec3 vertexPosition;         // on the ground
in vec3 vertexNormal;           // of the ground
in vec2 vertexTexCoord;         // the place on the print, in foot lengths
in vec4 vertexTangent;          // shape, size (meters), when it was made (seconds), and its number
in vec2 vertexTexCoord2;        // how clear it was at first; the second number is not used

uniform mat4 mvp;               // raylib: from the world to the screen
uniform vec3 uEye;              // the camera
uniform vec4 uPrints;           // seconds now, seconds that a print lasts, number of the newest, most at a time

// What world.frag expects of everything that it gives light to.
out vec3 worldPosition;
out vec3 worldNormal;
out vec4 baseColor;
out float glow;

out vec2 onPrint;
flat out int shape;
flat out float size;
flat out float strength;

// How much is left of a print. It fades with time. And because there is only room for so many, the oldest ones also
// fade when their place is about to be taken, or they would vanish with a jump.
float whatIsLeft(float born, float number)
{
    if (number < 0.0) return 1.0;       // it was there before us, and it will be there after us
    float age = (uPrints.x - born) / uPrints.y;
    float queue = (uPrints.z - number) / uPrints.w;
    return (1.0 - smoothstep(0.35, 1.0, age)) * (1.0 - smoothstep(0.75, 1.0, queue));
}

void main()
{
    worldPosition = vertexPosition;
    worldNormal = vertexNormal;
    baseColor = vec4(1.0);
    glow = 0.0;
    onPrint = vertexTexCoord;
    shape = int(vertexTangent.x + 0.5);
    size = vertexTangent.y;
    strength = vertexTexCoord2.x * whatIsLeft(vertexTangent.z, vertexTangent.w);

    // Two surfaces at the same height fight over who is in front, and flicker: the depth buffer rounds, now this way,
    // now that way. So a print is moved a little toward the eye, along the line of sight. That way it stays on the
    // very same pixels, but wins. (Raising it off the ground instead would make it hover beside its own foot.)
    const float TOWARD_EYE = 0.10;     // meters
    gl_Position = mvp * vec4(vertexPosition + normalize(uEye - vertexPosition) * TOWARD_EYE, 1.0);
    if (strength < 0.02) gl_Position = vec4(0.0);       // all corners in one point: nothing to draw
}
