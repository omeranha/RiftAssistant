using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace RiftAssistant.Engine;

public class Window
{
	public string WindowTitle = "Diablo III";

	public IntPtr Handle = IntPtr.Zero;

	public uint ProcessId;

	public WINDOWPLACEMENT WindowPlacement;

	public float WidescreenOffset { get; set; }

	public Point Offset { get; set; }

	public Size Size { get; set; }

	public float Aspect { get; set; }

	public bool IsForeground { get; set; }

	public float HeightUiRatio { get; set; }

	public int CursorX { get; set; }

	public int CursorY { get; set; }

	public static WorldCoordinate Center => CoreCollector.LocalPlayer.FloorCoordinate;

	public static Rectangle GroundRectangle => new(0, 0, GameWindowManager.Window.Size.Width, CoreCollector.D3Memory.IsUiHidden ? GameWindowManager.Window.Size.Height : Convert.ToInt32((double)CoreCollector.UiElements.InGameBottomHudUiElement.rectangle.Y * 1.015));

	public Window()
	{
		WindowPlacement = default;
		WindowPlacement.length = Marshal.SizeOf(WindowPlacement);
	}

	public bool CursorInsideRect(float x, float y, float w, float h)
	{
		if ((float)CursorX >= x && (float)CursorX < x + w && (float)CursorY >= y) {
			return (float)CursorY < y + h;
		}
		return false;
	}

	public static ScreenCoordinate CreateScreenCoordinate(float x, float y)
	{
		return new ScreenCoordinate(x, y);
	}

	public static WorldCoordinate CreateWorldCoordinate(WorldCoordinate source)
	{
		return CreateWorldCoordinate(source.X, source.Y, source.Z);
	}

	public static WorldCoordinate CreateWorldCoordinate(float worldX, float worldY, float worldZ)
	{
		return new WorldCoordinate(worldX, worldY, worldZ);
	}

	public void WorldToScreenCoordinate(float worldX, float worldY, float worldZ, out float screenX, out float screenY)
	{
		float deltaX = worldX - Center.X;
		float deltaY = worldY - Center.Y;
		float deltaZ = worldZ - Center.Z;
		float depth = -0.515f * deltaX - 0.514f * deltaY - 0.686f * deltaZ + 97.985f;
		if (depth < 1f) {
			depth = 1f;
		}
		float ndcX = (-1.682f * deltaX + 1.683f * deltaY + 0.007045f) / depth;
		float ndcY = (-1.54f * deltaX - 1.539f * deltaY + 2.307f * deltaZ + 6.161f) / depth;
		ndcX /= Aspect;
		screenX = (ndcX + 1f) / 2f * (float)Size.Width;
		screenY = (1f - ndcY) / 2f * (float)Size.Height;
	}

	public ScreenCoordinate WorldToScreenCoordinate(float worldX, float worldY, float worldZ, bool raw = false, bool ultraPrecise = false)
	{
		ScreenCoordinate screenCoordinate = CreateScreenCoordinate(0f, 0f);
		SetScreenCoordinate(screenCoordinate, worldX, worldY, worldZ, raw, ultraPrecise);
		return screenCoordinate;
	}

	public void SetScreenCoordinate(ScreenCoordinate screenCoordinate, float worldX, float worldY, float worldZ, bool raw = false, bool ultraPrecise = false)
	{
		float deltaX = worldX - Center.X;
		float deltaY = worldY - Center.Y;
		float deltaZ = worldZ - Center.Z;
		float depth = -0.515f * deltaX - 0.514f * deltaY - 0.686f * deltaZ + 97.985f;
		if (depth < 1f) {
			depth = 1f;
		}
		float ndcX = (-1.682f * deltaX + 1.683f * deltaY + 0.007045f) / depth;
		float ndcY = (-1.54f * deltaX - 1.539f * deltaY + 2.307f * deltaZ + 6.161f) / depth;
		float viewDepth = (-0.515f * deltaX - 0.514f * deltaY - 0.686f * deltaZ + 97.002f) / depth;
		ndcX /= Aspect;
		if (!raw) {
			float shrinkFactor = (ultraPrecise ? 0.995f : 0.98f);
			while (Math.Abs(ndcX) >= 1f || Math.Abs(ndcY) >= 1f || viewDepth <= 0f) {
				deltaX *= shrinkFactor;
				deltaY *= shrinkFactor;
				deltaZ *= shrinkFactor;
				depth = -0.515f * deltaX + -0.514f * deltaY + -0.686f * deltaZ + 97.985f;
				if (depth < 1f) {
					depth = 1f;
				}
				ndcX = (-1.682f * deltaX + 1.683f * deltaY + 0.007045f) / depth;
				ndcY = (-1.54f * deltaX + -1.539f * deltaY + 2.307f * deltaZ + 6.161f) / depth;
				viewDepth = (-0.515f * deltaX + -0.514f * deltaY + -0.686f * deltaZ + 97.002f) / depth;
				ndcX /= Aspect;
			}
		}
		screenCoordinate.X = (ndcX + 1f) / 2f * (float)Size.Width;
		screenCoordinate.Y = (1f - ndcY) / 2f * (float)Size.Height;
	}

	public static bool CalculateMidPointByDistance(WorldCoordinate targetCoordinate, float targetDistance, WorldCoordinate midPoint)
	{
		float deltaX = targetCoordinate.X - Center.X;
		float deltaY = targetCoordinate.Y - Center.Y;
		float distance = (float)Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
		if (distance == targetDistance) {
			midPoint.Set(targetCoordinate);
			return false;
		}
		if (distance > targetDistance) {
			midPoint.Set(Center.X + deltaX * (targetDistance / distance), Center.Y + deltaY * (targetDistance / distance), Center.Z);
			return true;
		}
		if (distance < targetDistance) {
			midPoint.Set(Center.X + deltaX * (targetDistance / distance), Center.Y + deltaY * (targetDistance / distance), Center.Z);
		}
		return false;
	}

	public WorldCoordinate CalculateMidPointByRatio(WorldCoordinate targetCoordinate, float ratio)
	{
		float deltaX = targetCoordinate.X - Center.X;
		float deltaY = targetCoordinate.Y - Center.Y;
		float deltaZ = targetCoordinate.Z - Center.Z;
		float depth = Math.Max(1f, -0.515f * deltaX + -0.514f * deltaY + -0.686f * deltaZ + 97.985f);
		float ndcX = (-1.682f * deltaX + 1.683f * deltaY + 0.007045f) / depth;
		float ndcY = (-1.54f * deltaX + -1.539f * deltaY + 2.307f * deltaZ + 6.161f) / depth;
		float viewDepth = (-0.515f * deltaX + -0.514f * deltaY + -0.686f * deltaZ + 97.002f) / depth;
		ndcX /= Aspect;
		while (Math.Abs(ndcX) >= ratio || Math.Abs(ndcY) >= ratio || viewDepth <= 0f) {
			deltaX *= 0.98f;
			deltaY *= 0.98f;
			deltaZ *= 0.98f;
			depth = Math.Max(1f, -0.515f * deltaX + -0.514f * deltaY + -0.686f * deltaZ + 97.985f);
			ndcX = (-1.682f * deltaX + 1.683f * deltaY + 0.007045f) / depth;
			ndcY = (-1.54f * deltaX + -1.539f * deltaY + 2.307f * deltaZ + 6.161f) / depth;
			viewDepth = (-0.515f * deltaX + -0.514f * deltaY + -0.686f * deltaZ + 97.002f) / depth;
			ndcX /= Aspect;
		}
		while (!(Math.Abs(ndcX) >= ratio) && !(Math.Abs(ndcY) >= ratio)) {
			deltaX *= 1.02f;
			deltaY *= 1.02f;
			deltaZ *= 1.02f;
			depth = Math.Max(1f, -0.515f * deltaX + -0.514f * deltaY + -0.686f * deltaZ + 97.985f);
			ndcX = (-1.682f * deltaX + 1.683f * deltaY + 0.007045f) / depth;
			ndcY = (-1.54f * deltaX + -1.539f * deltaY + 2.307f * deltaZ + 6.161f) / depth;
			ndcX /= Aspect;
		}
		return CreateWorldCoordinate(Center.X + deltaX, Center.Y + deltaY, Center.Z + deltaZ);
	}
}
