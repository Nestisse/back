FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY *slnx ./
COPY Dto/*.csproj ./Dto/
COPY Repositories/*.csproj ./Repositories/
COPY Shared/*.csproj ./Shared/
COPY Services/*.csproj ./Services/
COPY backend/*.csproj ./backend/
COPY Entities/*.csproj ./Entities/
COPY Mappings/*.csproj ./Mappings/

RUN dotnet restore backend/backend.csproj
COPY . ./

RUN dotnet publish -c Release -o out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/out ./

EXPOSE 80

ENTRYPOINT ["dotnet", "backend.dll"]