using ClosedXML.Excel;
using InventoryApp.Dtos;

namespace InventoryApp.Services
{
    public static class PeriodExportService
    {
        private static readonly XLColor HeaderColor = XLColor.FromHtml("#E8E3F8");
        private static readonly string[] Statuses = { "active", "decommissioned", "lost", "stolen", "other" };

        public static byte[] Build(PeriodResultDto result)
        {
            using var workbook = new XLWorkbook();
            var items = result.Items;
            var own = items.Where(i => i.Category != "otherZone").ToList();

            AddSummary(workbook, result);

            AddTable(workbook, "Összes eszköz",
                new[] { "Leltárszám", "Eszközazonosító", "Megnevezés", "Típus", "Állapot", "Felelős", "Saját körzet", "Elvárt (db)", "Beolvasott (db)", "Eltérés (db)", "Helyiségek", "Kategória" },
                items.Select(i => new object?[] { i.InventoryNumber, i.SourceId, i.Name, i.Type, StatusText(i.Status), i.ResponsiblePerson, i.HomeZone, i.Expected, i.Scanned, i.Difference, RoomsText(i), CategoryText(i.Category) }),
                totals: new[] { 7, 8, 9 });

            AddTable(workbook, "Leltározott eszközök",
                new[] { "Leltárszám", "Eszközazonosító", "Megnevezés", "Típus", "Elvárt (db)", "Beolvasott (db)", "Eltérés (db)", "Helyiségek", "Kategória" },
                own.Where(i => i.Scanned > 0 && (i.Category is "found" or "surplus" or "missing"))
                    .Select(i => new object?[] { i.InventoryNumber, i.SourceId, i.Name, i.Type, i.Expected, i.Scanned, i.Difference, RoomsText(i), CategoryText(i.Category) }),
                totals: new[] { 4, 5, 6 });

            AddTable(workbook, "Hiányzó eszközök",
                new[] { "Leltárszám", "Eszközazonosító", "Megnevezés", "Típus", "Felelős", "Elvárt (db)", "Beolvasott (db)", "Hiány (db)" },
                own.Where(i => i.Category is "missing" or "notScanned")
                    .Select(i => new object?[] { i.InventoryNumber, i.SourceId, i.Name, i.Type, i.ResponsiblePerson, i.Expected, i.Scanned, i.Expected - i.Scanned }),
                totals: new[] { 5, 6, 7 });

            AddTable(workbook, "Többletek",
                new[] { "Leltárszám", "Eszközazonosító", "Megnevezés", "Típus", "Állapot", "Elvárt (db)", "Beolvasott (db)", "Többlet (db)", "Helyiségek" },
                own.Where(i => i.Category == "surplus")
                    .Select(i => new object?[] { i.InventoryNumber, i.SourceId, i.Name, i.Type, StatusText(i.Status), i.Expected, i.Scanned, i.Difference, RoomsText(i) }),
                totals: new[] { 5, 6, 7 });

            AddTable(workbook, "Másik körzetből",
                new[] { "Leltárszám", "Eszközazonosító", "Megnevezés", "Típus", "Saját körzet", "Beolvasott (db)", "Helyiségek" },
                items.Where(i => i.Category == "otherZone")
                    .Select(i => new object?[] { i.InventoryNumber, i.SourceId, i.Name, i.Type, i.HomeZone, i.Scanned, RoomsText(i) }),
                totals: new[] { 5 });

            AddTable(workbook, "Mennyiségi eltérések",
                new[] { "Leltárszám", "Eszközazonosító", "Megnevezés", "Típus", "Elvárt (db)", "Beolvasott (db)", "Különbség (db)", "Kategória" },
                own.Where(i => i.Category is "missing" or "surplus")
                    .Select(i => new object?[] { i.InventoryNumber, i.SourceId, i.Name, i.Type, i.Expected, i.Scanned, i.Difference, CategoryText(i.Category) }),
                totals: new[] { 4, 5, 6 });

            AddTable(workbook, "Helyiségenként",
                new[] { "Helyiség", "Leltárszám", "Megnevezés", "Típus", "Mennyiség (db)" },
                items.SelectMany(i => i.Rooms.Select(r => new { Item = i, r.Room, r.Quantity }))
                    .OrderBy(x => x.Room).ThenBy(x => x.Item.Name)
                    .Select(x => new object?[] { x.Room, x.Item.InventoryNumber, x.Item.Name, x.Item.Type, x.Quantity }),
                totals: new[] { 4 });

            AddTable(workbook, "Felelős személyenként",
                new[] { "Felelős", "Leltárszám", "Megnevezés", "Típus", "Állapot", "Elvárt (db)", "Beolvasott (db)", "Kategória" },
                own.Where(i => !string.IsNullOrWhiteSpace(i.ResponsiblePerson))
                    .OrderBy(i => i.ResponsiblePerson).ThenBy(i => i.Name)
                    .Select(i => new object?[] { i.ResponsiblePerson, i.InventoryNumber, i.Name, i.Type, StatusText(i.Status), i.Expected, i.Scanned, CategoryText(i.Category) }),
                totals: new[] { 5, 6 });

            AddTable(workbook, "Eszközállapotok",
                new[] { "Állapot", "Leltárszám", "Eszközazonosító", "Megnevezés", "Típus", "Felelős", "Kategória" },
                own.OrderBy(i => Array.IndexOf(Statuses, i.Status)).ThenBy(i => i.Name)
                    .Select(i => new object?[] { StatusText(i.Status), i.InventoryNumber, i.SourceId, i.Name, i.Type, i.ResponsiblePerson, CategoryText(i.Category) }),
                totals: Array.Empty<int>());

            AddTable(workbook, "Eszköztípusonként",
                new[] { "Típus", "Eszközök (db)", "Elvárt (db)", "Beolvasott (db)", "Eltérés (db)" },
                items.GroupBy(i => i.Type ?? "Nincs típus")
                    .OrderBy(g => g.Key)
                    .Select(g => new object?[] { g.Key, g.Count(), g.Sum(i => i.Expected), g.Sum(i => i.Scanned), g.Sum(i => i.Scanned) - g.Sum(i => i.Expected) }),
                totals: new[] { 1, 2, 3, 4 });

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void AddSummary(XLWorkbook workbook, PeriodResultDto result)
        {
            var ws = workbook.Worksheets.Add("Összesítő");
            var p = result.Period;
            var s = result.Summary;

            var info = new (string Label, object? Value)[]
            {
                ("Körzet", string.IsNullOrWhiteSpace(p.ZoneName) || p.ZoneName == p.ZoneCode ? p.ZoneCode : $"{p.ZoneCode} – {p.ZoneName}"),
                ("Leltári időszak", $"#{p.Id}"),
                ("Kezdete (helyi idő)", p.StartDate.ToLocalTime()),
                ("Vége (helyi idő)", p.EndDate?.ToLocalTime()),
                ("Státusz", p.Status == "open" ? "Nyitott" : "Lezárt"),
                ("Export ideje (helyi idő)", DateTime.Now)
            };

            ws.Cell(1, 1).Value = "Leltári eredmény a forrásadathoz képest";
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;

            var row = 3;
            foreach (var (label, value) in info)
            {
                ws.Cell(row, 1).Value = label;
                ws.Cell(row, 1).Style.Font.Bold = true;
                SetValue(ws.Cell(row, 2), value);
                row++;
            }

            row++;
            ws.Cell(row, 1).Value = "Kategória";
            ws.Cell(row, 2).Value = "Eszközök (db)";
            StyleHeader(ws.Range(row, 1, row, 2));
            var categories = new (string Key, int Count)[]
            {
                ("notScanned", s.NotScanned), ("missing", s.Missing), ("surplus", s.Surplus),
                ("otherZone", s.OtherZone), ("found", s.Found), ("inactive", s.Inactive)
            };
            foreach (var (key, count) in categories)
            {
                row++;
                ws.Cell(row, 1).Value = CategoryText(key);
                ws.Cell(row, 2).Value = count;
            }
            row++;
            ws.Cell(row, 1).Value = "Összesen";
            ws.Cell(row, 2).Value = s.Total;
            ws.Range(row, 1, row, 2).Style.Font.Bold = true;

            row += 2;
            ws.Cell(row, 1).Value = "Összes elvárt mennyiség (db)";
            ws.Cell(row, 2).Value = s.ExpectedQuantity;
            ws.Cell(row + 1, 1).Value = "Összes beolvasott mennyiség (db)";
            ws.Cell(row + 1, 2).Value = s.ScannedQuantity;
            ws.Range(row, 1, row + 1, 1).Style.Font.Bold = true;

            row += 3;
            ws.Cell(row, 1).Value = "Állapot (saját körzet)";
            ws.Cell(row, 2).Value = "Eszközök (db)";
            StyleHeader(ws.Range(row, 1, row, 2));
            var own = result.Items.Where(i => i.Category != "otherZone").ToList();
            foreach (var status in Statuses)
            {
                row++;
                ws.Cell(row, 1).Value = StatusText(status);
                ws.Cell(row, 2).Value = own.Count(i => i.Status == status);
            }

            ws.Column(2).Style.NumberFormat.Format = "0";
            ws.Range(5, 2, 6, 2).Style.NumberFormat.Format = "yyyy.mm.dd hh:mm";
            ws.Cell(8, 2).Style.NumberFormat.Format = "yyyy.mm.dd hh:mm";
            ws.Column(2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            ws.Columns().AdjustToContents();
        }

        private static void AddTable(XLWorkbook workbook, string name, string[] headers,
            IEnumerable<object?[]> rows, int[] totals)
        {
            var ws = workbook.Worksheets.Add(name);
            for (var c = 0; c < headers.Length; c++)
                ws.Cell(1, c + 1).Value = headers[c];
            StyleHeader(ws.Range(1, 1, 1, headers.Length));

            var r = 1;
            foreach (var values in rows)
            {
                r++;
                for (var c = 0; c < values.Length; c++)
                    SetValue(ws.Cell(r, c + 1), values[c]);
            }

            ws.Range(1, 1, Math.Max(r, 2), headers.Length).SetAutoFilter();
            ws.SheetView.FreezeRows(1);

            foreach (var c in totals)
            {
                var format = headers[c].StartsWith("Eltérés") || headers[c].StartsWith("Különbség") ? "+0;-0;0" : "0";
                ws.Column(c + 1).Style.NumberFormat.Format = format;
            }

            if (r > 1 && totals.Length > 0)
            {
                var totalRow = r + 2;
                ws.Cell(totalRow, 1).Value = "Összesen";
                foreach (var c in totals)
                    ws.Cell(totalRow, c + 1).FormulaA1 = $"SUBTOTAL(109,{ws.Cell(2, c + 1).Address}:{ws.Cell(r, c + 1).Address})";
                ws.Range(totalRow, 1, totalRow, headers.Length).Style.Font.Bold = true;
                ws.Range(totalRow, 1, totalRow, headers.Length).Style.Border.TopBorder = XLBorderStyleValues.Thin;
            }

            ws.Columns().AdjustToContents();
            foreach (var column in ws.ColumnsUsed())
                if (column.Width > 60) column.Width = 60;
        }

        private static void StyleHeader(IXLRange range)
        {
            range.Style.Font.Bold = true;
            range.Style.Fill.BackgroundColor = HeaderColor;
            range.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        }

        private static void SetValue(IXLCell cell, object? value)
        {
            switch (value)
            {
                case null:
                    cell.Value = Blank.Value;
                    break;
                case int i:
                    cell.Value = i;
                    break;
                case DateTime d:
                    cell.Value = d;
                    break;
                default:
                    cell.Value = value.ToString();
                    break;
            }
        }

        private static string RoomsText(PeriodResultItemDto item) =>
            string.Join(", ", item.Rooms.Select(r => $"{r.Room} ({r.Quantity})"));

        private static string CategoryText(string category) => category switch
        {
            "found" => "Megvan",
            "missing" => "Hiányos",
            "notScanned" => "Nincs beolvasva",
            "surplus" => "Többlet",
            "otherZone" => "Másik körzetből",
            "inactive" => "Nem aktív",
            _ => category
        };

        private static string StatusText(string status) => status switch
        {
            "active" => "Aktív",
            "decommissioned" => "Kivonva",
            "lost" => "Elveszett",
            "stolen" => "Ellopva",
            "other" => "Egyéb",
            _ => status
        };
    }
}
