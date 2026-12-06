using System;

namespace RiftAssistant.Engine;

public class ScreenCoordinate(float initialX, float initialY)
{
	public float X { get; set; } = initialX;

	public float Y { get; set; } = initialY;

	public void Set(float x, float y)
	{
		X = x;
		Y = y;
	}

	public override string ToString()
	{
		return X.ToString("F0") + ":" + Y.ToString("F0");
	}

	public ScreenCoordinate Offset(float ox, float oy)
	{
		return Window.CreateScreenCoordinate(X + ox, Y + oy);
	}

	public float DistanceToCursor()
	{
		var window = GameWindowManager.Window;
		float deltaX = (float)window.CursorX - X;
		float deltaY = (float)window.CursorY - Y;
		return (float)Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
	}

	public WorldCoordinate ToWorldCoordinate()
	{
		var window = GameWindowManager.Window;
		double normalizedX = (X * 2f / (float)window.Size.Width - 1f) * window.Aspect;
		double normalizedY = 1f - Y * 2f / (float)window.Size.Height;
		double worldOffsetX = (29526432200.0 * normalizedX + 32982475226.0 * normalizedY - 2075961051.0) / (200.0 * (1025.0 * normalizedX + 1731293.0 * normalizedY - 5180418.0));
		double worldOffsetY = (5908959400.0 * normalizedX - 6592285673.0 * normalizedY + 414078108.0) / (-41000.0 * normalizedX - 69251720.0 * normalizedY + 207216720.0);
		return Window.CreateWorldCoordinate(Window.Center.X + (float)worldOffsetX, Window.Center.Y + (float)worldOffsetY, Window.Center.Z);
	}
}
