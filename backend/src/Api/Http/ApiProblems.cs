namespace NeighbourhoodExplorer.Api.Http;

public static class ApiProblems
{
    public static IResult DatabaseUnavailable() =>
        Create(
            StatusCodes.Status503ServiceUnavailable,
            "database_unavailable",
            "La base de données n'est pas configurée ou n'est pas joignable.");

    public static IResult NotFound(string code, string detail) =>
        Create(StatusCodes.Status404NotFound, code, detail);

    public static IResult BadRequest(string code, string detail) =>
        Create(StatusCodes.Status400BadRequest, code, detail);

    public static IResult UnprocessableEntity(string code, string detail) =>
        Create(StatusCodes.Status422UnprocessableEntity, code, detail);

    public static IResult Conflict(string code, string detail, string jobId) =>
        Create(
            StatusCodes.Status409Conflict,
            code,
            detail,
            new Dictionary<string, object?> { ["code"] = code, ["jobId"] = jobId });

    public static IResult ServiceUnavailable(string code, string detail) =>
        Create(StatusCodes.Status503ServiceUnavailable, code, detail);

    public static IResult TooManyRequests(string code, string detail) =>
        Create(StatusCodes.Status429TooManyRequests, code, detail);

    private static IResult Create(
        int statusCode,
        string code,
        string detail,
        Dictionary<string, object?>? extensions = null) =>
        Results.Problem(
            statusCode: statusCode,
            title: statusCode switch
            {
                StatusCodes.Status404NotFound => "Ressource introuvable",
                StatusCodes.Status409Conflict => "Conflit",
                StatusCodes.Status422UnprocessableEntity => "Demande non traitable",
                StatusCodes.Status429TooManyRequests => "Trop de requêtes",
                StatusCodes.Status503ServiceUnavailable => "Service indisponible",
                _ => "Requête invalide",
            },
            detail: detail,
            extensions: extensions ?? new Dictionary<string, object?> { ["code"] = code });
}
