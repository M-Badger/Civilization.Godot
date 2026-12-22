using Godot;
using Civilization.Core.World;

namespace Civilization.Presentation;

public sealed class TerrainRenderer
{
	private readonly TileMapLayer _tileMap;

	private const int AtlasSourceId = 0;

	public TerrainRenderer(TileMapLayer tileMap)
	{
		_tileMap = tileMap;
	}

	public void Render(WorldMap world)
	{
		_tileMap.Clear();

		for (int y = 0; y < world.Height; y++)
		{
			for (int x = 0; x < world.Width; x++)
			{
				MapTile tile = world.GetTile(x, y);

				Vector2I atlasCoords =
					GetAtlasCoordinates(tile.Terrain);

				_tileMap.SetCell(
					new Vector2I(x, y),
					AtlasSourceId,
					atlasCoords
				);
			}
		}
	}

	private static Vector2I GetAtlasCoordinates(
		TerrainType terrain)
	{
		return terrain switch
		{
			TerrainType.Ocean =>
				new Vector2I(0, 0),

			TerrainType.Grassland =>
				new Vector2I(1, 0),

			TerrainType.Plains =>
				new Vector2I(2, 0),

			TerrainType.Forest =>
				new Vector2I(3, 0),

			TerrainType.Mountains =>
				new Vector2I(4, 0),

			_ => throw new System.ArgumentOutOfRangeException(
				nameof(terrain)
			)
		};
	}
}
