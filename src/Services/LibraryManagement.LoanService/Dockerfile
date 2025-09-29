FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/Services/LibraryManagement.LoanService/LibraryManagement.LoanService.csproj", "src/Services/LibraryManagement.LoanService/"]
COPY ["src/Shared/LibraryManagement.Shared/LibraryManagement.Shared.csproj", "src/Shared/LibraryManagement.Shared/"]
COPY ["src/Infrastructure/LibraryManagement.Infrastructure/LibraryManagement.Infrastructure.csproj", "src/Infrastructure/LibraryManagement.Infrastructure/"]
RUN dotnet restore "src/Services/LibraryManagement.LoanService/LibraryManagement.LoanService.csproj"
COPY . .
WORKDIR "/src/src/Services/LibraryManagement.LoanService"
RUN dotnet build "LibraryManagement.LoanService.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "LibraryManagement.LoanService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "LibraryManagement.LoanService.dll"]
