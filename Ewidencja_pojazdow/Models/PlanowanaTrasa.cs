using FluentValidation;

namespace Ewidencja_pojazdow.Models;

public class PlanowanaTrasa
{
    private static readonly IValidator<PlanowanaTrasa> _validator = new Validator();

    public static void ValidateAndThrow(PlanowanaTrasa model) => _validator.ValidateAndThrow(model);

    public class Validator : AbstractValidator<PlanowanaTrasa>
    {
        public Validator()
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0);

            RuleFor(x => x.PracownikLogin)
                .NotEmpty()
                .MaximumLength(40);

            RuleFor(x => x.ManagerLogin)
                .NotEmpty()
                .MaximumLength(40);

            RuleFor(x => x.PojazdId).GreaterThan(0);

            RuleFor(x => x.Data)
                .GreaterThanOrEqualTo(DateTime.Today.AddDays(-30))
                .LessThanOrEqualTo(DateTime.Today.AddYears(2));

            RuleFor(x => x.CelPodrozy)
                .NotEmpty()
                .MaximumLength(200);

            RuleFor(x => x.Trasa)
                .NotEmpty()
                .MaximumLength(300);
        }
    }

    public int Id { get; set; }
    public string PracownikLogin { get; set; } = string.Empty;
    public string ManagerLogin { get; set; } = string.Empty;
    public int PojazdId { get; set; }
    public Pojazd? Pojazd { get; set; }
    public DateTime Data { get; set; } = DateTime.Today;
    public string CelPodrozy { get; set; } = string.Empty;
    public string Trasa { get; set; } = string.Empty;
    public bool CzyZrealizowana { get; set; }
}