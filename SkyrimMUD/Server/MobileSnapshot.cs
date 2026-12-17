namespace SkyrimMUD.Server;

public sealed record MobileSnapshot(
	string DefinitionId,
	int CurrentRoomId,
	int CurrentHealth,
	string? TargetName);
