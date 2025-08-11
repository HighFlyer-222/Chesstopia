using BepInEx.Logging;
using Polytopia.Data;
using HarmonyLib;
using PolytopiaBackendBase.Game;

namespace Chesstopia;
public static class Main
{
    private static ManualLogSource? modLogger;
    public static void Load(ManualLogSource logger)
    {
        EnumCache<GameMode>.AddMapping("chesstopia", (GameMode)Enum.GetValues(typeof(GameMode)).Length);
        EnumCache<GameMode>.AddMapping("chesstopia", (GameMode)Enum.GetValues(typeof(GameMode)).Length);
        Harmony.CreateAndPatchAll(typeof(Main));
        modLogger = logger;
        
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PathFinder), "GetMoveOptions")]
    public static void PathFinder_GetMoveOptions(this GameState gameState, UnitState unit, ref Il2CppSystem.Collections.Generic.List<WorldCoordinates> __result) {
        if (__result.Count == 0) return;
        gameState.TryGetPlayer(unit.owner, out PlayerState playerState);
        bool ortho = unit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiaorthogonal"), gameState);
        bool diag = unit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiadiagonal"), gameState);
        bool pawn = unit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiapawnmovement"), gameState);
        bool knight = unit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiaknightmovement"), gameState);
        if (!(ortho || diag || pawn || knight)) return;
        for (int i = __result.Count - 1; i >= 0; i--) {
            int pawnmove = 1;
            if (playerState.tribe == EnumCache<TribeData.Type>.GetType("chesstopiawhite") && unit.coordinates.x == 1)
                pawnmove = 2;
            if (playerState.tribe == EnumCache<TribeData.Type>.GetType("chesstopiablack") && unit.coordinates.x == 6)
                pawnmove = 2;
            if (!(
            (ortho && (unit.coordinates.x == __result[i].x) != (unit.coordinates.y == __result[i].y) && CanGoThereInAStraightLine(unit.coordinates, __result[i], gameState.Map)) ||
            (diag && Math.Abs(unit.coordinates.x - __result[i].x) == Math.Abs(unit.coordinates.y - __result[i].y) && CanGoThereInAStraightLine(unit.coordinates, __result[i], gameState.Map)) ||
            (pawn && playerState.tribe == EnumCache<TribeData.Type>.GetType("chesstopiawhite") && unit.coordinates.x - __result[i].x >= -pawnmove && unit.coordinates.x - __result[i].x < 0 && unit.coordinates.y == __result[i].y) ||
            (pawn && playerState.tribe == EnumCache<TribeData.Type>.GetType("chesstopiablack") && unit.coordinates.x - __result[i].x > 0 && unit.coordinates.x - __result[i].x <= pawnmove && unit.coordinates.y == __result[i].y) ||
            (knight && ((Math.Abs(unit.coordinates.x - __result[i].x) == 2 && Math.Abs(unit.coordinates.y - __result[i].y) == 1) || (Math.Abs(unit.coordinates.x - __result[i].x) == 1 && Math.Abs(unit.coordinates.y - __result[i].y) == 2)))
            )) {
                __result.RemoveAt(i);
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MoveAction), "ExecuteDefault")]
    public static void MoveAction_ExecuteDefault(GameState gameState, MoveAction __instance) {
        gameState.TryGetUnit(__instance.UnitId, out UnitState unitState);
        gameState.TryGetPlayer(__instance.PlayerId, out PlayerState playerState);
        gameState.GameLogicData.TryGetData(unitState.type, out UnitData unitData);
        if (!unitData.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiachess"))) return;
        Il2CppSystem.Collections.Generic.List<UnitState> list = new(10);
		gameState.Map.GetPlayerUnits(playerState.Id, list);
		for (int i = 0; i < list.Count; i++)
		{
			UnitState unitState2 = list[i];
			if (unitState2.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiachess"), gameState) && unitState2 != unitState) {
				unitState2.attacked = true;
				unitState2.moved = true;
			}
		}
        foreach (Unit unit in MapRenderer.Current.RenderedUnits)
        {
            if (unit.UnitState.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiachess"), gameState) && unit.UnitState.owner == __instance.PlayerId) {
                unit.UpdateObject();
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(UnitDataExtensions), "GetAttackOptionsAtPosition")]
    public static void UnitDataExtensions_GetAttackOptionsAtPosition(GameState gameState, WorldCoordinates position, ref Il2CppSystem.Collections.Generic.List<WorldCoordinates> __result, UnitState? customUnitState = null) {
        if (__result.Count == 0) return;
        UnitState unit = customUnitState ?? gameState.Map.GetTile(position).unit;
        gameState.TryGetPlayer(unit.owner, out PlayerState playerState);
        bool ortho = unit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiaorthogonal"), gameState);
        bool diag = unit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiadiagonal"), gameState);
        bool pawn = unit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiapawnmovement"), gameState);
        bool knight = unit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiaknightmovement"), gameState);
        if (!(ortho || diag || pawn || knight)) return;
        for (int i = __result.Count - 1; i >= 0; i--) {
            if (!(
            (ortho && (unit.coordinates.x == __result[i].x) != (unit.coordinates.y == __result[i].y) && CanGoThereInAStraightLine(unit.coordinates, __result[i], gameState.Map)) ||
            (diag && Math.Abs(unit.coordinates.x - __result[i].x) == Math.Abs(unit.coordinates.y - __result[i].y) && CanGoThereInAStraightLine(unit.coordinates, __result[i], gameState.Map)) ||
            (pawn && playerState.tribe == EnumCache<TribeData.Type>.GetType("chesstopiawhite") && Math.Sign(unit.coordinates.x - __result[i].x) == -1 && Math.Abs(unit.coordinates.y - __result[i].y) == 1) ||
            (pawn && playerState.tribe == EnumCache<TribeData.Type>.GetType("chesstopiablack") && Math.Sign(unit.coordinates.x - __result[i].x) == 1 && Math.Abs(unit.coordinates.y - __result[i].y) == 1) ||
            (knight && ((Math.Abs(unit.coordinates.x - __result[i].x) == 2 && Math.Abs(unit.coordinates.y - __result[i].y) == 1) || (Math.Abs(unit.coordinates.x - __result[i].x) == 1 && Math.Abs(unit.coordinates.y - __result[i].y) == 2)))
            )) {
                __result.RemoveAt(i);
            }
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(BattleHelpers), "GetBattleResults")]
    public static void BattleHelpers_GetBattleResults(ref BattleResults __result, GameState gameState, UnitState attackingUnit, UnitState defendingUnit) {
        if (attackingUnit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiachess"), gameState) && defendingUnit.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiachess"), gameState)) {
            PathFinderSettings pathFinderSettings = PathFinderSettings.CreateForUnit(attackingUnit, gameState);
			pathFinderSettings.shouldAllowOccupiedTiles = true;
			__result.shouldMoveToDefeatedEnemyTile = gameState.Map.GetPath(attackingUnit.coordinates, defendingUnit.coordinates, attackingUnit.GetMovement(gameState), pathFinderSettings) != null;
        }
    }
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Unit), "Attack")]
    public static void Unit_Attack(WorldCoordinates target, Unit __instance, Action? onComplete = null) {
        Tile targetTile = MapRenderer.Current.GetTileInstance(target);
        if (__instance.unitData.HasAbility(EnumCache<UnitAbility.Type>.GetType("chesstopiachess")))
		{
			__instance.AnimateMeleeAttackMovement(targetTile, true, onComplete);
			return;
		}
    }
    
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MapGenerator), "Generate")]
    public static void MapGenerator_Generate_Pre(ref GameState state) {
        if (state.Settings.BaseGameMode != EnumCache<GameMode>.GetType("chesstopia")) return;
        state.Map = new MapData(8, 8);
    }
    
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MapGenerator), "Generate")]
    public static void MapGenerator_Generate_Post(ref GameState state) {
        if (state.Settings.BaseGameMode != EnumCache<GameMode>.GetType("chesstopia")) return;
        MapData map = state.Map;
        for (int i = 0; i < map.Tiles.Count; i++) {
            map.Tiles[i].climate = ((map.Tiles[i].coordinates.X + map.Tiles[i].coordinates.Y) % 2 == 0) ? 3 : 8;
            map.Tiles[i].Skin = SkinType.Default;
            map.Tiles[i].terrain = TerrainData.Type.Field;
            map.Tiles[i].improvement = null;
            map.Tiles[i].resource = null;
            map.Tiles[i].owner = 0;
            map.Tiles[i].rulingCityCoordinates = WorldCoordinates.NULL_COORDINATES;
        }
        for (int j = 0; j < state.PlayerCount; j++) {
            int row = state.PlayerStates[j].tribe == EnumCache<TribeData.Type>.GetType("chesstopiablack") ? 7 : 0;

            state.PlayerStates[j].startTile = new WorldCoordinates(row, 3);
            state.GameLogicData.TryGetData(EnumCache<UnitData.Type>.GetType("chesstopiarook"), out UnitData rook);
            ActionUtils.TrainUnit(state, state.PlayerStates[j], map.GetTile(new(row, 0)), rook);
            ActionUtils.TrainUnit(state, state.PlayerStates[j], map.GetTile(new(row, 7)), rook);
            state.GameLogicData.TryGetData(EnumCache<UnitData.Type>.GetType("chesstopiaknight"), out UnitData knight);
            ActionUtils.TrainUnit(state, state.PlayerStates[j], map.GetTile(new(row, 1)), knight);
            ActionUtils.TrainUnit(state, state.PlayerStates[j], map.GetTile(new(row, 6)), knight);
            state.GameLogicData.TryGetData(EnumCache<UnitData.Type>.GetType("chesstopiabishop"), out UnitData bishop);
            ActionUtils.TrainUnit(state, state.PlayerStates[j], map.GetTile(new(row, 2)), bishop);
            ActionUtils.TrainUnit(state, state.PlayerStates[j], map.GetTile(new(row, 5)), bishop);
            state.GameLogicData.TryGetData(EnumCache<UnitData.Type>.GetType("chesstopiaqueen"), out UnitData queen);
            ActionUtils.TrainUnit(state, state.PlayerStates[j], map.GetTile(new(row, 4)), queen);
            state.GameLogicData.TryGetData(EnumCache<UnitData.Type>.GetType("chesstopiapawn"), out UnitData pawn);
            for (int idk = 0; idk < 8; idk++) {
                ActionUtils.TrainUnit(state, state.PlayerStates[j], map.GetTile(new((row == 7 ? 6 : 1), idk)), pawn);
            }

            for (int k = 0; k < map.Tiles.Count; k++) {
                map.Tiles[k].SetExplored(state.PlayerStates[j].Id, true);
            }
        }
        foreach (TileData tileData in map.Tiles)
        {
            if (tileData.unit != null) {
                tileData.unit.moved = false;
                tileData.unit.attacked = false;
                state.TryGetPlayer(tileData.unit.owner, out PlayerState owner);
                if (owner.tribe == EnumCache<TribeData.Type>.GetType("chesstopiablack")) {
                    tileData.unit.flipped = true;
                }
            }
        }
        MapRenderer.Current.Refresh(false);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameState), "TryGetWinnerDefault")]
    public static void GameState_TryGetWinnerDefault(GameState __instance, out PlayerState winner, ref bool __result)
	{
		Il2CppSystem.Collections.Generic.List<PlayerState> playersSortedByRank = __instance.GetPlayersSortedByRank();
		winner = playersSortedByRank[0];
        if (__instance.Settings.BaseGameMode != EnumCache<GameMode>.GetType("chesstopia")) return;
        for (int j = 0; j < playersSortedByRank.Count; j++) {
            winner = playersSortedByRank[j];
            __result = true;
            Il2CppSystem.Collections.Generic.List<UnitState> list = new(10);
            __instance.Map.GetPlayerUnits(playersSortedByRank[1 - j].Id, list);
            for (int i = 0; i < list.Count; i++)
            {
                UnitState unitState = list[i];
                if (unitState.type == EnumCache<UnitData.Type>.GetType("chesstopiaking")) {
                    __result = false;
                }
            }
            if (__result == true) break;
        }
	}

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerExtensions), "IsAlive", new Type[] { typeof(PlayerState), typeof(GameState), typeof(GameRules.DeathCondition) })]
    public static void PlayerExtensions_IsAlive(this PlayerState player, GameState gameState, ref bool __result)
	{
        if (gameState.Settings.BaseGameMode != EnumCache<GameMode>.GetType("chesstopia")) return;
        __result = false;
        Il2CppSystem.Collections.Generic.List<UnitState> list = new(10);
        gameState.Map.GetPlayerUnits(player.Id, list);
        for (int i = 0; i < list.Count; i++)
        {
            UnitState unitState = list[i];
            if (unitState.type == EnumCache<UnitData.Type>.GetType("chesstopiaking")) {
                __result = true;
            }
        }
	}

    [HarmonyPostfix]
    [HarmonyPatch(typeof(TribeSelectorScreen), "Update")]
    [HarmonyPatch(typeof(TribeSelectorScreen), "OnAnyTribeButtonLongClick")]
    public static void TribeSelectorScreen_Show(TribeSelectorScreen __instance) {
		GameSettings gameSettings = GameManager.PreliminaryGameSettings;
        foreach (TribeData.CategoryEnum categoryEnum in __instance.categoryOrder)
		{
            foreach (TribeData tribeData in __instance.GetGameLogicData().GetTribes(categoryEnum))
            {
                if ((gameSettings.BaseGameMode == EnumCache<GameMode>.GetType("chesstopia") && !(tribeData.type == EnumCache<TribeData.Type>.GetType("chesstopiawhite") || tribeData.type == EnumCache<TribeData.Type>.GetType("chesstopiablack")))
                || gameSettings.BaseGameMode != EnumCache<GameMode>.GetType("chesstopia") && (tribeData.type == EnumCache<TribeData.Type>.GetType("chesstopiawhite") || tribeData.type == EnumCache<TribeData.Type>.GetType("chesstopiablack")))
                gameSettings.DisableTribe(tribeData.type);
            }
		}
        __instance.RefreshItems();
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(SelectTribePopup), "SetData")]
    public static void SelectTribePopup_SetData(SelectTribePopup __instance, TribeData tribeData) {
        GameSettings gameSettings = GameManager.PreliminaryGameSettings;
		if (GameManager.GameState != null && GameManager.GameState.Settings != null)
		{
			gameSettings = GameManager.GameState.Settings;
		}
        __instance.disableButton.gameObject.SetActive(
            !((gameSettings.BaseGameMode != EnumCache<GameMode>.GetType("chesstopia") && (tribeData.type == EnumCache<TribeData.Type>.GetType("chesstopiawhite") || tribeData.type == EnumCache<TribeData.Type>.GetType("chesstopiablack")))
            || gameSettings.BaseGameMode == EnumCache<GameMode>.GetType("chesstopia"))
        );
    }


    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameSetupScreen), "CreateGameModeList")]
    public static void GameSetupScreen_CreateGameModeList(ref UIHorizontalList __result, GameSetupScreen __instance) {
        if (GameManager.PreliminaryGameSettings.GameType != GameType.PassAndPlay) return;
        UnityEngine.Object.Destroy(__result.gameObject);
        string[] array = new string[]
		{
			Localization.Get(GameModeUtils.GetTitle(GameMode.Glory), new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>(0)),
			Localization.Get(GameModeUtils.GetTitle(GameMode.Might), new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>(0)),
			Localization.Get(GameModeUtils.GetTitle(EnumCache<GameMode>.GetType("chesstopia")), new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>(0))
		};
		__result = __instance.CreateHorizontalList("gamesettings.mode", array, new Action<int>(__instance.OnGameModeChanged), __instance.GetGameModeIndexFromSettings(), null, -1, null);
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameSetupScreen), "OnGameModeChanged")]
    public static void GameSetupScreen_OnGameModeChanged(int index, GameSetupScreen __instance)
	{
        if (GameManager.PreliminaryGameSettings.GameType != GameType.PassAndPlay) return;
		GameManager.PreliminaryGameSettings.BaseGameMode = ((index == 0) ? GameMode.Glory : (index == 1) ? GameMode.Might : EnumCache<GameMode>.GetType("chesstopia"));
		GameManager.PreliminaryGameSettings.SaveToDisk();
		__instance.RefreshInfo();
	}
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameSetupScreen), "RefreshValuesFromSettings")]
    public static void GameSetupScreen_RefreshValuesFromSettings(GameSetupScreen __instance)
	{
		if (__instance.gameModeList != null) {
			__instance.gameModeList = __instance.CreateGameModeList();
            if (__instance.GetGameModeIndexFromSettings() > 1)
                __instance.gameModeList.SelectItem(1, false);
            else
                __instance.gameModeList.SelectItem(__instance.GetGameModeIndexFromSettings(), false);
		}
	}
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameSetupScreen), "GetGameModeIndexFromSettings")]
    public static void GameSetupScreen_GetGameModeIndexFromSettings(ref int __result)
	{
		if (GameManager.PreliminaryGameSettings.BaseGameMode == EnumCache<GameMode>.GetType("chesstopia")) {
			__result = 2;
		}
	}

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameModeUtils), "GetTitle")]
    public static void GameModeUtils_GetTitle(GameMode gameMode, ref string __result)
	{
		if (gameMode == EnumCache<GameMode>.GetType("chesstopia"))
            __result = "gamemode.chesstopia";
	}
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameModeUtils), "GetDescription")]
	public static void GameModeUtils_GetDescription(GameMode gameMode, ref string __result)
	{
		if (gameMode == EnumCache<GameMode>.GetType("chesstopia"))
            __result = "gamemode.chesstopia.description";
	}
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameModeUtils), "GetWinMessage")]
	public static void GameModeUtils_GetWinMessage(GameMode gameMode, ref string __result)
	{
		if (gameMode == EnumCache<GameMode>.GetType("chesstopia")) {
			if (GameStateUtils.SecondLastPlayerResigned(GameManager.GameState)) {
				__result = Localization.Get("gamemode.might.win.no.opponents", new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>(0));
			} else {
                __result = Localization.Get("gamemode.chesstopia.win", new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>(0));
            }
        }
	}

    public static bool CanGoThereInAStraightLine(WorldCoordinates from, WorldCoordinates to, MapData map) {
        WorldCoordinates dir = GridDirections.ToCoordinates(WorldCoordinates.GetDirection(from, to));
        for (WorldCoordinates i = from + dir; i != to; i += dir) {
            if (map.GetTile(i).unit != null) {
                return false;
            }
        }
        return true;
    }
}
