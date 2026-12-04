using FluentValidation;
using Medical.Application.Behaviors;
using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.Application.Tests.Behaviors;

public sealed class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_InvalidRequest_ReturnsValidationErrorWithEveryViolation()
    {
        var validator = new InlineValidator<AnyCallerRequest>();
        validator.RuleFor(request => request.Name).NotEmpty().MinimumLength(3);
        var behavior = new ValidationBehavior<AnyCallerRequest, Result>([validator]);
        var handlerCalled = false;

        var result = await behavior.Handle(new AnyCallerRequest(""), _ => { handlerCalled = true; return Task.FromResult(Result.Success()); }, CancellationToken.None);

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.All(error.Violations, violation => Assert.Equal(nameof(AnyCallerRequest.Name), violation.Field));
        Assert.Equal(2, error.Violations.Count);
        Assert.False(handlerCalled);
    }

    [Fact]
    public async Task Handle_ValidRequest_CallsHandler()
    {
        var validator = new InlineValidator<AnyCallerRequest>();
        validator.RuleFor(request => request.Name).NotEmpty();
        var behavior = new ValidationBehavior<AnyCallerRequest, Result>([validator]);

        var result = await behavior.Handle(new AnyCallerRequest("ok"), _ => Task.FromResult(Result.Success()), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }
}
