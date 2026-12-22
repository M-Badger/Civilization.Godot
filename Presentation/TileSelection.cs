using Godot;
using Civilization.Core.World;

namespace Civilization.Presentation;

public partial class TileSelection : Node2D
{
	private TileMapLayer _terrain = null!;
	private Label _tileInfo = null!;
	private WorldMap? _world;

	private Vector2I? _selectedTile = null;

	[Signal]
	public delegate void TileLeftClickedEventHandler(
    	Vector2I coordinates
	);

	[Signal]
	public delegate void TileRightClickedEventHandler(
    	Vector2I coordinates
    );

	public override void _Ready()
	{
		_terrain = GetNode<TileMapLayer>("../Terrain");
		_tileInfo = GetNode<Label>("../GameUI/TileInfo");

		// Ensure the selection outline appears above the terrain.
		ZIndex = 10;
	}

	public void SetWorld(WorldMap world)
	{
		_world = world;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton mouseButton)
		{
			if(!mouseButton.Pressed)
				return;

			if (mouseButton.ButtonIndex == MouseButton.Left &&
				mouseButton.Pressed)
			{
				SelectTile();
			}
			else if (mouseButton.ButtonIndex == MouseButton.Right)
			{
				IssueTileCommand();
			}
		}
	}

	private void SelectTile()
	{
		if (_world == null)
			return;

		Vector2 mouseWorld = GetGlobalMousePosition();

		Vector2 mouseLocal = _terrain.ToLocal(mouseWorld);

		Vector2I tileCoords = _terrain.LocalToMap(mouseLocal);

		if (!_world.TryGetTile(
			tileCoords.X,
			tileCoords.Y,
			out MapTile? tile))
		{
			_selectedTile = null;

			_tileInfo.Text = "No tile selected";

			QueueRedraw();

			return;
		}

		// Update the selection state.
		_selectedTile = tileCoords;

		// Update the terrain information.
		_tileInfo.Text =
			$"Tile: ({tile!.X}, {tile.Y})\n" +
			$"Terrain: {tile.Terrain}";

		// Refresh the selection outline.
		QueueRedraw();

		// Notify Main only AFTER selection is complete.
		EmitSignal(
			SignalName.TileLeftClicked,
			tileCoords
		);
	}

	private void IssueTileCommand()
	{
		if (_world is null)
			return;

		Vector2 mouseWorld = GetGlobalMousePosition();

		Vector2 mouseLocal = _terrain.ToLocal(mouseWorld);

		Vector2I tileCoords = _terrain.LocalToMap(mouseLocal);

		if (!_world.IsValidCoordinate(
			tileCoords.X,
			tileCoords.Y))
		{
			return;
		}

		EmitSignal(
			SignalName.TileRightClicked,
			tileCoords
		);
	}

	public override void _Draw()
	{
		if (_selectedTile == null)
			return;

		// Find the selected tile's centre in Terrain-local space.
		Vector2 terrainCentre =
			_terrain.MapToLocal(_selectedTile.Value);

		// Convert to this node's local coordinates.
		Vector2 centre = ToLocal(
			_terrain.ToGlobal(terrainCentre)
		);

		Vector2 tileSize = _terrain.TileSet.TileSize;

		float halfWidth = tileSize.X / 2f;
		float halfHeight = tileSize.Y / 2f;

		// Four corners of our isometric diamond.
		Vector2[] points =
		{
			centre + new Vector2(0, -halfHeight),
			centre + new Vector2(halfWidth, 0),
			centre + new Vector2(0, halfHeight),
			centre + new Vector2(-halfWidth, 0),
			centre + new Vector2(0, -halfHeight)
		};

		DrawPolyline(
			points,
			Colors.Yellow,
			2.0f,
			true
		);
	}
}
