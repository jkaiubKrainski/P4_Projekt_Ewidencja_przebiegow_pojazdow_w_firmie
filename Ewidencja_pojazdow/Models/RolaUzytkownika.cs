using FluentValidation;

namespace Ewidencja_pojazdow.Models;

public enum RolaUzytkownika
{
    Pracownik,
    Ksiegowa,
    Kierownik
}

public static class RolaUzytkownikaValidation
{
    private static readonly IValidator<RolaUzytkownika> _validator = CreateValidator();

    public static void ValidateAndThrow(RolaUzytkownika model) => _validator.ValidateAndThrow(model);

    private static IValidator<RolaUzytkownika> CreateValidator()
    {
        var validator = new InlineValidator<RolaUzytkownika>();
        validator.RuleFor(x => x).IsInEnum();
        return validator;
    }
}