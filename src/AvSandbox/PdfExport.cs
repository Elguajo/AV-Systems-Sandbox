using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Skia.Helpers;
using AvSandbox.Demo;
using SkiaSharp;

namespace AvSandbox;

public sealed partial class MainWindow
{
    private MenuItem exportPdfItem = null!;
    private bool exportingPdf;
    private const double PageWidth = 1190.55, PageHeight = 841.89; // A3 landscape, PDF points.

    private static TextBlock PrintText(string text, double size = 14) => new()
    {
        Text = text, FontFamily = new FontFamily("Segoe UI"), FontSize = size,
        Foreground = Brush("Text"), TextWrapping = TextWrapping.Wrap
    };
    private static Border PrintLabel(string text, double height) => new()
    {
        Height = height, Padding = new Thickness(4, 0),
        Child = new TextBlock { Text = text, FontFamily = new FontFamily("Segoe UI"), FontSize = 14,
            Foreground = Brush("Text"), VerticalAlignment = VerticalAlignment.Center }
    };
    private static void Place(Canvas page, Control control, double x, double y)
    {
        Canvas.SetLeft(control, x); Canvas.SetTop(control, y); page.Children.Add(control);
    }
    private Canvas PrintPage(string heading, string subtitle)
    {
        var page = new Canvas { Width = PageWidth, Height = PageHeight, Background = Brush("Canvas") };
        Place(page, PrintText(heading, 26), 36, 28);
        Place(page, PrintText(subtitle, 12), 36, 68);
        var legend = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24 };
        // HDMI and RS-232 always; network families only when the stand uses them.
        foreach (var family in CableStyles.Keys.Where(f => f is "HDMI" or "Control RS-232" || Stand.Cables.Any(c => c.Family == f)))
        {
            var entry = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            entry.Children.Add(CableSample(family)); entry.Children.Add(PrintText(CableStyle(family).Legend, 12));
            legend.Children.Add(entry);
        }
        Place(page, legend, 36, 94); return page;
    }
    private Canvas CreatePrintDiagram()
    {
        var bounds = SceneBounds();
        var diagram = new Canvas { Width = canvas.Width, Height = canvas.Height, RenderTransform = new TranslateTransform(-bounds.X, -bounds.Y) };
        foreach (var cable in Stand.Cables)
        {
            var line = new Polyline { Points = CablePoints(cable), Stroke = CableBrush(cable.Family), StrokeThickness = 2, StrokeDashArray = CableDash(cable.Family) };
            if (line.StrokeDashArray != null) diagram.Children.Add(new Polyline { Points = line.Points, Stroke = Brush("Canvas"), StrokeThickness = 6 });
            diagram.Children.Add(line);
            var label = new Border { Background = Brush("Canvas"), Padding = new Thickness(4), Child = PrintText(cable.Id + " · " + cable.Family, 12) };
            var position = CableLabelPosition(cable); Place(diagram, label, position.X, position.Y);
        }
        foreach (var device in Stand.Devices)
        {
            diagram.Children.Add(BuildDeviceCard(device, printing: true));
            if (equipmentImagesToggle.IsChecked == true) diagram.Children.Add(BuildEquipmentImage(device, printing: true));
        }
        foreach (var port in Stand.Devices.SelectMany(d => d.Ports))
        {
            var anchor = Anchor(port.Id);
            Place(diagram, new Ellipse { Width = 6, Height = 6, Stroke = Brush("Secondary"), StrokeThickness = 1,
                Fill = Stand.CableFor(port.Id) == null ? Brush("Surface") : Brush("Text") }, anchor.X - 3, anchor.Y - 3);
        }
        // Devices moved above or left of the origin stay on the page.
        var page = new Canvas { Width = bounds.Width, Height = bounds.Height }; page.Children.Add(diagram);
        return page;
    }
    private List<Canvas> CreatePdfPages()
    {
        var pages = new List<Canvas>();
        var imageMode = equipmentImagesToggle.IsChecked == true ? "изображения включены" : "без изображений";
        var diagramPage = PrintPage("Схема подключения AV-системы", $"Учебный стенд · устройства: {Stand.Devices.Length} · соединения: {Stand.Cables.Length} · {imageMode} · все типы кабелей");
        var diagram = CreatePrintDiagram();
        var scale = Math.Min((PageWidth - 72) / diagram.Width, (PageHeight - 176) / diagram.Height);
        diagram.RenderTransformOrigin = new RelativePoint(0, 0, RelativeUnit.Absolute);
        diagram.RenderTransform = new ScaleTransform(scale, scale);
        Place(diagramPage, diagram, (PageWidth - diagram.Width * scale) / 2, 132);
        pages.Add(diagramPage);
        Canvas SchedulePage()
        {
            var page = PrintPage("Таблица соединений", "Каждый кабель указан с типом и точными портами обоих устройств. Длина кабелей не задана.");
            foreach (var (title, x) in new[] { ("Кабель", 36d), ("Тип", 116d), ("От устройства / выход", 306d), ("К устройству / вход", 730d) })
                Place(page, PrintText(title, 13), x, 140);
            pages.Add(page); return page;
        }
        var schedule = SchedulePage(); double y = 170;
        foreach (var cable in Stand.Cables)
        {
            var from = Stand.DeviceFor(cable.From); var to = Stand.DeviceFor(cable.To);
            var cells = new[] { PrintText(cable.Id, 14), PrintText(cable.Family, 14),
                PrintText($"{from.Name} [{from.Id}]\n{Stand.Port(cable.From).Name}\n{cable.From}", 13),
                PrintText($"{to.Name} [{to.Id}]\n{Stand.Port(cable.To).Name}\n{cable.To}", 13) };
            double[] widths = [64, 174, 398, 424]; double[] columns = [36, 116, 306, 730];
            for (var i = 0; i < cells.Length; i++) { cells[i].Width = widths[i]; cells[i].Measure(new Size(widths[i], double.PositiveInfinity)); }
            var height = Math.Max(64, cells.Max(c => c.DesiredSize.Height) + 24);
            if (y + height > PageHeight - 64) { schedule = SchedulePage(); y = 170; }
            Place(schedule, new Border { Width = PageWidth - 72, Height = 1, Background = Brush("Divider") }, 36, y);
            for (var i = 0; i < cells.Length; i++) Place(schedule, cells[i], columns[i], y + 12);
            y += height;
        }
        if (Stand.Cables.Length == 0) Place(schedule, PrintText("Соединений нет. На схеме показаны свободные порты."), 36, y + 12);
        for (var i = 0; i < pages.Count; i++)
        {
            Place(pages[i], PrintText("Учебные иллюстрации · модели производителей не заданы · симуляция не выполнена", 10), 36, PageHeight - 30);
            Place(pages[i], PrintText($"AV Systems Sandbox · {i + 1} / {pages.Count}", 10), PageWidth - 220, PageHeight - 30);
        }
        return pages;
    }
    public async Task ExportPdfAsync(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        var pages = CreatePdfPages(); // Detached snapshot: filters, selection and camera never enter the print model.
        using var document = SKDocument.CreatePdf(output, new SKDocumentPdfMetadata { Title = "AV Systems Sandbox - Wiring diagram", Creator = "AV Systems Sandbox" })
            ?? throw new IOException("Не удалось создать PDF-документ.");
        foreach (var page in pages)
        {
            page.Measure(new Size(PageWidth, PageHeight)); page.Arrange(new Rect(0, 0, PageWidth, PageHeight));
            var target = document.BeginPage((float)PageWidth, (float)PageHeight);
            await DrawingContextHelper.RenderAsync(target, page);
            document.EndPage();
        }
        document.Close();
    }
    private async Task PickPdfFileAsync()
    {
        if (exportingPdf) return;
        exportingPdf = true; exportPdfItem.IsEnabled = false;
        try
        {
            using var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Экспорт схемы подключения в PDF", SuggestedFileName = "AV-wiring-diagram.pdf", DefaultExtension = "pdf",
                ShowOverwritePrompt = true, FileTypeChoices = [new FilePickerFileType("PDF-документ") { Patterns = ["*.pdf"] }]
            });
            if (file == null) return;
            using var pdf = new MemoryStream(); await ExportPdfAsync(pdf); pdf.Position = 0;
            await using var destination = await file.OpenWriteAsync();
            if (destination.CanSeek) destination.SetLength(0);
            await pdf.CopyToAsync(destination);
            SetWiringStatus("PDF сохранён: схема, легенда и таблица всех соединений.");
        }
        catch (OperationCanceledException) { }
        catch (Exception error)
        {
            var body = new StackPanel { Margin = new Thickness(24), Spacing = 16 };
            body.Children.Add(PrintText("Не удалось экспортировать PDF.\n" + error.Message));
            var dialog = new Window { Title = "Экспорт PDF", Width = 520, Height = 240, Content = body, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            body.Children.Add(Action("Закрыть", dialog.Close)); await dialog.ShowDialog(this);
        }
        finally { exportingPdf = false; exportPdfItem.IsEnabled = true; }
    }
}
