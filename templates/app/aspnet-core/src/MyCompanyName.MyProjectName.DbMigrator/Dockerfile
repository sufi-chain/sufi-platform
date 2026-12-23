# MyCompanyName.MyProjectName.DbMigrator - Database migration tool
# Build context MUST be the generated solution root.
#
#   docker build -f src/MyCompanyName.MyProjectName.DbMigrator/Dockerfile -t mycompanyname/myprojectname-dbmigrator:latest .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY common.props ./
COPY NuGet.Config ./
COPY versions.props ./
COPY src/ src/

RUN dotnet restore src/MyCompanyName.MyProjectName.DbMigrator/MyCompanyName.MyProjectName.DbMigrator.csproj
RUN dotnet publish src/MyCompanyName.MyProjectName.DbMigrator/MyCompanyName.MyProjectName.DbMigrator.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MyCompanyName.MyProjectName.DbMigrator.dll"]
