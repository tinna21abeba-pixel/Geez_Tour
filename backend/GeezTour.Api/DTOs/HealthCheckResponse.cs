namespace GeezTour.Api.DTOs;

public record HealthCheckResponse(string Status, string Database, DateTime Timestamp);
