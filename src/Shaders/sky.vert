#version 330

// The sky is one rectangle that covers the screen. Its corners are already screen positions (-1 to 1), so there is no
// camera to apply. Depth 0.9999 puts it behind everything else.
in vec3 vertexPosition;

out vec2 screenPosition;

void main()
{
    screenPosition = vertexPosition.xy;
    gl_Position = vec4(vertexPosition.xy, 0.9999, 1.0);
}
