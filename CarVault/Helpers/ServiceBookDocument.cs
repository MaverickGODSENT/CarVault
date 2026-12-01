using System;
using System.Collections.Generic;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using CarVault.Models;

namespace CarVault.Helpers
{
    public class ServiceBookDocument : IDocument
    {
        private readonly Vehicle _vehicle;
        private readonly List<ServiceLog> _logs;

        public ServiceBookDocument(Vehicle vehicle, List<ServiceLog> logs)
        {
            _vehicle = vehicle;
            _logs = logs;
        }

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Margin(15);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header().Element(ComposeHeader);
                page.Content().Element(ComposeContent);
                page.Footer().Element(ComposeFooter);
            });
        }

        #region Хедер: Данни за автомобила (Паспорт)
        private void ComposeHeader(IContainer container)
        {
            container.BorderBottom(2).BorderColor(Colors.Blue.Medium).PaddingBottom(10).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("ОФИЦИАЛНА СЕРВИЗНА КНИЖКА").FontSize(16).Bold().FontColor(Colors.Blue.Medium);
                    col.Item().PaddingTop(4).Text($"{_vehicle.Make} {_vehicle.Model} ({_vehicle.Year} г.)").FontSize(14).Bold();
                    col.Item().Text($"Регистрационен номер: {_vehicle.LicensePlate}").FontSize(10).FontColor(Colors.Grey.Darken2);
                });

                row.ConstantItem(220).Border(1).BorderColor(Colors.Grey.Medium).Background(Colors.Grey.Lighten3).Padding(8).Column(col =>
                {
                    col.Item().Text("ТЕХНИЧЕСКИ ПАСПОРТ").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                    col.Item().PaddingTop(2).Text($"VIN рама: {(string.IsNullOrWhiteSpace(_vehicle.Vin) ? "---" : _vehicle.Vin)}").FontSize(8.5f).Bold();
                    col.Item().Text($"Двигател / Модификация: {_vehicle.Engine}").FontSize(8.5f);
                    col.Item().Text($"Текущ пробег: {_vehicle.CurrentMileage:N0} км").FontSize(9).Bold().FontColor(Colors.Blue.Darken2);
                });
            });
        }
        #endregion

        #region Основно съдържание: Таблица с ремонтите
        private void ComposeContent(IContainer container)
        {
            container.PaddingTop(15).Column(col =>
            {
                col.Item().Element(c => c.PaddingBottom(5).Text("ХРОНОЛОГИЯ НА ОБСЛУЖВАНЕ И РЕМОНТИ:").FontSize(10).Bold());

                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(65);   // Дата
                        columns.ConstantColumn(65);   // Пробег
                        columns.RelativeColumn(1.8f); // Заглавие / Дейност
                        columns.RelativeColumn(1.1f); // Сервиз
                        columns.RelativeColumn(2.2f); // Вложени части
                        columns.ConstantColumn(65);   // Цена
                    });

                    table.Header(header =>
                    {
                        void Style(IContainer c, string t) => c.Border(1).BorderColor(Colors.Grey.Medium)
                                                               .Background(Colors.Blue.Lighten4).Padding(4)
                                                               .AlignCenter().Text(t).Bold().FontSize(8);

                        Style(header.Cell(), "Дата");
                        Style(header.Cell(), "Пробег");
                        Style(header.Cell(), "Име на ремонт / Дейност");
                        Style(header.Cell(), "Сервиз / Гараж");
                        Style(header.Cell(), "Сменени части и труд");
                        Style(header.Cell(), "Стойност");
                    });

                    if (_logs.Count == 0)
                    {
                        table.Cell().ColumnSpan(6).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(10).AlignCenter()
                             .Text("Няма въведени сервизни записи за този автомобил.").Italic().FontColor(Colors.Grey.Darken1);
                        return;
                    }

                    foreach (var log in _logs)
                    {
                        void CellStyle(IContainer c, string t, string align = "left", bool bold = false)
                        {
                            var cell = c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                        .BorderLeft(0.5f).BorderRight(0.5f).MinHeight(20).Padding(3);

                            IContainer aligned = align == "right" ? cell.AlignRight()
                                             : align == "center" ? cell.AlignCenter()
                                             : cell.AlignLeft();

                            if (bold) aligned.Text(t).FontSize(8.5f).Bold();
                            else aligned.Text(t).FontSize(8f);
                        }

                        CellStyle(table.Cell(), log.ServiceDate.ToString("dd.MM.yyyy"), "center");
                        CellStyle(table.Cell(), $"{log.MileageAtService:N0} км", "center");
                        CellStyle(table.Cell(), log.Title, "left", true);
                        CellStyle(table.Cell(), log.WorkshopName, "left");
                        CellStyle(table.Cell(), log.PartsReplaced, "left");
                        CellStyle(table.Cell(), $"{log.TotalCost:0.00} EUR", "right", true);
                    }
                });

                decimal totalSpent = _logs.Sum(l => l.TotalCost);
                col.Item().PaddingTop(10).AlignRight().Table(t =>
                {
                    t.ColumnsDefinition(c => { c.ConstantColumn(165); c.ConstantColumn(85); });

                    t.Cell().Background(Colors.Grey.Lighten3).Border(1).BorderColor(Colors.Grey.Medium).Padding(4).AlignRight()
                     .Text("ОБЩА СУМА ЗА ЧАСТИ И ТРУД:").FontSize(8).Bold();

                    t.Cell().Background(Colors.Blue.Lighten4).Border(1).BorderColor(Colors.Grey.Medium).Padding(4).AlignRight()
                     .Text($"{totalSpent:0.00} EUR").FontSize(9).Bold().FontColor(Colors.Blue.Darken3);
                });
            });
        }
        #endregion

        #region Футър: Номерация на страници и печат на доверие
        private void ComposeFooter(IContainer container)
        {
            container.BorderTop(0.5f).BorderColor(Colors.Grey.Medium).PaddingTop(5).Row(row =>
            {
                row.RelativeItem().Text(t =>
                {
                    t.Span("Документът е генериран автоматично чрез системата ").FontSize(7).FontColor(Colors.Grey.Darken1);
                    t.Span("CarVault (Local Edition)").FontSize(7).Bold().FontColor(Colors.Grey.Darken2);
                });

                row.RelativeItem().AlignRight().Text(x =>
                {
                    x.Span("Страница ").FontSize(7).FontColor(Colors.Grey.Darken1);
                    x.CurrentPageNumber().FontSize(7).Bold();
                    x.Span(" от ").FontSize(7).FontColor(Colors.Grey.Darken1);
                    x.TotalPages().FontSize(7).Bold();
                });
            });
        }
        #endregion
    }
}