namespace AvSandbox.Demo;
public enum PortDirection { Input, Output }
public record DemoPort(string Id, string Name, string Family, PortDirection Direction = PortDirection.Input);
public record DemoPortPair(string From, string To);
public enum EquipmentKind { Laptop, Splitter, Display, Controller }
public record DemoDevice(string Id, string Name, string Profile, double X, double Y, DemoPort[] Ports, EquipmentKind Equipment);
public record DemoCable(string Id, string Family, string From, string To);
public record Selection(string Id);
// Synthetic fixture from docs/ux/phase-01/hdmi-control-walkthrough.md; no runtime signal state.
public sealed class DemoStand
{
    public DemoDevice[] Devices { get; } = [
        new("src-01", "Ноутбук", "Источник видео · HDMI", 24, 44, [new("src-01:hdmi-out", "HDMI OUT", "HDMI", PortDirection.Output)], EquipmentKind.Laptop),
        new("da-01", "HDMI-распределитель", "Один вход → два выхода", 290, 44, [new("da-01:hdmi-in", "HDMI IN", "HDMI"), new("da-01:hdmi-out-1", "HDMI OUT 1", "HDMI", PortDirection.Output), new("da-01:hdmi-out-2", "HDMI OUT 2", "HDMI", PortDirection.Output)], EquipmentKind.Splitter),
        new("display-a", "Дисплей A", "Дисплей · два HDMI-входа", 562, 44, [new("display-a:hdmi-in-1", "HDMI 1 IN", "HDMI"), new("display-a:hdmi-in-2", "HDMI 2 IN", "HDMI"), new("display-a:rs232", "RS-232", "Control")], EquipmentKind.Display),
        new("controller-01", "AV-контроллер", "Управление · RS-232", 290, 422, [new("controller-01:com-1", "COM 1", "Control", PortDirection.Output)], EquipmentKind.Controller),
        new("display-b", "Дисплей B", "Дисплей · HDMI-вход", 562, 422, [new("display-b:hdmi-in-1", "HDMI 1 IN", "HDMI")], EquipmentKind.Display)];
    private readonly List<DemoCable> cables = [new("C01", "HDMI", "src-01:hdmi-out", "da-01:hdmi-in"), new("C02", "HDMI", "da-01:hdmi-out-1", "display-a:hdmi-in-1"), new("C03", "HDMI", "da-01:hdmi-out-2", "display-b:hdmi-in-1"), new("C04", "Control RS-232", "controller-01:com-1", "display-a:rs232")];
    public DemoCable[] Cables => cables.ToArray();
    private readonly Stack<DemoCable[]> undo = new(), redo = new();
    private int nextCableId = 5;
    public bool CanUndo => undo.Count > 0;
    public bool CanRedo => redo.Count > 0;
    public event Action? Changed;
    public DemoPort Port(string id) => Devices.SelectMany(d => d.Ports).Single(p => p.Id == id);
    public string? ConnectionError(string first, string second, string? replacing = null)
    {
        var ports = Devices.SelectMany(d => d.Ports).ToArray();
        var a = ports.SingleOrDefault(p => p.Id == first); var b = ports.SingleOrDefault(p => p.Id == second);
        if (a == null || b == null) return "Выберите два порта учебного стенда.";
        if (replacing != null && !cables.Any(c => c.Id == replacing)) return "Исходное соединение уже отсутствует.";
        if (DeviceFor(first).Id == DeviceFor(second).Id) return "Порты одного устройства соединять нельзя.";
        if (a.Direction == b.Direction) return "Нужны выход и вход, а не два одинаковых направления.";
        if (a.Family != b.Family) return "Несовместимые типы: " + a.Family + " и " + b.Family + ".";
        if (cables.Any(c => c.Id != replacing && (c.From == first || c.To == first || c.From == second || c.To == second))) return "Порт занят другим кабелем. Сначала освободите его.";
        return null;
    }
    public bool TryConnect(string first, string second, string? replacing, out DemoCable? cable, out string? error)
    {
        cable = null; error = ConnectionError(first, second, replacing);
        if (error != null) return false;
        var from = Port(first).Direction == PortDirection.Output ? first : second;
        var to = from == first ? second : first;
        var old = cables.SingleOrDefault(c => c.Id == replacing);
        if (old?.From == from && old.To == to) { cable = old; return true; }
        SaveUndo();
        cable = new DemoCable(old?.Id ?? $"C{nextCableId++:00}", Port(from).Family == "HDMI" ? "HDMI" : "Control RS-232", from, to);
        if (old != null) cables[cables.IndexOf(old)] = cable; else cables.Add(cable);
        Changed?.Invoke(); return true;
    }
    public DemoPortPair? FindAutomaticConnection(string firstDevice, string secondDevice)
    {
        var a = Devices.SingleOrDefault(d => d.Id == firstDevice); var b = Devices.SingleOrDefault(d => d.Id == secondDevice);
        if (a == null || b == null || a == b) return null;
        foreach (var first in a.Ports)
            foreach (var second in b.Ports)
                if (ConnectionError(first.Id, second.Id) == null)
                    return first.Direction == PortDirection.Output ? new(first.Id, second.Id) : new(second.Id, first.Id);
        return null;
    }
    public bool Disconnect(string id)
    {
        var cable = cables.SingleOrDefault(c => c.Id == id);
        if (cable == null) return false;
        SaveUndo(); cables.Remove(cable); Changed?.Invoke(); return true;
    }
    public bool Undo() => Restore(undo, redo);
    public bool Redo() => Restore(redo, undo);
    private void SaveUndo() { undo.Push(Cables); redo.Clear(); }
    private bool Restore(Stack<DemoCable[]> source, Stack<DemoCable[]> destination)
    {
        if (source.Count == 0) return false;
        destination.Push(Cables); cables.Clear(); cables.AddRange(source.Pop()); Changed?.Invoke(); return true;
    }
    public DemoDevice DeviceFor(string id) => Devices.Single(d => d.Id == id || d.Ports.Any(p => p.Id == id));
    public DemoCable? CableFor(string portId) => Cables.SingleOrDefault(c => c.From == portId || c.To == portId);
    public string PortLabel(string id) { var d = DeviceFor(id); return $"{d.Name} / {d.Ports.Single(p => p.Id == id).Name}"; }
    public bool Contains(string id) => Devices.Any(d => d.Id == id || d.Ports.Any(p => p.Id == id)) || Cables.Any(c => c.Id == id);
}
