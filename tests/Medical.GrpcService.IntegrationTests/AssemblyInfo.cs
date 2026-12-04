using Medical.GrpcService.IntegrationTests.Infrastructure;

// One SQL Server container and one test host for the whole assembly.
[assembly: AssemblyFixture(typeof(MedicalApiFactory))]
