using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;


namespace TmsApi.Application.Behaviors;


#pragma warning disable CS8714
public class LoggingBehavior<TRequest, TResponse>(
#pragma warning restore CS8714
    ILogger<LoggingBehavior<TRequest,TResponse>> logger)
    : IPipelineBehavior<TRequest,TResponse>
{

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {

        var requestName =
            typeof(TRequest).Name;


        var correlationId =
            Activity.Current?.TraceId.ToString()
            ?? Guid.NewGuid().ToString();



        logger.LogInformation(
            "Handling {RequestName} (cid={CorrelationId})",
            requestName,
            correlationId);



        try
        {

            var response = await next();


            logger.LogInformation(
                "Handled {RequestName} (cid={CorrelationId})",
                requestName,
                correlationId);


            return response;
        }

        catch(Exception ex)
        {

            logger.LogError(
                ex,
                "Failed {RequestName} (cid={CorrelationId})",
                requestName,
                correlationId);


            throw;
        }
    }
}