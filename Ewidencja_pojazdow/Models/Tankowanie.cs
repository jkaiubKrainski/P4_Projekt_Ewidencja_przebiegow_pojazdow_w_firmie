using FluentValidation;

namespace Ewidencja_pojazdow.Models;

public class Tankowanie
{
    private static readonly IValidator<Tankowanie> _validator = new Validator();

    public static void ValidateAndThrow(Tankowanie model) => _validator.ValidateAndThrow(model);

    public class Validator : AbstractValidator<Tankowanie>
    {
        public Validator()
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0);

            RuleFor(x => x.PracownikLogin)
                .NotEmpty()
                .MaximumLength(40);

            RuleFor(x => x.PojazadId).GreaterThan(0);

            RuleFor(x => x.Pojazd)
                .Must(pojazd => pojazd is null || new Pojazd.Validator().Validate(pojazd).IsValid)
                .WithMessage("Pojazd zawiera nieprawidlowe dane.")
                .When(x => x.Pojazd is not null);

            RuleFor(x => x.Data)
                .LessThanOrEqualTo(DateTime.Today.AddDays(1));

            RuleFor(x => x.Litry).GreaterThan(0);
            RuleFor(x => x.Kwota).GreaterThan(0);
        }
    }

    public int Id { get; set; }
    public string PracownikLogin { get; set; } = string.Empty;
    public int PojazadId { get; set; }
    public Pojazd? Pojazd { get; set; }
    public DateTime Data { get; set; } = DateTime.Today;
    public decimal Litry { get; set; }
    public decimal Kwota { get; set; }

    public decimal CenaZaLitr => Litry > 0 ? Kwota / Litry : 0;
}
