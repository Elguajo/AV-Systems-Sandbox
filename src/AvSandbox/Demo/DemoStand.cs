namespace AvSandbox.Demo;
public record DemoPort(string Id, string Name, string Family);
public record DemoDevice(string Id, string Name, string Profile, double X, double Y, DemoPort[] Ports);
public record DemoCable(string Id, string Family, string From, string To);
public record Selection(string Id);
// Synthetic fixture from docs/ux/phase-01/hdmi-control-walkthrough.md; no runtime signal state.
public sealed class DemoStand
{
    public DemoDevice[] Devices { get; } = [
        new("src-01", "Источник", "HDMI · учебный источник", 24, 44, [new("src-01:hdmi-out", "HDMI OUT", "HDMI")]),
        new("da-01", "Распределитель", "HDMI · 1 × 2", 290, 44, [new("da-01:hdmi-in", "HDMI IN", "HDMI"), new("da-01:hdmi-out-1", "HDMI OUT 1", "HDMI"), new("da-01:hdmi-out-2", "HDMI OUT 2", "HDMI")]),
        new("display-a", "Дисплей A", "Дисплей · два HDMI-входа", 562, 44, [new("display-a:hdmi-in-1", "HDMI 1 IN", "HDMI"), new("display-a:hdmi-in-2", "HDMI 2 IN", "HDMI"), new("display-a:rs232", "RS-232", "Control")]),
        new("controller-01", "Контроллер", "Control · учебный профиль", 290, 354, [new("controller-01:com-1", "COM 1", "Control")]),
        new("display-b", "Дисплей B", "Дисплей · HDMI-вход", 562, 354, [new("display-b:hdmi-in-1", "HDMI 1 IN", "HDMI")])];
    public DemoCable[] Cables { get; } = [new("C01", "HDMI", "src-01:hdmi-out", "da-01:hdmi-in"), new("C02", "HDMI", "da-01:hdmi-out-1", "display-a:hdmi-in-1"), new("C03", "HDMI", "da-01:hdmi-out-2", "display-b:hdmi-in-1"), new("C04", "Control RS-232", "controller-01:com-1", "display-a:rs232")];
    public DemoDevice DeviceFor(string id) => Devices.Single(d => d.Id == id || d.Ports.Any(p => p.Id == id));
    public DemoCable? CableFor(string portId) => Cables.SingleOrDefault(c => c.From == portId || c.To == portId);
    public string PortLabel(string id) { var d = DeviceFor(id); return $"{d.Name} / {d.Ports.Single(p => p.Id == id).Name}"; }
    public bool Contains(string id) => Devices.Any(d => d.Id == id || d.Ports.Any(p => p.Id == id)) || Cables.Any(c => c.Id == id);
}
