FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first so `dotnet restore` stays cached until a dependency changes.
COPY LeetCodeCoach.sln ./
COPY src/LeetCodeCoach.Domain/*.csproj src/LeetCodeCoach.Domain/
COPY src/LeetCodeCoach.Application/*.csproj src/LeetCodeCoach.Application/
COPY src/LeetCodeCoach.Infrastructure/*.csproj src/LeetCodeCoach.Infrastructure/
COPY src/LeetCodeCoach.Api/*.csproj src/LeetCodeCoach.Api/
COPY tests/LeetCodeCoach.Tests/*.csproj tests/LeetCodeCoach.Tests/
RUN dotnet restore

COPY . .
RUN dotnet publish src/LeetCodeCoach.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# The SQLite database lives on a volume so practice history survives container rebuilds.
ENV Database__Path=/data/leetcodecoach.db
VOLUME /data

EXPOSE 8080
ENTRYPOINT ["dotnet", "LeetCodeCoach.Api.dll"]
