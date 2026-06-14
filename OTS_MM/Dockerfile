# 1. Use the official .NET SDK image to build and compile the app
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build-env
WORKDIR /App

# 2. Copy just the project file first and restore dependencies (NuGet)
# This caches the dependencies so builds are faster!
COPY *.csproj ./
RUN dotnet restore

# 3. Copy the rest of the code and build the application
COPY . ./
RUN dotnet publish -c Release -o out

# 4. Create the final, lightweight runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /App

# 5. Copy the compiled app from the build environment
COPY --from=build-env /App/out .

# 6. Tell Docker how to start the app
ENTRYPOINT ["dotnet", "OTS_MM.dll"]