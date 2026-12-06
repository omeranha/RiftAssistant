using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;

namespace RiftAssistant.Engine;

internal class WaypointManager
{
	public Dictionary<ulong, Waypoint> MapWaypoints { get; internal set; } = new(80);

	private r_Waypoint[] waypoints = null!;
	private readonly Stopwatch stopwatch = new();
	private int delay;

	internal void Clear()
	{
		MapWaypoints.Clear();
		delay = 0;
	}

	internal void Update()
	{
		if (delay != 0 && stopwatch.ElapsedMilliseconds < delay) {
			return;
		}

		stopwatch.Restart();
		var newWaypoints = new Dictionary<ulong, Waypoint>(MapWaypoints.Count);
		long waypointsAddress = GameWindowManager.Read<long>(CoreCollector.D3Memory.WaypointManagerAddress);
		int waypointCount = GameWindowManager.Read<int>(CoreCollector.D3Memory.WaypointManagerAddress + 8);
		if (waypointCount > 0 && waypointCount < 1000) {
			if (waypoints == null || waypoints.Length != waypointCount) {
				waypoints = new r_Waypoint[waypointCount];
			}

			waypoints = GameWindowManager.ReadArray<r_Waypoint>(waypointsAddress, waypointCount);
			for (int i = 0; i < waypointCount; i++) {
				ref r_Waypoint rawWaypoint = ref waypoints[i];
				uint areaSno = rawWaypoint.AreaSno;

				if (areaSno == 0 || areaSno == uint.MaxValue) continue;

				uint waypointKey = (areaSno << 10) + rawWaypoint.Act;
				if (!MapWaypoints.TryGetValue(waypointKey, out var value) || value == null) {
					SnoArea? snoArea = SnoData.Areas.GetSnoArea(areaSno);
					if (snoArea == null) continue;

					value = new Waypoint(snoArea, (BountyAct)rawWaypoint.Act, new PointF(rawWaypoint.X, rawWaypoint.Y));
				}
				newWaypoints[waypointKey] = value;
			}

			delay = newWaypoints.Count == MapWaypoints.Count ? 250 : 0;
			MapWaypoints = newWaypoints;
		} else {
			Clear();
		}
	}
}