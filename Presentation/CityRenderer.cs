using Godot;
using Civilization.Core;
using Civilization.Core.Cities;
using Civilization.Core.World;

namespace Civilization.Presentation;

public partial class CityRenderer : Node2D
{
	private TileMapLayer _terrain = null!;

	public override void _Ready()
	{
		_terrain = GetNode<TileMapLayer>("../Terrain");
	}

	public void Render(GameState game)
	{
		// Remove existing city visuals.
		foreach (Node child in GetChildren())
		{
			RemoveChild(child);
			child.QueueFree();
		}

		// Create a visual representation of each city.
		foreach (City city in game.Cities)
		{
			CreateCityVisual(city);
		}
	}

	private void CreateCityVisual(City city)
	{
		StoragePosition storage =
			MapCoordinates.ToStoragePosition(city.Position);

		Vector2I mapPosition = new(
			storage.Column,
			storage.Row
		);

		// Convert map coordinates into terrain-local coordinates.
		Vector2 terrainPosition =
			_terrain.MapToLocal(mapPosition);

		// Convert into world coordinates.
		Vector2 worldPosition =
			_terrain.ToGlobal(terrainPosition);

		// Convert into the Cities node's coordinate system.
		Vector2 localPosition =
			ToLocal(worldPosition);

		Node2D cityVisual = new()
		{
			Name = $"City_{city.Id}",
			Position = localPosition
		};

		AddChild(cityVisual);

		// Temporary city marker.
		ColorRect marker = new()
		{
			Color = Colors.DarkRed,
			Position = new Vector2(-10, -20),
			Size = new Vector2(20, 20),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};

		cityVisual.AddChild(marker);

		// Display the city name.
		Label nameLabel = new()
		{
			Text = city.Name,
			Position = new Vector2(-40, 2),
			Size = new Vector2(80, 20),

			HorizontalAlignment =
				HorizontalAlignment.Center,

			MouseFilter =
				Control.MouseFilterEnum.Ignore
		};

		nameLabel.AddThemeColorOverride(
			"font_color",
			Colors.White
		);

		nameLabel.AddThemeColorOverride(
			"font_shadow_color",
			Colors.Black
		);

		nameLabel.AddThemeConstantOverride(
			"shadow_offset_x",
			1
		);

		nameLabel.AddThemeConstantOverride(
			"shadow_offset_y",
			1
		);

		cityVisual.AddChild(nameLabel);
	}
}
