using Godot;
using Civilization.Core;
using Civilization.Core.Units;

namespace Civilization.Presentation;

public partial class UnitRenderer : Node2D
{
	private TileMapLayer _terrain = null!;

	private Texture2D _settlerTexture = null!;

	public override void _Ready()
	{
		_terrain = GetNode<TileMapLayer>("../Terrain");
		_settlerTexture = GD.Load<Texture2D>("res://Assets/Units/Settler.png");
	}

	public void Render(GameState game)
	{
		// Remove previously rendered units.
		foreach (Node child in GetChildren())
		{
			RemoveChild(child);
			child.QueueFree();
		}

		foreach (Unit unit in game.Units)
		{
			CreateUnitVisual(unit);
		}
	}

	private void CreateUnitVisual(Unit unit)
	{
		Vector2I mapPosition = new(unit.X, unit.Y);

		// Convert map coordinates to the terrain layer's
		// local coordinate system.
		Vector2 terrainPosition =
			_terrain.MapToLocal(mapPosition);

		// Convert into the Units node's coordinate system.
		Vector2 worldPosition =
			_terrain.ToGlobal(terrainPosition);

		Vector2 localPosition =
			ToLocal(worldPosition);

		Node2D unitVisual = new()
		{
			Name = $"Unit_{unit.Id}",
			Position = localPosition
		};

		Sprite2D sprite = new()
		{
			Texture = _settlerTexture,

			Centered = true,

			// Position the character's feet near the tile centre.
			Position = new Vector2(0, -18),

			TextureFilter =
				CanvasItem.TextureFilterEnum.Nearest
		};

		unitVisual.AddChild(sprite);
		AddChild(unitVisual);
	}
}
