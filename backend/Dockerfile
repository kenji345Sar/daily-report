FROM mcr.microsoft.com/dotnet/sdk:9.0 AS dev
WORKDIR /app
COPY . .
RUN dotnet restore DailyReport.Api/DailyReport.Api.csproj
EXPOSE 5142
ENV ASPNETCORE_URLS=http://+:5142
ENTRYPOINT ["dotnet", "watch", "run", "--project", "DailyReport.Api"]
