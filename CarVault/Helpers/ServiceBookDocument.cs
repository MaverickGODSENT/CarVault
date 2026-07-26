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
                // Залагаме сигурни маржини (15pt), за да събираме максимално информация без препълване
                page.Margin(15);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily(Fonts.Arial));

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
                // Лява част: Заглавие и марка/модел
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("📑 ОФИЦИАЛНА СЕРВИЗНА КНИЖКА").FontSize(16).Bold().FontColor(Colors.Blue.Medium);
                    col.Item().PaddingTop(4).Text($"{_vehicle.Make} {_vehicle.Model} ({_vehicle.Year} г.)").FontSize(14).Bold();
                    col.Item().Text($"Регистрационен номер: {_vehicle.LicensePlate}").FontSize(10).FontColor(Colors.Grey.Darken2);
                });

                // Дясна част: Технически детайли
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
                    // Пропорции на колоните
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(65);  // Дата
                        columns.ConstantColumn(60);  // Пробег
                        columns.RelativeColumn(2);   // Заглавие / Дейност
                        columns.RelativeColumn(1.2f);// Сервиз
                        columns.RelativeColumn(2);   // Вложени части
                        columns.ConstantColumn(60);  // Цена
                    });

                    // Заглавен ред на таблицата
                    table.Header(header =>
                    {
                        void Style(IContainer c, string t) => c.Border(1).BorderColor(Colors.Grey.Medium)
                                                               .Background(Colors.Blue.Lighten4).Padding(4)
                                                               .AlignCenter().Text(t).Bold().FontSize(8);

                        Style(header.Cell(), "Дата");
                        Style(header.Cell(), "Пробег");
                        Style(header.Cell(), "Име на ремонт / Дейност");
                        Style(header.Cell(), "Сервиз / Гараж");
                        Style(header.Cell(), "Сменени части (OEM)");
                        Style(header.Cell(), "Стойност");
                    });

                    // Ако няма записи, извеждаме 1 ред с пояснение
                    if (_logs.Count == 0)
                    {
                        table.Cell().ColumnSpan(6).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(10).AlignCenter()
                             .Text("Няма въведени сервизни записи за този автомобил.").Italic().FontColor(Colors.Grey.Darken1);
                        return;
                    }

                    // Обхождаме и изчертаваме всички ремонти
                    foreach (var log in _logs)
                    {
                        void CellStyle(IContainer c, string t, bool alignRight = false, bool bold = false)
                        {
                            var cell = c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                        .BorderLeft(0.5f).BorderRight(0.5f).MinHeight(20).Padding(3);

                            if (alignRight) cell = cell.AlignRight();

                            if (bold) cell.Text(t).FontSize(8.5f).Bold();
                            else cell.Text(t).FontSize(8f);
                        }

                        CellStyle(table.Cell().AlignCenter(), log.ServiceDate.ToString("dd.MM.yyyy"));
                        CellStyle(table.Cell().AlignCenter(), $"{log.MileageAtService:N0} км");
                        CellStyle(table.Cell(), log.Title, false, true);
                        CellStyle(table.Cell(), log.WorkshopName);
                        CellStyle(table.Cell(), log.PartsReplaced);
                        CellStyle(table.Cell(), $"{log.TotalCost:0.00} лв.", true, true);
                    }
                });

                // Каре с тотална статистика под таблицата
                decimal totalSpent = _logs.Sum(l => l.TotalCost);
                col.Item().PaddingTop(10).AlignRight().Table(t =>
                {
                    t.ColumnsDefinition(c => { c.ConstantColumn(150); c.ConstantColumn(80); });

                    t.Cell().Background(Colors.Grey.Lighten3).Border(1).BorderColor(Colors.Grey.Medium).Padding(4).AlignRight()
                     .Text("ОБЩА СУМА ЗА ЧАСТИ И ТРУД:").FontSize(8).Bold();

                    t.Cell().Background(Colors.Blue.Lighten4).Border(1).BorderColor(Colors.Grey.Medium).Padding(4).AlignRight()
                     .Text($"{totalSpent:0.00} лв.").FontSize(9).Bold().FontColor(Colors.Blue.Darken3);
                });
            });
        }
        #endregion

        #region Фугър: Номерация на страници и печат на доверие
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
