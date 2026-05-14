using Dispatch.Infrastructure;
using Dispatch.Mediators;
using Dispatch.Models;
using Dispatch.Services;

namespace Dispatch.Demo;

public static class DispatchSimulation
{
    public static async Task RunAsync()
    {
        var logger = new DispatchLogger();
        var coordinator = new EmergencyCoordinator(logger);

        var police = new PoliceDepartment(coordinator, logger);
        var ambulance = new AmbulanceService(coordinator, logger);
        var fire = new FireDepartment(coordinator, logger);
        var traffic = new TrafficControl(coordinator, logger);
        var utility = new UtilityService(coordinator, logger);

        coordinator.RegisterService(police);
        coordinator.RegisterService(ambulance);
        coordinator.RegisterService(fire);
        coordinator.RegisterService(traffic);
        coordinator.RegisterService(utility);

        logger.Write("Simulation: Dispatch city emergency coordination started");

        await RunSingleIncidentScenariosAsync(police, ambulance, fire);
        await RunConcurrentScenarioAsync(police, ambulance, fire);

        await coordinator.WaitForCompletionAsync();

        logger.Write("Simulation: all incidents processed");
    }

    private static async Task RunSingleIncidentScenariosAsync(
        PoliceDepartment police,
        AmbulanceService ambulance,
        FireDepartment fire)
    {
        await police.ReportAccidentAsync(
            "Nevsky Avenue / Liteyny Prospect",
            "Two-car collision, blocked lane, possible injuries",
            IncidentPriority.High);

        await Task.Delay(400);

        await fire.ReportFireAsync(
            "Central Library",
            "Smoke on the second floor",
            IncidentPriority.Critical);

        await Task.Delay(400);

        await police.ReportGasLeakAsync(
            "Industrial District, Block 7",
            "Strong gas smell near residential buildings",
            IncidentPriority.High);

        await Task.Delay(400);

        await ambulance.ReportMedicalEmergencyAsync(
            "City Stadium Gate C",
            "Visitor collapsed in a crowd",
            IncidentPriority.Medium);
    }

    private static Task RunConcurrentScenarioAsync(
        PoliceDepartment police,
        AmbulanceService ambulance,
        FireDepartment fire)
    {
        return Task.WhenAll(
            police.ReportAccidentAsync(
                "Ring Road Exit 14",
                "Multi-vehicle accident during rush hour",
                IncidentPriority.Critical),
            fire.ReportFireAsync(
                "Warehouse 12",
                "Open flame reported near storage containers",
                IncidentPriority.High),
            ambulance.ReportMedicalEmergencyAsync(
                "North Clinic",
                "Multiple patients need urgent transport",
                IncidentPriority.Critical),
            police.ReportAccidentAsync(
                "University Bridge",
                "Minor collision with traffic congestion",
                IncidentPriority.Low),
            fire.ReportFireAsync(
                "Residential Tower B",
                "Kitchen fire spreading to ventilation",
                IncidentPriority.Critical));
    }
}
