using Foundation.Core.Models;
using M2K.Infrastructure.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace M2K.UnitTests.Application;

public class ResultExtensionsTests
{
    [Fact]
    public void ToActionResult_WithSuccess_ReturnsNoContent()
    {
        var result = OperationResult.Success();
        var actionResult = result.ToActionResult();

        Assert.IsType<NoContentResult>(actionResult);
    }

    [Fact]
    public void ToActionResult_GenericWithSuccess_ReturnsOkWithValue()
    {
        var result = OperationResult<string>.Success("test payload");
        var actionResult = result.ToActionResult();

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Equal("test payload", okResult.Value);
    }

    [Fact]
    public void ToActionResult_WithNotFoundError_ReturnsNotFoundProblemDetails()
    {
        var result = OperationResult.Failure(OperationError.NotFound("Registro não encontrado"));
        var actionResult = result.ToActionResult();

        var objResult = Assert.IsType<ObjectResult>(actionResult);
        Assert.Equal(StatusCodes.Status404NotFound, objResult.StatusCode);

        var problem = Assert.IsType<ProblemDetails>(objResult.Value);
        Assert.Equal("Registro não encontrado", problem.Title);
        Assert.Equal("not_found", problem.Detail);
    }

    [Fact]
    public void ToActionResult_WithValidationError_ReturnsBadRequestProblemDetails()
    {
        var result = OperationResult.Failure(OperationError.Validation("Campo inválido"));
        var actionResult = result.ToActionResult();

        var objResult = Assert.IsType<ObjectResult>(actionResult);
        Assert.Equal(StatusCodes.Status400BadRequest, objResult.StatusCode);

        var problem = Assert.IsType<ProblemDetails>(objResult.Value);
        Assert.Equal("Campo inválido", problem.Title);
        Assert.Equal("validation_error", problem.Detail);
    }

    [Fact]
    public void ToActionResult_WithConflictError_ReturnsConflictProblemDetails()
    {
        var result = OperationResult.Failure(OperationError.Conflict("Slug duplicado"));
        var actionResult = result.ToActionResult();

        var objResult = Assert.IsType<ObjectResult>(actionResult);
        Assert.Equal(StatusCodes.Status409Conflict, objResult.StatusCode);
    }
}
