# Day 68 – Addis Eats Job Map

Rule: anything that leaves a customer or restaurant uninformed is DURABLE. Anything nobody would notice can be IN-MEMORY.

| Work                       | Trigger            | Queue (target) | If it is lost               | Implemented today                                                                   |
| -------------------------- | ------------------ | -------------- | --------------------------- | ----------------------------------------------------------------------------------- |
| Order confirmation email   | OrderPlaced        | Durable        | Customer is not told        | In-memory queue (lost on deploy)                                                    |
| Order confirmation SMS     | OrderPlaced        | Durable        | Customer is not told        | Not built                                                                           |
| Restaurant new-order alert | OrderPlaced        | Durable        | The food is not cooked      | Not built                                                                           |
| Live status push           | OrderStatusChanged | None (direct)  | Screen updates late         | Shares the in-memory queue. Harmless: the client refetches after reconnect (Day 66) |
| Complaint classification   | ComplaintRaised    | In-memory      | Routed to the General queue | In-memory queue                                                                     |
| Menu photo thumbnailing    | PhotoUploaded      | In-memory      | Full image is served        | Not built                                                                           |
| Orphaned file sweep        | Hourly             | Scheduled      | Disk grows slightly         | BackgroundService timer                                                             |
| Restaurant daily digest    | 21:00 Addis        | Scheduled      | One digest is missed        | Not built                                                                           |

Known gap: the email is "Durable" in the design but in-memory in the code. A real durable queue (a Jobs table with a status column) needs a database, which this project does not have yet.

# Day 68 – The scoped service trap

I added `IOrderService` to the `NotificationWorker` constructor. Startup failed with:

    dotnet watch ⌚ Loading projects ...

dotnet watch ⌚ Loaded 1 project(s) in 0.1s.
Using launch settings from D:\IBT\Asp.NET\Capstone\AddisEats.Api\Properties\launchSettings.json...
dotnet watch ⌚ Waiting for changes
Unhandled exception. System.AggregateException: Some services are not able to be constructed (Error while validating the service descriptor 'ServiceType: Microsoft.Extensions.Hosting.IHostedService Lifetime: Singleton ImplementationType: AddisEats.Api.Jobs.NotificationWorker': Cannot consume scoped service 'AddisEats.Api.Services.OrderService.IOrderService' from singleton 'Microsoft.Extensions.Hosting.IHostedService'.)
---> System.InvalidOperationException: Error while validating the service descriptor 'ServiceType: Microsoft.Extensions.Hosting.IHostedService Lifetime: Singleton ImplementationType: AddisEats.Api.Jobs.NotificationWorker': Cannot consume scoped service 'AddisEats.Api.Services.OrderService.IOrderService' from singleton 'Microsoft.Extensions.Hosting.IHostedService'.
---> System.InvalidOperationException: Cannot consume scoped service 'AddisEats.Api.Services.OrderService.IOrderService' from singleton 'Microsoft.Extensions.Hosting.IHostedService'.
at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteValidator.VisitCallSite(ServiceCallSite callSite, CallSiteValidatorState argument)
at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteValidator.VisitConstructor(ConstructorCallSite constructorCallSite, CallSiteValidatorState state)
at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteValidator.VisitCallSite(ServiceCallSite callSite, CallSiteValidatorState argument)
at Microsoft.Extensions.DependencyInjection.ServiceProvider.ValidateService(ServiceDescriptor descriptor)
--- End of inner exception stack trace ---
at Microsoft.Extensions.DependencyInjection.ServiceProvider.ValidateService(ServiceDescriptor descriptor)
at Microsoft.Extensions.DependencyInjection.ServiceProvider..ctor(ICollection`1 serviceDescriptors, ServiceProviderOptions options)
   --- End of inner exception stack trace ---
   at Microsoft.Extensions.DependencyInjection.ServiceProvider..ctor(ICollection`1 serviceDescriptors, ServiceProviderOptions options)
at Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(IServiceCollection services, ServiceProviderOptions options)
at Microsoft.Extensions.Hosting.HostApplicationBuilder.Build()
at Microsoft.AspNetCore.Builder.WebApplicationBuilder.Build()

Why: a BackgroundService is a singleton (one instance for the whole app). A scoped service lives for one request.
Injecting a scoped service into a singleton would pin it for the lifetime of the app, so the container refuses.
(The check runs in Development. Without it, you would silently keep one instance forever. For a DbContext
that is a memory leak with a slow fuse.)

Fix: inject `IServiceScopeFactory` and create one scope per job (`using var scope = _scopes.CreateScope()`),
resolving scoped services from `scope.ServiceProvider`. The scope is disposed when the job ends.
