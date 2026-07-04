using FluentValidation;

namespace Ewidencja_pojazdow.Models;

public class Uzytkownik
{
    private static readonly IValidator<Uzytkownik> _validator = new Validator();

    public static void ValidateAndThrow(Uzytkownik model) => _validator.ValidateAndThrow(model);

    public class Validator : AbstractValidator<Uzytkownik>
    {
        public Validator()
        {
            RuleFor(x => x.Id).GreaterThan(0);

            RuleFor(x => x.Login)
                .NotEmpty()
                .MaximumLength(40);

            RuleFor(x => x.HasloHash)
                .NotEmpty()
                .MaximumLength(128);

            RuleFor(x => x.HasloSalt)
                .NotEmpty()
                .MaximumLength(128);

            RuleFor(x => x.ImieNazwisko)
                .NotEmpty()
                .MaximumLength(120);

            RuleFor(x => x.Rola).IsInEnum();

            RuleFor(x => x.DomyslnyPojazadId)
                .GreaterThan(0)
                .When(x => x.DomyslnyPojazadId.HasValue);
        }
    }

    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string HasloHash { get; set; } = string.Empty;
    public string HasloSalt { get; set; } = string.Empty;
    public string ImieNazwisko { get; set; } = string.Empty;
    public RolaUzytkownika Rola { get; set; }
    public int? DomyslnyPojazadId { get; set; }
}