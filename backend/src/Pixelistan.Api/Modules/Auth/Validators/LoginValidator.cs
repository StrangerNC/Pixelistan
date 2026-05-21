using FluentValidation;
using Pixelistan.Api.Modules.Auth.Commands;

namespace Pixelistan.Api.Modules.Auth.Validators;

public class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}
