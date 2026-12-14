using System.Globalization;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private static readonly DataFilterSchema<PlaygroundOrder> OrderFilter =
        DataFilterSchema<PlaygroundOrder>.Create(schema =>
        {
            schema.Field(order => order.City, field => field.Id("city").Title("Cidade"));
            schema.Field(order => order.Units, field => field.Id("units").Title("Quantidade"));
        });

    private static readonly PlaygroundOrder[] InitialPurchases =
    [
        new("Recife", "Loja", 12), new("Recife", "Site", 8),
        new("Manaus", "Loja", 9), new("Manaus", "Site", 6)
    ];

    private static readonly DataGridFormSchema<PlaygroundContact, Guid> ContactSchema =
        DataGridFormSchema<PlaygroundContact, Guid>.Create(crud => crud
            .Key(c => c.Id)
            .Form(DataFormSchema<PlaygroundContact>.Create(form => form
                .AutoGenerateFields(false)
                .Field(c => c.Nome, field => field.Required())
                .Field(c => c.Email, field => field.Label("E-mail"))))
            .Grid(grid => grid.AutoColumnsFromForm(false).Column(c => c.Nome).Column(c => c.Email))
            .Create(create => create.Factory(() => new PlaygroundContact()).Title("Novo contato"))
            .Edit(edit => edit.Clone(c => new PlaygroundContact { Id = c.Id, Nome = c.Nome, Email = c.Email })
                .Title(c => $"Editar {c.Nome}"))
            .Delete(delete => delete.Confirm(c => $"Excluir {c.Nome}?")));

    private static readonly SchedulerSchema<PlaygroundMeeting> Agenda =
        SchedulerSchema<PlaygroundMeeting>.Create(builder => builder
            .Range(item => item.Start, item => item.End).Text(item => item.Title).Height("420px"));
    private static readonly DateTime FirstDay = new(2026, 9, 14);
    private static readonly PlaygroundMeeting[] Meetings =
        [new(FirstDay.AddHours(9), FirstDay.AddHours(10), "Planejamento")];
    private static readonly string[] Roots = ["Brasil"];
    private static IEnumerable<string> Branches(string item) => item == "Brasil" ? Cities : [];

    private static readonly DateOnly SampleDate = new(2026, 9, 14);
    private static readonly double[] InitialTrend = [4, 7, 5, 11, 8, 13, 16];
    private DateOnly? _selectedDay;
    private TimeOnly _time;

    private void SelectDay(DateOnly day)
    {
        _selectedDay = day;
        _status = $"OnDateSelected · {day:dd/MM/yyyy}";
    }

    private void ChangeTime(TimeOnly time)
    {
        _time = time;
        _status = $"TimeChanged · {time:HH:mm:ss}";
    }

    private DateTime? _date;
    private DateOnly? _from;
    private DateOnly? _to;
    private DateTime _day;
    private List<PlaygroundContact> _contacts = [];
    private object? _node;
    private string? _region;

    private string Mask => Get("Mask") is { Length: > 0 } mask ? mask : "99999-999";
    private decimal Quantity => decimal.TryParse(Get("Value"), NumberStyles.Float, CultureInfo.InvariantCulture,
        out var value) ? Math.Clamp(value, -1000000m, 1000000m) : 0;
    private decimal Increment => decimal.TryParse(Get("Step"), NumberStyles.Float, CultureInfo.InvariantCulture,
        out var step) ? Math.Clamp(step, 0.01m, 1000m) : 1;

    private void NumberChanged(decimal value) => Update("Value", value.ToString(CultureInfo.InvariantCulture));
    private void DateChanged(DateTime? value) => _status = $"ValueChanged · {_date = value:dd/MM/yyyy HH:mm}";
    private void FromChanged(DateOnly? value) => _status = $"FromChanged · {_from = value:dd/MM/yyyy}";
    private void ToChanged(DateOnly? value) => _status = $"ToChanged · {_to = value:dd/MM/yyyy}";
    private void DayChanged(DateTime value) => _status = $"DateChanged · {_day = value:MM/yyyy}";
    private void NodeChanged(object? value) => _status = $"ValueChanged · {_node = value}";
    private void RegionChanged(string? value) => _status = $"SelectedItemChanged · {_region = value}";
    private void Completed() => _status = $"OperationCompleted · {_contacts.Count}";

    private void ResetSamples()
    {
        _date = null;
        _from = _to = null;
        _day = FirstDay;
        _node = _region = null;
        switch (_name)
        {
            case "OmniCalendar":
                _selectedDay = SampleDate;
                _values["ShowNavButtons"] = _values["ShowNextButton"] = _values["ShowPrevButton"] = "true";
                break;
            case "OmniTimePicker":
                _time = new TimeOnly(9, 30);
                _values["HourFormat"] = "24";
                break;
            case "OmniColorPicker":
                _values["Value"] = "#2563eb";
                _values["ShowInput"] = _values["ShowPresets"] = "true";
                break;
            case "OmniBarcode":
                _values["Value"] = "PED-1024";
                _values["AriaLabel"] = "Código do pedido";
                _values["ShowValue"] = "true";
                break;
            case "OmniQRCode":
                _values["Value"] = "https://example.org";
                _values["AriaLabel"] = "Link de exemplo";
                break;
            case "OmniSparkline":
                _values["AriaLabel"] = "Pedidos por dia";
                _values["ShowMarker"] = "true";
                break;
            case "OmniMaskedTextBox":
                _values["Mask"] = "99999-999";
                break;
            case "OmniNumeric":
                _values["ShowSpinButtons"] = "true";
                _values["Step"] = "1";
                break;
            case "OmniEntityPicker":
                _values["Title"] = "Escolha uma cidade";
                _values["AllowSearch"] = "true";
                break;
            case "OmniDataGridForm":
                _contacts = [new() { Nome = "Ana", Email = "ana@example.org" }];
                _values["AllowCreate"] = _values["AllowEdit"] = _values["AllowDelete"] = "true";
                break;
            case "OmniScheduler":
                _values["ShowHeader"] = _values["ShowNavigationButtons"] = "true";
                _values["ShowDateTitle"] = _values["ShowTodayButton"] = "true";
                break;
            case "OmniTreeGrid":
                _values["AriaLabel"] = "Cidades por país";
                break;
        }
    }
}
