using SafeDezone;
using Xunit;

public class CellRuleTests
{
    // Verdier fra Game.Zones.CellFlags (1.7.0f1)
    private const ushort Visible = 0x08;
    private const ushort Occupied = CellRule.OccupiedFlag;
    private const ushort Selected = CellRule.SelectedFlag;
    private const ushort Overridden = 0x10;
    private const ushort Residential = 3;
    private const ushort None = CellRule.NoZone;

    [Fact]
    public void Occupied_cell_being_dezoned_is_protected()
        => Assert.True(CellRule.ShouldProtect(Visible | Selected, None, Visible | Occupied, Residential));

    [Fact]
    public void Empty_cell_being_dezoned_is_not_protected()
        => Assert.False(CellRule.ShouldProtect(Visible | Selected, None, Visible, Residential));

    [Fact]
    public void Unselected_cell_is_never_touched()
        // ZoneToolSystem.SetZoneTypeJob setter None på ALLE celler, også ikke-valgte.
        => Assert.False(CellRule.ShouldProtect(Visible, None, Visible | Occupied, Residential));

    [Fact]
    public void Zoning_an_occupied_cell_is_allowed()
        => Assert.False(CellRule.ShouldProtect(Visible | Selected, Residential, Visible | Occupied, 5));

    [Fact]
    public void Already_unzoned_occupied_cell_is_left_alone()
        => Assert.False(CellRule.ShouldProtect(Visible | Selected, None, Visible | Occupied, None));

    [Fact]
    public void Overridden_occupied_cell_is_protected()
        // Signatur-/spesialbygg med OverrideZone: cellen er både Occupied og Overridden.
        => Assert.True(CellRule.ShouldProtect(Visible | Selected | Overridden, None, Visible | Occupied | Overridden, Residential));

    [Fact]
    public void Occupied_flag_is_read_from_original_not_from_preview()
        // Temp-cellens flagg kan være utdatert. Originalen avgjør.
        => Assert.False(CellRule.ShouldProtect(Visible | Selected | Occupied, None, Visible, Residential));

    [Fact]
    public void Protected_state_only_clears_selected()
    {
        ushort state = Visible | Selected | Overridden | Occupied;
        Assert.Equal((ushort)(Visible | Overridden | Occupied), CellRule.ProtectedState(state));
    }

    [Fact]
    public void Flag_constants_match_game_1_7()
    {
        Assert.Equal(0x20, CellRule.OccupiedFlag);
        Assert.Equal(0x40, CellRule.SelectedFlag);
        Assert.Equal(0, CellRule.NoZone);
    }
}
