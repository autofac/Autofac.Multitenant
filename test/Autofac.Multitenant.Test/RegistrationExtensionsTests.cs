// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Builder;
using Autofac.Multitenant.Test.Stubs;

namespace Autofac.Multitenant.Test;

public class RegistrationExtensionsTests
{
    [Fact]
    public void InstancePerTenant_NullRegistration()
    {
        IRegistrationBuilder<StubDependency1Impl1, ConcreteReflectionActivatorData, SingleRegistrationStyle> registration = null!;
        Assert.Throws<ArgumentNullException>(() => registration.InstancePerTenant());
    }
}
