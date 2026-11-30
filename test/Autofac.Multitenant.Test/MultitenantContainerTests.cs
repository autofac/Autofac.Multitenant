// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Core.Lifetime;
using Autofac.Core.Resolving;
using Autofac.Multitenant.Test.Stubs;

namespace Autofac.Multitenant.Test;

public class MultitenantContainerTests
{
    [Fact]
    public void ChildLifetimeScopeBeginning_ChildScopeInTenantScope()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().As<IStubDependency1>());

        Assert.Raises<LifetimeScopeBeginningEventArgs>(
            e => mtc.ChildLifetimeScopeBeginning += e,
            e => mtc.ChildLifetimeScopeBeginning -= e,
            () => mtc.GetTenantScope("tenant1").BeginLifetimeScope());
    }

    [Fact]
    public void ComponentRegistry_CurrentTenantScope()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        var scope = mtc.GetCurrentTenantScope();
        Assert.Same(scope.ComponentRegistry, mtc.ComponentRegistry);
    }

    [Fact]
    public void ConfigureTenant_AfterDisposal()
    {
        var builder = new ContainerBuilder();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.Dispose();
        Assert.Throws<ObjectDisposedException>(() => mtc.ConfigureTenant("tenant1", _ => { }));
    }

    [Fact]
    public void ConfigureTenant_AlreadyConfigured()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().As<IStubDependency1>();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>());
        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency2Impl2>().As<IStubDependency2>()));
    }

    [Fact]
    public void ConfigureTenant_DefaultTenantAlreadyConfigured()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<StubDependency1Impl1>().As<IStubDependency1>();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant(null, b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>());
        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant(null, b => b.RegisterType<StubDependency2Impl2>().As<IStubDependency2>()));
    }

    [Fact]
    public void ConfigureTenant_NullConfiguration()
    {
        var builder = new ContainerBuilder();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        Assert.Throws<ArgumentNullException>(() => mtc.ConfigureTenant("tenant1", null!));
    }

    [Fact]
    public void ConfigureTenant_ScopeExistsAfterClearTenants()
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

        // contextual tenant is still "tenant1"; this will force creation of container-configured tenant
        mtc.Resolve<IStubDependency1>();
        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces()));

        // contextual tenant is still "tenant2"; this will force creation of container-configured tenant
        strategy.TenantId = "tenant2";
        mtc.Resolve<IStubDependency1>();
        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces()));

        // contextual tenant is still "tenant3"; this will force creation of container-configured tenant
        strategy.TenantId = "tenant3";
        mtc.Resolve<IStubDependency1>();
        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces()));
    }

    [Fact]
    public async Task ConfigureTenant_ScopeExistsAfterClearTenantsAsync()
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

        // contextual tenant is still "tenant1"; this will force creation of container-configured tenant
        mtc.Resolve<IStubDependency1>();
        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces()));

        // contextual tenant is still "tenant2"; this will force creation of container-configured tenant
        strategy.TenantId = "tenant2";
        mtc.Resolve<IStubDependency1>();
        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces()));

        // contextual tenant is still "tenant3"; this will force creation of container-configured tenant
        strategy.TenantId = "tenant3";
        mtc.Resolve<IStubDependency1>();
        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces()));
    }

    [Fact]
    public void ConfigureTenant_ScopeExistsAfterRemoveTenant()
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

        // contextual tenant is still "tenant1"; this will force creation of container-configured tenant
        mtc.Resolve<IStubDependency1>();

        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces()));
    }

    [Fact]
    public async Task ConfigureTenant_ScopeExistsAfterRemoveTenantAsync()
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

        // contextual tenant is still "tenant1"; this will force creation of container-configured tenant
        mtc.Resolve<IStubDependency1>();

        Assert.Throws<InvalidOperationException>(() => mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces()));
    }

    [Fact]
    public void Ctor_NullApplicationContainer()
    {
        Assert.Throws<ArgumentNullException>(() => new MultitenantContainer(new StubTenantIdentificationStrategy(), null!));
    }

    [Fact]
    public void Ctor_NullTenantIdentificationStrategy()
    {
        Assert.Throws<ArgumentNullException>(() => new MultitenantContainer(null!, new ContainerBuilder().Build()));
    }

    [Fact]
    public void Ctor_ValidArguments()
    {
        var container = new ContainerBuilder().Build();
        var strategy = new StubTenantIdentificationStrategy();
        using var mtc = new MultitenantContainer(strategy, container);
        Assert.Same(container, mtc.ApplicationContainer);
        Assert.Same(strategy, mtc.TenantIdentificationStrategy);
    }

    [Fact]
    public void CurrentScopeEnding_RemoveTenant()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().As<IStubDependency1>());

        Assert.Raises<LifetimeScopeEndingEventArgs>(
            e => mtc.CurrentScopeEnding += e,
            e => mtc.CurrentScopeEnding -= e,
            () => mtc.RemoveTenant("tenant1"));
    }

    [Fact]
    public void DiagnosticSource_ApplicationContainer()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };

        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());

        Assert.NotNull(mtc.DiagnosticSource);
    }

    [Fact]
    public void Disposer_CurrentTenantScope()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        var scope = mtc.GetCurrentTenantScope();
        Assert.Same(scope.Disposer, mtc.Disposer);
    }

    [Fact]
    public void GetCurrentTenantScope_TenantIdChanges()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        var tenant1a = mtc.GetCurrentTenantScope();
        strategy.TenantId = "tenant2";
        var tenant2 = mtc.GetCurrentTenantScope();
        strategy.TenantId = "tenant1";
        var tenant1b = mtc.GetCurrentTenantScope();
        Assert.Same(tenant1a, tenant1b);
        Assert.NotSame(tenant1a, tenant2);
    }

    [Fact]
    public void GetCurrentTenantScope_TenantIdentified()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        var current = mtc.GetCurrentTenantScope();
        var tenant = mtc.GetTenantScope("tenant1");
        Assert.Same(tenant, current);
    }

    [Fact]
    public void GetCurrentTenantScope_TenantNotIdentified()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
            IdentificationSuccess = false,
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        var current = mtc.GetCurrentTenantScope();
        var tenant = mtc.GetTenantScope(null);
        Assert.Same(tenant, current);
    }

    [Fact]
    public void GetTenantScope_ConfiguredTenant()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>());
        var scope = mtc.GetTenantScope("tenant1");
        Assert.NotNull(scope);
        Assert.NotSame(mtc.ApplicationContainer, scope);
    }

    [Fact]
    public void GetTenantScope_NullTenantId()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        var scope = mtc.GetTenantScope(null);
        Assert.NotNull(scope);
        Assert.NotSame(mtc.ApplicationContainer, scope);
    }

    [Fact]
    public void GetTenantScope_RepeatedRetrieval()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().As<IStubDependency1>());
        var scope1 = mtc.GetTenantScope("tenant1");
        var scope2 = mtc.GetTenantScope("tenant1");
        Assert.Same(scope1, scope2);
    }

    [Fact]
    public void GetTenantScope_UnconfiguredTenant()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        var scope = mtc.GetTenantScope("tenant1");
        Assert.NotNull(scope);
        Assert.NotSame(mtc.ApplicationContainer, scope);
    }

    [Fact]
    public void GetTenants_MultipleTenantsConfigured()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant(null, b => b.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant2", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces());
        mtc.ConfigureTenant("tenant3", b => b.RegisterType<StubDependency1Impl3>().AsImplementedInterfaces());

        var registeredTenants = mtc.GetTenants().ToList();
        Assert.Equal(4, registeredTenants.Count);

        foreach (var tenantId in registeredTenants)
        {
            var scope = mtc.GetTenantScope(tenantId);
            Assert.NotNull(scope);
        }
    }

    [Fact]
    public async Task ReconfigureTenantAsync_AfterDisposal()
    {
        var builder = new ContainerBuilder();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, builder.Build());
        await mtc.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await mtc.ReconfigureTenantAsync("tenant1", _ => { }));
    }

    [Fact]
    public async Task ReconfigureTenantAsync_NullConfiguration()
    {
        var builder = new ContainerBuilder();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        await using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces().SingleInstance());

        await Assert.ThrowsAsync<ArgumentNullException>(async () => await mtc.ReconfigureTenantAsync("tenant1", null!));
    }

    [Fact]
    public void ReconfigureTenant_AfterDisposal()
    {
        var builder = new ContainerBuilder();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.Dispose();
        Assert.Throws<ObjectDisposedException>(() => mtc.ReconfigureTenant("tenant1", _ => { }));
    }

    [Fact]
    public void ReconfigureTenant_NullConfiguration()
    {
        var builder = new ContainerBuilder();
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, builder.Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl2>().AsImplementedInterfaces().SingleInstance());

        Assert.Throws<ArgumentNullException>(() => mtc.ReconfigureTenant("tenant1", null!));
    }

    [Fact]
    public void ResolveOperationBeginning_ResolveInTenantScope()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => b.RegisterType<StubDependency1Impl1>().As<IStubDependency1>());

        Assert.Raises<ResolveOperationBeginningEventArgs>(
            e => mtc.ResolveOperationBeginning += e,
            e => mtc.ResolveOperationBeginning -= e,
            () => mtc.GetTenantScope("tenant1").Resolve<IStubDependency1>());
    }

    [Fact]
    public void Tag_CurrentTenantScope()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        var scope = mtc.GetCurrentTenantScope();
        Assert.Same(scope.Tag, mtc.Tag);
    }

    [Fact]
    public void TenantIsConfigured_Configured()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.ConfigureTenant("tenant1", b => { });

        Assert.True(mtc.TenantIsConfigured("tenant1"));
    }

    [Fact]
    public void TenantIsConfigured_NotConfigured()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());

        Assert.False(mtc.TenantIsConfigured("tenant1"));
    }

    [Fact]
    public void TenantIsConfigured_ScopeRetrieved()
    {
        var strategy = new StubTenantIdentificationStrategy()
        {
            TenantId = "tenant1",
        };
        using var mtc = new MultitenantContainer(strategy, new ContainerBuilder().Build());
        mtc.GetTenantScope("tenant1");

        Assert.True(mtc.TenantIsConfigured("tenant1"));
    }
}
