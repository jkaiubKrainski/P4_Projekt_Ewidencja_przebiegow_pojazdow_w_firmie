using FluentValidation;

namespace Ewidencja_pojazdow.Models;

public class WpisEwidencji
{
    private static readonly IValidator<WpisEwidencji> _validator = new Validator();

    public static void ValidateAndThrow(WpisEwidencji model) => _validator.ValidateAndThrow(model);

    public class Validator : AbstractValidator<WpisEwidencji>
    {
        public Validator()
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0);

            RuleFor(x => x.WlascicielLogin)
                .NotEmpty()
                .MaximumLength(40);

            RuleFor(x => x.PojazdId)
                .GreaterThan(0)
                .When(x => x.Pojazd is null);

            RuleFor(x => x.Pojazd)
                .Must(pojazd => pojazd is null || new Pojazd.Validator().Validate(pojazd).IsValid)
                .WithMessage("Pojazd zawiera nieprawidlowe dane.")
                .When(x => x.Pojazd is not null);

            RuleFor(x => x.Data)
                .LessThanOrEqualTo(DateTime.Today.AddDays(1));

            RuleFor(x => x.Kierowca)
                .NotEmpty()
                .MaximumLength(120);

            RuleFor(x => x.CelPodrozy)
                .NotEmpty()
                .MaximumLength(200);

            RuleFor(x => x.Trasa)
                .NotEmpty()
                .MaximumLength(300);

            RuleFor(x => x.StanLicznikaStart).GreaterThanOrEqualTo(0);

            RuleFor(x => x.StanLicznikaKoniec)
                .GreaterThan(x => x.StanLicznikaStart);
        }
    }

    public int Id { get; set; }
    public string WlascicielLogin { get; set; } = string.Empty;
    public int PojazdId { get; set; }
    public Pojazd? Pojazd { get; set; }
    public DateTime Data { get; set; } = DateTime.Today;
    public string Kierowca { get; set; } = string.Empty;
    public string CelPodrozy { get; set; } = string.Empty;
    public string Trasa { get; set; } = string.Empty;
    public int StanLicznikaStart { get; set; }
    public int StanLicznikaKoniec { get; set; }
    public bool CzyPominietoWczesniejszaTrase { get; set; }

    public int PrzebytaOdleglosc => Math.Max(0, StanLicznikaKoniec - StanLicznikaStart);
}
