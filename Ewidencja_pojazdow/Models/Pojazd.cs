using FluentValidation;

namespace Ewidencja_pojazdow.Models;

public class Pojazd
{
    private static readonly IValidator<Pojazd> _validator = new Validator();

    public static void ValidateAndThrow(Pojazd model) => _validator.ValidateAndThrow(model);

    public class Validator : AbstractValidator<Pojazd>
    {
        public Validator()
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0);

            RuleFor(x => x.Marka)
                .NotEmpty()
                .MaximumLength(60);

            RuleFor(x => x.Model)
                .NotEmpty()
                .MaximumLength(60);

            RuleFor(x => x.NumerRejestracyjny)
                .NotEmpty()
                .MaximumLength(20);

            RuleFor(x => x.AktualnyStanLicznika)
                .GreaterThanOrEqualTo(0);
        }
    }

    public int Id { get; set; }
    public string Marka { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string NumerRejestracyjny { get; set; } = string.Empty;
    public int AktualnyStanLicznika { get; set; }

    public string NazwaWyswietlana => $"{Marka} {Model} ({NumerRejestracyjny})";

    public override string ToString() => NazwaWyswietlana;
}
