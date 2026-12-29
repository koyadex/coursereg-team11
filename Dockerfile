# syntax=docker/dockerfile:1

ARG DOTNET_SDK_TAG=10.0.405
ARG DOTNET_ASPNET_TAG=10.0

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_SDK_TAG} AS build
WORKDIR /src

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1

# Copy global.json, props, lock file và từng .csproj trước để tận dụng Docker layer cache
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/CourseReg.Contracts/CourseReg.Contracts.csproj src/CourseReg.Contracts/packages.lock.json src/CourseReg.Contracts/
COPY src/CourseReg.Web/CourseReg.Web.csproj src/CourseReg.Web/packages.lock.json src/CourseReg.Web/
COPY src/Modules/Audit/CourseReg.Modules.Audit.csproj src/Modules/Audit/packages.lock.json src/Modules/Audit/
COPY src/Modules/Catalog/CourseReg.Modules.Catalog.csproj src/Modules/Catalog/packages.lock.json src/Modules/Catalog/
COPY src/Modules/CreditPolicy/CourseReg.Modules.CreditPolicy.csproj src/Modules/CreditPolicy/packages.lock.json src/Modules/CreditPolicy/
COPY src/Modules/Documents/CourseReg.Modules.Documents.csproj src/Modules/Documents/packages.lock.json src/Modules/Documents/
COPY src/Modules/Fees/CourseReg.Modules.Fees.csproj src/Modules/Fees/packages.lock.json src/Modules/Fees/
COPY src/Modules/Identity/CourseReg.Modules.Identity.csproj src/Modules/Identity/packages.lock.json src/Modules/Identity/
COPY src/Modules/Periods/CourseReg.Modules.Periods.csproj src/Modules/Periods/packages.lock.json src/Modules/Periods/
COPY src/Modules/Registration/CourseReg.Modules.Registration.csproj src/Modules/Registration/packages.lock.json src/Modules/Registration/

# Chỉ restore project Web và các project nó tham chiếu; solution còn chứa tests/** vốn không có trong build context
RUN dotnet restore src/CourseReg.Web/CourseReg.Web.csproj --locked-mode

COPY src/ src/
RUN dotnet publish src/CourseReg.Web/CourseReg.Web.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_ASPNET_TAG} AS runtime
WORKDIR /app

# Cài curl tối giản phục vụ healthcheck gọi /health/ready
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0

COPY --from=build --chown=$APP_UID:$APP_UID /app/publish ./

USER $APP_UID
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=15s --retries=5 \
    CMD curl -fsS http://127.0.0.1:8080/health/ready || exit 1

ENTRYPOINT ["dotnet", "CourseReg.Web.dll"]
