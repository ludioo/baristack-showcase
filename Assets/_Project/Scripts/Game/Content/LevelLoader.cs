using System;
using Baristack.Core.Levels;
using UnityEngine;

namespace Baristack.Game.Content
{
    /// <summary>Parses level JSON TextAssets into Core <see cref="LevelDefinition"/>.</summary>
    public static class LevelLoader
    {
        /// <summary>Loads from a TextAsset JSON body.</summary>
        public static LevelDefinition Load(TextAsset textAsset)
        {
            if (textAsset == null)
            {
                throw new ArgumentNullException(nameof(textAsset));
            }

            return LoadFromJson(textAsset.text);
        }

        /// <summary>Loads from a raw JSON string (JsonUtility).</summary>
        public static LevelDefinition LoadFromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                throw new ArgumentException("JSON empty.", nameof(json));
            }

            var dto = JsonUtility.FromJson<LevelFileDto>(json);
            if (dto == null)
            {
                throw new InvalidOperationException("Failed to parse level JSON.");
            }

            return ToDefinition(dto);
        }

        /// <summary>Maps a DTO to Core definition.</summary>
        public static LevelDefinition ToDefinition(LevelFileDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            if (dto.schemaVersion != 1)
            {
                throw new InvalidOperationException("Unsupported level schema version: " + dto.schemaVersion);
            }

            var cups = dto.cups ?? Array.Empty<CupDto>();
            var byteCups = new byte[cups.Length][];
            for (var i = 0; i < cups.Length; i++)
            {
                var layers = cups[i] != null && cups[i].layers != null
                    ? cups[i].layers
                    : Array.Empty<string>();
                var bytes = new byte[layers.Length];
                for (var L = 0; L < layers.Length; L++)
                {
                    var id = DrinkIds.FromString(layers[L]);
                    if (id == DrinkIds.Empty)
                    {
                        throw new InvalidOperationException(
                            "Unknown drink id '" + layers[L] + "' in cup " + i + ".");
                    }

                    bytes[L] = id;
                }

                byteCups[i] = bytes;
            }

            return new LevelDefinition
            {
                Id = dto.id,
                Index = dto.index,
                Capacity = dto.capacity,
                Cups = byteCups,
                Par = dto.par,
                ParIsOptimal = dto.parIsOptimal,
                Difficulty = dto.difficulty ?? string.Empty,
                Source = dto.source ?? string.Empty,
                Seed = dto.seed,
                Tutorial = dto.tutorial ?? string.Empty,
            };
        }
    }
}
