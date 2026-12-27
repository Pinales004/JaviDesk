FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY JaviDesk.API/ JaviDesk.API/
COPY JaviDesk.Application/ JaviDesk.Application/
COPY JaviDesk.Domain/ JaviDesk.Domain/
COPY JaviDesk.Infrastructure/ JaviDesk.Infrastructure/
RUN dotnet publish JaviDesk.API/JaviDesk.API.csproj -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
RUN install -d -o app -g app /home/app/.aspnet/DataProtection-Keys
USER app
ENTRYPOINT ["dotnet", "JaviDesk.API.dll"]
