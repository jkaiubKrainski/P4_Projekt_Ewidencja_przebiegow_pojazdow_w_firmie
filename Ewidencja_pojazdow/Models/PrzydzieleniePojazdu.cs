using FluentValidation;

namespace Ewidencja_pojazdow.Models;

public class PrzydzieleniePojazdu
{
    private static readonly IValidator<PrzydzieleniePojazdu> _validator = new Validator();

    public static void ValidateAndThrow(PrzydzieleniePojazdu model) => _validator.ValidateAndThrow(model);

    public class Validator : AbstractValidator<PrzydzieleniePojazdu>
    {
        public Validator()
        {
            RuleFor(x => x.Id).GreaterThan(0);
            RuleFor(x => x.PracownikId).GreaterThan(0);
            RuleFor(x => x.PojazadId).GreaterThan(0);
            RuleFor(x => x.ManagerLogin)
                .NotEmpty()
                .MaximumLength(40);
            RuleFor(x => x.DataPrzydzielenia)
                .LessThanOrEqualTo(DateTime.Today.AddDays(1));
        }
    }

    public int Id { get; set; }
    public int PracownikId { get; set; }
    public int PojazadId { get; set; }
    public string ManagerLogin { get; set; } = string.Empty;
    public bool CzeDomyslny { get; set; }
    public DateTime DataPrzydzielenia { get; set; } = DateTime.Today;
}
