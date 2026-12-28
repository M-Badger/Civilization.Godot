using Godot;

using System;
using System.Linq;

// Civilization Smulation Engine
using Civilization.Core;
using Civilization.Core.World;
using Civilization.Core.Generation;
using Civilization.Presentation;
using Civilization.Core.Units;
using Civilization.Core.Cities;

// Godot UI
using Civilization.Presentation.UI;

public partial class Main : Node2D
{	// Map
	private const int MapWidth = 80;
	private const int MapHeight = 50;
	private WorldMap _world = null!;
	public WorldMap World => _world;

	// UI
	private UnitRenderer _unitRenderer = null!;
	private CityRenderer _cityRenderer = null!;
	private Unit? _selectedUnit;
	private Button _endTurnButton = null!;
	private Label _turnLabel = null!;
	private Label _unitNameLabel = null!;
	private Label _positionLabel = null!;
	private Label _movementLabel = null!;
	private Button _foundCityButton = null!;
	private ConfirmationDialog _foundCityDialog = null!;
	private LineEdit _cityNameEdit = null!;
	private CityProductionPanel _cityProductionPanel = null!;
	private TileSelection _tileSelection = null!;

	//Game
	private GameState _game = null!;
	private City? _selectedCity;
	
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		// Create the world.
		IWorldGenerator generator = new NoiseWorldGenerator();

		int seed = (int)GD.Randi();

		_world = generator.Generate(
			MapWidth,
			MapHeight,
			seed
		);

		_game = new GameState(_world);
		
		PlaceStartingSettler();
		
		TileMapLayer terrain = GetNode<TileMapLayer>("Terrain");
		
		// Render terrain.
		TerrainRenderer renderer = new(terrain);
		renderer.Render(_world);

		// Render units.
		_unitRenderer = GetNode<UnitRenderer>("Units");
		_unitRenderer.Render(_game);

		// Render cities.
		_cityRenderer = GetNode<CityRenderer>("Cities");
		_cityRenderer.Render(_game);

		// Give the selection system access to the world.
		_tileSelection = GetNode<TileSelection>("TileSelection");
		_tileSelection.SetWorld(_world);
		_tileSelection.TileLeftClicked += OnTileLeftClicked;
		_tileSelection.TileRightClicked += OnTileRightClicked;

		// Update the camera after terrain generation.
		GetNode<CameraController>("Camera2D").CallDeferred("RefreshMapBounds");

		// Connect UI elements.
		_endTurnButton = GetNode<Button>("GameUI/TurnPanel/VBoxContainer/EndTurnButton");

		_turnLabel = GetNode<Label>("GameUI/TurnPanel/VBoxContainer/TurnLabel");
		_endTurnButton.Pressed += OnEndTurnPressed;
		UpdateTurnDisplay();

		_unitNameLabel = GetNode<Label>("GameUI/UnitInfoPanel/VBoxContainer/UnitNameLabel");
		_positionLabel = GetNode<Label>("GameUI/UnitInfoPanel/VBoxContainer/PositionLabel");
		_movementLabel = GetNode<Label>("GameUI/UnitInfoPanel/VBoxContainer/MovementLabel");
		_foundCityButton = GetNode<Button>("GameUI/UnitInfoPanel/VBoxContainer/FoundCityButton");
		_foundCityDialog = GetNode<ConfirmationDialog>("FoundCityDialog");
		_cityNameEdit = GetNode<LineEdit>("FoundCityDialog/CityNameEdit");
		_cityProductionPanel = GetNode<CityProductionPanel>("GameUI/CityProductionPanel");

		_cityProductionPanel.Clear();

		// Connect UI events.
		_foundCityButton.Pressed += OnFoundCityPressed;
		_foundCityDialog.Confirmed += OnFoundCityConfirmed;

		// Initially no unit is selected.
		UpdateFoundCityButton();
		UpdateUnitInfo();

		// Activate the first unit that can move.
		ActivateNextMovableUnit();

		GD.Print($"Generated world with seed: {seed}");
	}

	private void PlaceStartingSettler()
	{
		int centreX = _world.Width / 2;
		int centreY = _world.Height / 2;

		int bestX = -1;
		int bestY = -1;
		int bestDistance = int.MaxValue;

		for (int y = 0; y < _world.Height; y++)
		{
			for (int x = 0; x < _world.Width; x++)
			{
				if (_world.GetTile(x, y).Terrain !=
					TerrainType.Grassland)
				{
					continue;
				}

				int distance =
					Math.Abs(x - centreX) +
					Math.Abs(y - centreY);

				if (distance < bestDistance)
				{
					bestDistance = distance;
					bestX = x;
					bestY = y;
				}
			}
		}

		if (bestX < 0)
		{
			GD.PushWarning(
				"No Grassland tile available for starting Settler."
			);

			return;
		}

		StoragePosition storage = new(bestX, bestY);

		MapPosition position =
			MapCoordinates.FromStorage(storage);

		Unit settler = _game.PlaceUnit(
			UnitType.Settler,
			position
		);

		StoragePosition storagePosition =
			MapCoordinates.ToStoragePosition(settler.Position);

		GD.Print(
			$"Created Settler #{settler.Id} " +
			$"at ({storagePosition.Column}, {storagePosition.Row})"
		);
	}

	private void OnTileLeftClicked(Vector2I coordinates)
	{
		StoragePosition storage = new(
			coordinates.X,
			coordinates.Y
		);

		if (!_game.World.IsValidCoordinate(storage))
			return;

		MapPosition position =
			MapCoordinates.FromStorage(storage);

		City? clickedCity = _game.Cities.FirstOrDefault(
			city => city.Position == position
		);

		Unit? clickedUnit = _game.Units.FirstOrDefault(
			unit => unit.Position == position
		);

		// Handle tiles containing both a city and a unit.
		if (clickedCity is not null && clickedUnit is not null)
		{
			if (_selectedCity?.Id == clickedCity.Id)
			{
				DeselectCity();
				SelectUnit(clickedUnit);
			}
			else if (_selectedUnit?.Id == clickedUnit.Id)
			{
				DeselectUnit();
				SelectCity(clickedCity);
			}
			else
			{
				DeselectUnit();
				SelectCity(clickedCity);
			}

			return;
		}

		// City without a unit.
		if (clickedCity is not null)
		{
			DeselectUnit();

			if (_selectedCity?.Id == clickedCity.Id)
			{
				DeselectCity();
			}
			else
			{
				SelectCity(clickedCity);
			}

			return;
		}

		// Unit without a city.
		if (clickedUnit is not null)
		{
			DeselectCity();

			if (_selectedUnit?.Id == clickedUnit.Id)
			{
				DeselectUnit();
			}
			else
			{
				SelectUnit(clickedUnit);
			}

			return;
		}

		// Empty tile.
		// Preserve the active unit while inspecting the terrain.
		DeselectCity();
	}

	private void SelectUnit(Unit unit)
	{
		_selectedUnit = unit;
		_unitRenderer.SetActiveUnit(
			unit.MovementPointsRemaining > 0
				? unit.Id
				: null
		);
		// Display the terrain beneath the selected unit.
		_tileSelection.InspectTile(
			MapCoordinates.ToStoragePosition(unit.Position)
		);
		UpdateUnitInfo();

		StoragePosition storage =
    		MapCoordinates.ToStoragePosition(unit.Position);

		GD.Print(
			$"Selected {unit.Type} #{unit.Id} " +
			$"at ({storage.Column}, {storage.Row}). " +
			$"Movement: {unit.MovementPointsRemaining}"
		);
	}

	private void DeselectUnit()
	{
		if (_selectedUnit is not null)
		{
			GD.Print(
				$"Deselected {_selectedUnit.Type} " +
				$"#{_selectedUnit.Id}"
			);
		}

		_selectedUnit = null;

		// Always clear the active-unit visual.
		_unitRenderer.SetActiveUnit(null);

		UpdateUnitInfo();
	}
	private void OnTileRightClicked(Vector2I coordinates)
	{
		if (_selectedUnit is null)
			return;

		StoragePosition storage = new(
			coordinates.X,
			coordinates.Y
		);

		if (!_game.World.IsValidCoordinate(storage))
			return;

		MapPosition destination =
			MapCoordinates.FromStorage(storage);

		bool moved = _game.TryMoveUnit(
			_selectedUnit.Id,
			destination
		);

		if (!moved)
		{
			GD.Print(
				$"Cannot move {_selectedUnit.Type} " +
				$"#{_selectedUnit.Id} to " +
				$"({coordinates.X}, {coordinates.Y})"
			);

			return;
		}

		_unitRenderer.Render(_game);

		Unit movedUnit = _selectedUnit;

		if (movedUnit.MovementPointsRemaining == 0)
		{
			ActivateNextMovableUnit(movedUnit.Id);
		}
		else
		{
			_tileSelection.InspectTile(
				MapCoordinates.ToStoragePosition(movedUnit.Position)
			);

			UpdateUnitInfo();
			UpdateEndTurnHighlight();
		}

		GD.Print(
			$"Moved {movedUnit.Type} " +
			$"#{movedUnit.Id} to " +
			$"({coordinates.X}, {coordinates.Y}). " +
			$"Movement remaining: " +
			$"{movedUnit.MovementPointsRemaining}"
		);
	}

	private void OnEndTurnPressed()
	{
		_game.EndTurn();

		_unitRenderer.Render(_game);

		UpdateTurnDisplay();
		UpdateCityProductionPanel();

		// Start the new turn with the first available unit.
		ActivateNextMovableUnit();

		GD.Print(
			$"Turn {_game.TurnNumber} started."
		);

		if (_selectedUnit is not null)
		{
			GD.Print(
				$"{_selectedUnit.Type} " +
				$"#{_selectedUnit.Id}: " +
				$"{_selectedUnit.MovementPointsRemaining} " +
				"movement points remaining."
			);
		}
	}

	private void UpdateTurnDisplay()
	{
		_turnLabel.Text = $"Turn {_game.TurnNumber}";
	}

	private void UpdateUnitInfo()
	{
		if (_selectedUnit is null)
		{
			_unitNameLabel.Text = "No unit selected";
			_positionLabel.Text = "";
			_movementLabel.Text = "";

			UpdateFoundCityButton();

			return;
		}

		Unit unit = _selectedUnit;

		UnitDefinition definition =
			UnitDefinitions.Get(unit.Type);

		_unitNameLabel.Text =
			$"{unit.Type} #{unit.Id}";

		StoragePosition storage =
			MapCoordinates.ToStoragePosition(unit.Position);

		_positionLabel.Text =
			$"Position: ({storage.Column}, {storage.Row})";

		_movementLabel.Text =
			$"Movement: {unit.MovementPointsRemaining} / " +
			$"{definition.MovementPoints}";

		UpdateFoundCityButton();
	}

	private void UpdateFoundCityButton()
	{
		_foundCityButton.Disabled =
			_selectedUnit is null ||
			_selectedUnit.Type != UnitType.Settler;
	}

	private void OnFoundCityPressed()
	{
		if (_selectedUnit is null ||
			_selectedUnit.Type != UnitType.Settler)
		{
			return;
		}

		// Suggest a default name.
		_cityNameEdit.Text = "Rome";

		_foundCityDialog.PopupCentered();

		_cityNameEdit.GrabFocus();
		_cityNameEdit.SelectAll();
	}

	private void OnFoundCityConfirmed()
	{
		if (_selectedUnit is null)
			return;

		string cityName = _cityNameEdit.Text.Trim();

		if (string.IsNullOrWhiteSpace(cityName))
		{
			GD.Print("City name cannot be empty.");
			return;
		}

		int settlerId = _selectedUnit.Id;

		bool founded = _game.TryFoundCity(
			settlerId,
			cityName
		);

		if (!founded)
		{
			GD.Print(
				$"Cannot found city '{cityName}' " +
				$"with Settler #{settlerId}."
			);

			GD.PushWarning(
				$"Cannot found city '{cityName}' at this location."
			);

			return;
		}

		GD.Print(
			$"Founded city '{cityName}' " +
			$"using Settler #{settlerId}."
		);

		// The founding Settler has been removed from GameState.
		_selectedUnit = null;

		// Stop flashing the consumed Settler.
		_unitRenderer.SetActiveUnit(null);

		// Refresh units and cities.
		_unitRenderer.Render(_game);
		_cityRenderer.Render(_game);

		// Activate the next unit with movement available.
		ActivateNextMovableUnit();
	}

	private void SelectCity(City city)
	{
		_selectedCity = city;
		_cityProductionPanel.DisplayCity(city);

		StoragePosition storage =
			MapCoordinates.ToStoragePosition(city.Position);

		GD.Print(
			$"Selected city '{city.Name}' " +
			$"at ({storage.Column}, {storage.Row})."
		);
	}

	private void DeselectCity()
	{
		_selectedCity = null;
		_cityProductionPanel.Clear();
	}

	private void UpdateCityProductionPanel()
	{
		if (_selectedCity is null)
		{
			_cityProductionPanel.Clear();
			return;
		}

		_cityProductionPanel.DisplayCity(_selectedCity);
	}

	private Unit? FindNextMovableUnit(int? afterUnitId = null)
	{
		var units = _game.Units;

		if (units.Count == 0)
			return null;

		int startIndex = -1;

		if (afterUnitId.HasValue)
		{
			for (int i = 0; i < units.Count; i++)
			{
				if (units[i].Id == afterUnitId.Value)
				{
					startIndex = i;
					break;
				}
			}
		}

		// Search from the following unit, wrapping around if necessary.
		for (int offset = 1; offset <= units.Count; offset++)
		{
			int index = (startIndex + offset) % units.Count;

			Unit candidate = units[index];

			if (candidate.MovementPointsRemaining > 0)
				return candidate;
		}

		return null;
	}

	private void ActivateNextMovableUnit(int? afterUnitId = null)
	{
		Unit? nextUnit = FindNextMovableUnit(afterUnitId);

		if (nextUnit is null)
		{
			DeselectUnit();

			GD.Print("No units have movement points remaining.");
		}
		else
		{
			DeselectCity();
			SelectUnit(nextUnit);
		}

		UpdateEndTurnHighlight();
	}

	private void UpdateEndTurnHighlight()
	{
		bool allUnitsFinished = !_game.Units.Any(
			unit => unit.MovementPointsRemaining > 0
		);

		if (allUnitsFinished)
		{
			_endTurnButton.AddThemeColorOverride(
				"font_color",
				new Color(1.0f, 0.75f, 0.2f)
			);

			_endTurnButton.Text = "End Turn ✓";
		}
		else
		{
			_endTurnButton.RemoveThemeColorOverride(
				"font_color"
			);

			_endTurnButton.Text = "End Turn";
		}
	}
}