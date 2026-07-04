using FluentValidation;

namespace Ewidencja_pojazdow.Models;

public class LogAudytowy
{
    private static readonly IValidator<LogAudytowy> _validator = new Validator();

    public static void ValidateAndThrow(LogAudytowy model) => _validator.ValidateAndThrow(model);

    public class Validator : AbstractValidator<LogAudytowy>
    {
        public Validator()
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0);

            RuleFor(x => x.Akcja)
                .NotEmpty()
                .MaximumLength(50);

            RuleFor(x => x.Opis)
                .NotEmpty()
                .MaximumLength(500);

            RuleFor(x => x.UzytkownikLogin)
                .NotEmpty()
                .MaximumLength(40);

            RuleFor(x => x.Data)
                .LessThanOrEqualTo(DateTime.Now.AddMinutes(1));

            RuleFor(x => x.TypRekordu)
                .NotEmpty()
                .MaximumLength(80);
        }
    }

    public int Id { get; set; }
    public string Akcja { get; set; } = string.Empty;
    public string Opis { get; set; } = string.Empty;
    public string UzytkownikLogin { get; set; } = string.Empty;
    public DateTime Data { get; set; } = DateTime.Now;
    public string TypRekordu { get; set; } = string.Empty;
}
