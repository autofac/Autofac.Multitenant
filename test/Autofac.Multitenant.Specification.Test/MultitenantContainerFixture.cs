// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Multitenant.Specification.Test.Stubs;

namespace Autofac.Multitenant.Specification.Test;

public class MultitenantContainerFixture
{
    [Fact]
    public void BeginLifetimeScope_ChildScopeCanBeConfigured()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().As<IStubDependency1>());
        using (var nestedScope = mtc.BeginLifetimeScope(b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>()))
        {
            var nestedDependency = nestedScope.Resolve<IStubDependency1>();
            Assert.IsType<StubDependency1Impl2>(nestedDependency);
        }
    }

    [Fact]
    public void BeginLifetimeScope_ChildScopeCanBeConfiguredAndTagged()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().As<IStubDependency1>());
        using (var nestedScope = mtc.BeginLifetimeScope("tag", b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>()))
        {
            Assert.Equal("tag", nestedScope.Tag);
            var nestedDependency = nestedScope.Resolve<IStubDependency1>();
            Assert.IsType<StubDependency1Impl2>(nestedDependency);
        }
    }

    [Fact]
    public void BeginLifetimeScope_ChildScopeCanBeTagged()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        using (var nestedScope = mtc.BeginLifetimeScope("tag"))
        {
            Assert.Equal("tag", nestedScope.Tag);
        }
    }

    [Fact]
    public void BeginLifetimeScope_CreatesLifetimeScopeForCurrentTenant()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>().InstancePerLifetimeScope());
        var tenantScope = mtc.GetCurrentTenantScope();
        var tenantDependency = tenantScope.Resolve<IStubDependency1>();
        using (var nestedScope = mtc.BeginLifetimeScope())
        {
            var nestedDependency = nestedScope.Resolve<IStubDependency1>();
            Assert.NotSame(tenantDependency, nestedDependency);
        }
    }

    [Fact]
    public void Dispose_DisposesTenantLifetimeScopes()
    {
        using var appDependency = new StubDisposableDependency();
        using var tenantDependency = new StubDisposableDependency();
        var builder = new ContainerBuilder();
        builder.RegisterInstance(appDependency).OwnedByLifetimeScope();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterInstance(tenantDependency).OwnedByLifetimeScope());

        // Resolve the tenant dependency so it's added to the list of things to dispose.
        // If you don't do this, it won't be queued for disposal and the test fails.
        mtc.Resolve<StubDisposableDependency>();

        mtc.Dispose();
        Assert.True(appDependency.IsDisposed, "The application scope didn't run Dispose.");
        Assert.True(tenantDependency.IsDisposed, "The tenant scope didn't run Dispose.");
    }

    [Fact]
    public void Resolve_ApplicationLevelSingleton()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().As<IStubDependency1>().SingleInstance();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());

        // Two resolutions for a single tenant
        var dep1 = mtc.Resolve<IStubDependency1>();
        var dep2 = mtc.Resolve<IStubDependency1>();

        // One resolution for a different tenant
        strategy.TenantId = "tenant2";
        var dep3 = mtc.Resolve<IStubDependency1>();

        Assert.Same(dep1, dep2);
        Assert.Same(dep1, dep3);
    }

    [Fact]
    public void Resolve_DefaultTenantFallbackToApplicationContainer()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().As<IStubDependency1>();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = null,
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        Assert.IsType<StubDependency1Impl1>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void Resolve_ResolvesDefaultTenantSpecificRegistrations()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().As<IStubDependency1>();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = null,
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant(null, b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl3>().As<IStubDependency1>());

        Assert.IsType<StubDependency1Impl2>(mtc.Resolve<IStubDependency1>());
        strategy.TenantId = "tenant2";
        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void Resolve_ResolvesTenantSpecificRegistrations()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().As<IStubDependency1>();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl3>().As<IStubDependency1>());

        Assert.IsType<StubDependency1Impl2>(mtc.Resolve<IStubDependency1>());
        strategy.TenantId = "tenant2";
        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void Resolve_TenantFallbackToApplicationContainer()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().As<IStubDependency1>();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        Assert.IsType<StubDependency1Impl1>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void Resolve_TenantLevelSingleton()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().As<IStubDependency1>().SingleInstance();

        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>().SingleInstance());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>().SingleInstance());

        // Get the application-level dependency
        var appLevel = mtc.ApplicationContainer.Resolve<IStubDependency1>();

        // Two resolutions for a single tenant
        var dep1 = mtc.Resolve<IStubDependency1>();
        var dep2 = mtc.Resolve<IStubDependency1>();

        // One resolution for a different tenant
        strategy.TenantId = "tenant2";
        var dep3 = mtc.Resolve<IStubDependency1>();

        Assert.IsType<StubDependency1Impl2>(dep1);
        Assert.IsType<StubDependency1Impl2>(dep3);
        Assert.IsType<StubDependency1Impl1>(appLevel);
        Assert.Same(dep1, dep2);
        Assert.NotSame(dep1, dep3);
        Assert.NotSame(dep1, appLevel);
    }

    [Fact]
    public void RemoveTenant_ShowFallback()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());

        mtc.RemoveTenant("tenant1");

        Assert.IsType<StubDependency1Impl1>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public async Task RemoveTenantAsync_ShowFallback()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        await using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());

        await mtc.RemoveTenantAsync("tenant1");

        Assert.IsType<StubDependency1Impl1>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void RemoveTenant_ShowDisposal()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces());

        var tenant1scope = mtc.GetTenantScope("tenant1");

        mtc.RemoveTenant("tenant1");

        Assert.Throws<ObjectDisposedException>(() => tenant1scope.Resolve<IStubDependency1>());
    }

    [Fact]
    public async Task RemoveTenantAsync_ShowDisposal()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces());

        var tenant1scope = mtc.GetTenantScope("tenant1");

        await mtc.RemoveTenantAsync("tenant1");

        Assert.Throws<ObjectDisposedException>(() => tenant1scope.Resolve<IStubDependency1>());
    }

    [Fact]
    public void RemoveTenant_ConfigureAfterRemove()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());

        mtc.RemoveTenant("tenant1");

        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public async Task RemoveTenantAsync_ConfigureAfterRemove()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        await using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());

        await mtc.RemoveTenantAsync("tenant1");

        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void RemoveTenant_TenantSingleton()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDisposableDependency>().SingleInstance());
        var stub = mtc.Resolve<StubDisposableDependency>();

        mtc.RemoveTenant("tenant1");

        Assert.True(stub.IsDisposed);
    }

    [Fact]
    public async Task RemoveTenantAsync_TenantSingleton()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDisposableDependency>().SingleInstance());
        var stub = mtc.Resolve<StubDisposableDependency>();

        await mtc.RemoveTenantAsync("tenant1");

        Assert.True(stub.IsDisposed);
    }

    [Fact]
    public void RemoveTenant_ReturnsFalseWhenNotPresent()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDisposableDependency>().SingleInstance());

        var removed = mtc.RemoveTenant("tenant2");

        Assert.False(removed);
    }

    [Fact]
    public async Task RemoveTenantAsync_ReturnsFalseWhenNotPresent()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDisposableDependency>().SingleInstance());

        var removed = await mtc.RemoveTenantAsync("tenant2");

        Assert.False(removed);
    }

    [Fact]
    public void ReconfigureTenant_Reconfigure()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.Resolve<IStubDependency1>();

        mtc.ReconfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public async Task ReconfigureTenantAsync_Reconfigure()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.Resolve<IStubDependency1>();

        await mtc.ReconfigureTenantAsync("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void ReconfigureTenant_ReconfigureSingleton()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces().SingleInstance());
        mtc.Resolve<IStubDependency1>();

        mtc.ReconfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces().SingleInstance());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public async Task ReconfigureTenantAsync_ReconfigureSingleton()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces().SingleInstance());
        mtc.Resolve<IStubDependency1>();

        await mtc.ReconfigureTenantAsync("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces().SingleInstance());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void ReconfigureTenant_AddLifetimeScope()
    {
        var builder = new ContainerBuilder();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces().SingleInstance());

        // Simulate another thread playing with the MTC
        mtc.RemoveTenant("tenant1");

        mtc.ReconfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces().SingleInstance());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public async Task ReconfigureTenantAsync_AddLifetimeScope()
    {
        var builder = new ContainerBuilder();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces().SingleInstance());

        // Simulate another thread playing with the MTC
        await mtc.RemoveTenantAsync("tenant1");

        await mtc.ReconfigureTenantAsync("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces().SingleInstance());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void ClearTenants_EnsureRegisteredTenantsCountIsZero()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        mtc.ClearTenants();

        Assert.Empty(mtc.GetTenants());
    }

    [Fact]
    public async Task ClearTenantsAsync_EnsureRegisteredTenantsCountIsZero()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        await using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        await mtc.ClearTenantsAsync();

        Assert.Empty(mtc.GetTenants());
    }

    [Fact]
    public void ClearTenants_ShowFallback()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        var registeredTenants = mtc.GetTenants();
        mtc.ClearTenants();

        foreach (var tenantId in registeredTenants)
        {
            strategy.TenantId = tenantId;
            Assert.IsType<StubDependency1Impl1>(mtc.Resolve<IStubDependency1>());
        }
    }

    [Fact]
    public async Task ClearTenantsAsync_ShowFallback()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        await using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        var registeredTenants = mtc.GetTenants();
        await mtc.ClearTenantsAsync();

        foreach (var tenantId in registeredTenants)
        {
            strategy.TenantId = tenantId;
            Assert.IsType<StubDependency1Impl1>(mtc.Resolve<IStubDependency1>());
        }
    }

    [Fact]
    public void ClearTenants_ShowDisposal()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        var registeredTenants = mtc.GetTenants();
        var tenantScopes = new List<ILifetimeScope>();
        foreach (var tenantId in registeredTenants)
        {
            tenantScopes.Add(mtc.GetTenantScope(tenantId));
        }

        mtc.ClearTenants();

        foreach (var tenantScope in tenantScopes)
        {
            Assert.Throws<ObjectDisposedException>(() => tenantScope.Resolve<IStubDependency1>());
        }
    }

    [Fact]
    public async Task ClearTenantsAsync_ShowDisposal()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        var registeredTenants = mtc.GetTenants();
        var tenantScopes = new List<ILifetimeScope>();
        foreach (var tenantId in registeredTenants)
        {
            tenantScopes.Add(mtc.GetTenantScope(tenantId));
        }

        await mtc.ClearTenantsAsync();

        foreach (var tenantScope in tenantScopes)
        {
            Assert.Throws<ObjectDisposedException>(() => tenantScope.Resolve<IStubDependency1>());
        }
    }

    [Fact]
    public void ClearTenants_ConfigureAfterClearing()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        mtc.ClearTenants();

        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
        strategy.TenantId = "tenant2";
        Assert.IsType<StubDependency1Impl2>(mtc.Resolve<IStubDependency1>());
        strategy.TenantId = "tenant3";
        Assert.IsType<StubDependency1Impl2>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public async Task ClearTenantsAsync_ConfigureAfterClearing()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces();
        await using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        await mtc.ClearTenantsAsync();

        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());

        Assert.IsType<StubDependency1Impl3>(mtc.Resolve<IStubDependency1>());
        strategy.TenantId = "tenant2";
        Assert.IsType<StubDependency1Impl2>(mtc.Resolve<IStubDependency1>());
        strategy.TenantId = "tenant3";
        Assert.IsType<StubDependency1Impl2>(mtc.Resolve<IStubDependency1>());
    }

    [Fact]
    public void ClearTenants_TenantSingleton()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDisposableDependency>().SingleInstance());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDisposableDependency>().SingleInstance());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDisposableDependency>().SingleInstance());

        var registeredTenants = mtc.GetTenants();
        var tenantsStubs = new List<StubDisposableDependency>();
        foreach (var tenantId in registeredTenants)
        {
            strategy.TenantId = tenantId;
            tenantsStubs.Add(mtc.Resolve<StubDisposableDependency>());
        }

        mtc.ClearTenants();

        foreach (var tenantStub in tenantsStubs)
        {
            Assert.True(tenantStub.IsDisposed);
        }
    }

    [Fact]
    public async Task ClearTenantsAsync_TenantSingleton()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDisposableDependency>().SingleInstance());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDisposableDependency>().SingleInstance());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDisposableDependency>().SingleInstance());

        var registeredTenants = mtc.GetTenants();
        var tenantsStubs = new List<StubDisposableDependency>();
        foreach (var tenantId in registeredTenants)
        {
            strategy.TenantId = tenantId;
            tenantsStubs.Add(mtc.Resolve<StubDisposableDependency>());
        }

        await mtc.ClearTenantsAsync();

        foreach (var tenantStub in tenantsStubs)
        {
            Assert.True(tenantStub.IsDisposed);
        }
    }

    [Fact]
    public async Task MultitenantContainer_AsyncDispose()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().As<IStubDependency1>());

        var exception = await Record.ExceptionAsync(async () => await mtc.DisposeAsync());
        Assert.Null(exception);
    }
}
