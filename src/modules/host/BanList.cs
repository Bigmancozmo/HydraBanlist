using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace HydraMenu.modules.host;

internal static class BanList
{
	private static readonly HashSet<string> Ids = new(StringComparer.OrdinalIgnoreCase);

	public static void Load()
	{
		Ids.Clear();
		var path = Path.Combine(BepInEx.Paths.ConfigPath, "banlist.txt");
		if (!File.Exists(path))
		{
			File.WriteAllText(path, "// One player per line\n// Add their PUID and/or friend code, with a space in between\n");
			Hydra.Log.LogInfo($"Created empty ban list at {path}");
			return;
		}

		foreach (var line in File.ReadLines(path))
		{
			var trimmed = line.Trim();
			if (trimmed.Length == 0 || trimmed.StartsWith("//")) continue;

			foreach (var id in trimmed.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
				Ids.Add(id);
		}
	}

	public static bool Contains(ClientData c) =>
		(!string.IsNullOrEmpty(c.ProductUserId) && Ids.Contains(c.ProductUserId)) ||
		(!string.IsNullOrEmpty(c.FriendCode) && Ids.Contains(c.FriendCode));
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerJoined))]
internal static class BanListJoinPatch
{
	static void Postfix(AmongUsClient __instance, ClientData data)
	{
		Debug.Log($"Player '${data.PlayerName}' joined!");
		Debug.Log($"PUID: {data.ProductUserId}");
		Debug.Log($"Code: {data.FriendCode}");
		if (__instance.AmHost && data != null && BanList.Contains(data))
			__instance.KickPlayer(data.Id, true);
	}
}