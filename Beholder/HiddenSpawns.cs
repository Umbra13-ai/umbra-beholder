using System;
using System.Collections.Generic;
using System.Linq;
using Boardgame;
using Boardgame.Board;
using Boardgame.BoardEntities;
using Boardgame.Data;
using Boardgame.SerializableEvents;
using DataKeys;
using UnityEngine;

namespace Beholder;

/// <summary>
/// Monsters that wait unseen. When a floor starts, hidden spots are picked in spawn zones the party has not found;
/// nothing is on the board there. When the host's fog shows a spot, the monster is spawned there with the game's own
/// "piece spawned" event, so it appears for every player as the fog lifts. Guests' games treat some borrowed models
/// as scouting pieces that clear fog around themselves; a monster that is not on the board yet clears nothing.
/// Host only.
/// </summary>
internal sealed class HiddenSpawns
{
    private sealed class Spot
    {
        public IntPoint2D Tile;
        public int SentNetworkId = -1;
        public float SentAt;
        public bool Done;
    }

    private readonly BoardPieceId pieceId;
    private readonly string name;
    private readonly Action<string> log;
    private readonly List<Spot> spots = new();
    private int pendingCount = -1;
    private object? spotsMap;

    public HiddenSpawns(BoardPieceId pieceId, string name, Action<string> log)
    {
        this.pieceId = pieceId;
        this.name = name;
        this.log = log;
    }

    /// <summary>Asks for this many hidden spots on the floor that is starting (from the monster deck being built).</summary>
    public void Request(int count)
    {
        pendingCount = count;
        spots.Clear();
    }

    /// <summary>The map the spots belong to: set when a level is played, so another floor's spots are never used.</summary>
    private static object? CurrentMap;

    /// <summary>Run a couple of times a second by the host while a level is being played.</summary>
    public void Tick(GameContext context)
    {
        CurrentMap = context.boardModel?.tileSet;
        if (spots.Count > 0 && !ReferenceEquals(spotsMap, CurrentMap))
        {
            spots.Clear();
        }

        if (pendingCount >= 0)
        {
            Place(context);
        }

        foreach (var spot in spots)
        {
            if (spot.Done)
            {
                continue;
            }

            if (spot.SentNetworkId >= 0)
            {
                if (context.pieceAndTurnController.TryGetPiece(spot.SentNetworkId, out var piece) && piece != null)
                {
                    spot.Done = true;
                    log($"{name} #{spot.SentNetworkId} appeared at {piece.gridPos.min} as the party found its spot {spot.Tile}.");
                    continue;
                }

                if (Time.unscaledTime - spot.SentAt < 3f)
                {
                    continue;
                }

                log($"{name}: the spawn at {spot.Tile} did not happen (network ID {spot.SentNetworkId}); trying again.");
                spot.SentNetworkId = -1;
            }

            if (context.boardModel == null || !context.boardModel.IsVisibleInFogOfWar(spot.Tile))
            {
                continue;
            }

            var state = TransientBoardState.CreateTransientBoardState(context.boardModel, context.pieceAndTurnController);
            var settings = new PieceSpawnSettings(pieceId, Team.Two)
                .FindFreeSpawnTile(new TileRect(spot.Tile), context.gameDataAPI, ref state, context.boardModel, 2);
            if (!settings.IsValid())
            {
                continue;
            }

            spot.SentNetworkId = context.networkController.AllocateNetworkID();
            spot.SentAt = Time.unscaledTime;
            settings.SetNetworkId(spot.SentNetworkId)
                .SetHasBloodhound(PieceSpawnSettings.BloodHoundStatus.EnableAndWakeUp);
            context.serializableEventQueue.SendEventRequest(SerializableEvent.CreatePieceSpawned(settings));
        }
    }

    private void Place(GameContext context)
    {
        var zones = context.aiDirector2?.SpawnZones;
        if (zones == null || zones.Length == 0 || context.boardModel == null)
        {
            return;
        }

        var count = pendingCount;
        pendingCount = -1;
        spots.Clear();
        spotsMap = context.boardModel.tileSet;
        if (count <= 0)
        {
            return;
        }

        // Zones the party has not found, in random order; one monster per zone while there are enough of them.
        var hidden = zones.Where(zone => zone != null && !zone.Discovered && !context.boardModel.IsVisibleInFogOfWar(Center(zone.TileRect)))
            .OrderBy(_ => UnityEngine.Random.value).ToList();
        if (hidden.Count == 0)
        {
            log($"{name}: no unexplored spawn zone on this floor, so none waits here.");
            return;
        }

        for (var i = 0; i < count; i++)
        {
            var rect = hidden[i % hidden.Count].TileRect;
            var tile = new IntPoint2D(UnityEngine.Random.Range(rect.min.x, rect.max.x + 1), UnityEngine.Random.Range(rect.min.y, rect.max.y + 1));
            spots.Add(new Spot { Tile = tile });
        }

        log($"{name}: {spots.Count} waiting unseen at {string.Join(", ", spots.Select(s => s.Tile.ToString()))}; each appears when the party sees its spot.");
    }

    private static IntPoint2D Center(TileRect rect) => new((rect.min.x + rect.max.x) / 2, (rect.min.y + rect.max.y) / 2);
}
