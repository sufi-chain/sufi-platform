# MyCompanyName.MyProjectName.Blazor.WebApp - WebApp host application.
# Build context MUST be the generated solution root.
#
#   docker build -f src/MyCompanyName.MyProjectName.Blazor.WebApp/Dockerfile -t mycompanyname/myprojectname-webapp:latest .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY common.props ./
COPY NuGet.Config ./
COPY versions.props ./
COPY src/ src/

RUN dotnet restore src/MyCompanyName.MyProjectName.Blazor.WebApp/MyCompanyName.MyProjectName.Blazor.WebApp.csproj
RUN dotnet publish src/MyCompanyName.MyProjectName.Blazor.WebApp/MyCompanyName.MyProjectName.Blazor.WebApp.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
EXPOSE 8080
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MyCompanyName.MyProjectName.Blazor.WebApp.dll"]
