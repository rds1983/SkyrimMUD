namespace SkyrimMUD.Server;

public sealed record SessionSnapshot(int TravelerNumber, string Name, int CurrentRoomId);

public sealed record ServerSnapshot(
	long ProcessedCommands,
	IReadOnlyList<SessionSnapshot> Sessions,
	long RejectedInputs,
	IReadOnlyList<MobileSnapshot> Mobiles);
