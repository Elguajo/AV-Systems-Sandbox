namespace AvSandbox.Demo;

/// <summary>Ready-made stands for the File → examples menu. Topology only: no streams, routing or signal state.</summary>
public static class ExampleScenes
{
    /// <summary>
    /// Extron NAV WindoWall: four PCs through NAV E 121 encoders and a rack switch, a 10G fiber uplink to the wall switch,
    /// eight NAV SD 101 decoders driving a 4 × 2 video wall over HDMI with RS-232 display control, plus IPCP Pro, NAVigator and a TLP Pro panel.
    /// Logical left-to-right signal-flow layout; the second wall row sits in its own column pair, offset so its network runs pass between the first row's cards.
    /// </summary>
    public static (DemoDevice[] Devices, DemoCable[] Cables) NavWindoWall()
    {
        DeviceTemplate T(EquipmentKind kind, string prefix) => DemoStand.Catalog.Single(t => t.Equipment == kind && t.IdPrefix == prefix);
        var pc = T(EquipmentKind.Computer, "pc"); var encoder = T(EquipmentKind.Encoder, "enc"); var decoder = T(EquipmentKind.Decoder, "dec");
        var tile = T(EquipmentKind.VideoWallTile, "tile"); var network = T(EquipmentKind.NetworkSwitch, "sw");
        var devices = new List<DemoDevice>();
        var cables = new List<DemoCable>();
        void Cable(string family, string from, string to) => cables.Add(new DemoCable($"C{cables.Count + 1:00}", family, from, to));

        // Rack: sources, encoders, rack switch; control and management hang off the rack switch.
        for (var i = 1; i <= 4; i++)
        {
            var y = (i - 1) * 300;
            devices.Add(DemoStand.Create(pc, $"pc-{i:00}", $"ПК {i}", 0, y));
            devices.Add(DemoStand.Create(encoder, $"enc-{i:00}", $"Энкодер {i}", 340, y));
        }
        devices.Add(DemoStand.Create(network, "sw-01", "Коммутатор стойки", 740, 250));
        devices.Add(DemoStand.Create(T(EquipmentKind.TouchPanel, "tlp"), "tlp-01", "TLP Pro 725T", 740, 980));
        devices.Add(DemoStand.Create(network, "sw-02", "Коммутатор стены", 1140, 0));
        devices.Add(DemoStand.Create(T(EquipmentKind.Controller, "ipcp"), "ipcp-01", "IPCP Pro 255Q xi", 1140, 740));
        devices.Add(DemoStand.Create(T(EquipmentKind.SystemManager, "navigator"), "navigator-01", "NAVigator", 1140, 1040));
        // Wall: decoder + tile pairs. Row 2 is offset by 40 so its NAV LAN run (card top + 246) passes the 272–300 gap of row 1.
        for (var i = 1; i <= 8; i++)
        {
            var bank = (i - 1) / 4; var row = (i - 1) % 4;
            var x = 1540 + bank * 760; var y = row * 300 + bank * 40;
            devices.Add(DemoStand.Create(decoder, $"dec-{i:00}", $"Декодер {i}", x, y));
            devices.Add(DemoStand.Create(tile, $"tile-{i:00}", $"Тайл {i}", x + 360, y));
        }

        for (var i = 1; i <= 4; i++) Cable("HDMI", $"pc-{i:00}:hdmi-out", $"enc-{i:00}:hdmi-in");
        for (var i = 1; i <= 4; i++) Cable("Ethernet", $"enc-{i:00}:nav-lan", $"sw-01:port-{i}");
        Cable("Ethernet", "ipcp-01:lan", "sw-01:port-5");
        Cable("Ethernet", "navigator-01:lan", "sw-01:port-6");
        Cable("Ethernet", "navigator-01:av-lan", "sw-01:port-7");
        Cable("Fiber 10G", "sw-01:sfp-1", "sw-02:sfp-1");
        Cable("Ethernet", "tlp-01:lan", "sw-02:port-9");
        for (var i = 1; i <= 8; i++) Cable("Ethernet", $"dec-{i:00}:nav-lan", $"sw-02:port-{i}");
        for (var i = 1; i <= 8; i++) Cable("HDMI", $"dec-{i:00}:hdmi-out", $"tile-{i:00}:hdmi-in");
        for (var i = 1; i <= 8; i++) Cable("Control RS-232", $"dec-{i:00}:rs232", $"tile-{i:00}:rs232");
        return (devices.ToArray(), cables.ToArray());
    }
}
