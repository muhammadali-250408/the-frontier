using System;
using NUnit.Framework;

namespace Frontier.Core.Tests
{
    public class ServiceRegistryTests
    {
        private interface IFoo { int Value { get; } }
        private interface IBar { }
        private sealed class Foo : IFoo { public int Value { get; set; } }

        private ServiceRegistry _registry;

        [SetUp]
        public void SetUp() => _registry = new ServiceRegistry();

        [Test]
        public void RegisterThenGet_ReturnsSameInstance()
        {
            var foo = new Foo { Value = 7 };
            _registry.Register<IFoo>(foo);

            Assert.AreSame(foo, _registry.Get<IFoo>());
            Assert.IsTrue(_registry.IsRegistered<IFoo>());
            Assert.IsTrue(_registry.IsRegistered(typeof(IFoo)));
        }

        [Test]
        public void Get_IsKeyedByInterface_NotConcreteType()
        {
            _registry.Register<IFoo>(new Foo());
            Assert.IsFalse(_registry.IsRegistered<Foo>());
        }

        [Test]
        public void Get_Missing_ThrowsHelpfulException()
        {
            var ex = Assert.Throws<ServiceNotFoundException>(() => _registry.Get<IBar>());
            Assert.AreEqual(typeof(IBar), ex.ServiceType);
            StringAssert.Contains("IBar", ex.Message);
        }

        [Test]
        public void TryGet_Missing_ReturnsFalseAndNull()
        {
            Assert.IsFalse(_registry.TryGet<IFoo>(out var foo));
            Assert.IsNull(foo);
        }

        [Test]
        public void Register_Twice_Throws_ButReplaceSwaps()
        {
            _registry.Register<IFoo>(new Foo { Value = 1 });
            Assert.Throws<InvalidOperationException>(() => _registry.Register<IFoo>(new Foo { Value = 2 }));

            _registry.Replace<IFoo>(new Foo { Value = 3 });
            Assert.AreEqual(3, _registry.Get<IFoo>().Value);
        }

        [Test]
        public void Register_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _registry.Register<IFoo>(null));
            Assert.Throws<ArgumentNullException>(() => _registry.Replace<IFoo>(null));
        }

        [Test]
        public void Unregister_WithExpected_OnlyRemovesThatInstance()
        {
            var a = new Foo();
            var b = new Foo();
            _registry.Register<IFoo>(a);

            Assert.IsFalse(_registry.Unregister<IFoo>(b));
            Assert.IsTrue(_registry.IsRegistered<IFoo>());
            Assert.IsTrue(_registry.Unregister<IFoo>(a));
            Assert.IsFalse(_registry.IsRegistered<IFoo>());
            Assert.IsFalse(_registry.Unregister<IFoo>());
        }

        [Test]
        public void Clear_RemovesAll()
        {
            _registry.Register<IFoo>(new Foo());
            _registry.Clear();
            Assert.AreEqual(0, _registry.Count);
        }
    }

    public class ServicesFacadeTests
    {
        private interface IFoo { }
        private sealed class Foo : IFoo { }
        private struct Ping : IGameEvent { }

        private IDisposable _scope;

        [SetUp]
        public void SetUp() => _scope = Services.Push();

        [TearDown]
        public void TearDown() => _scope.Dispose();

        [Test]
        public void Install_RegistersEventBusAsService()
        {
            Assert.AreSame(Services.Events, Services.Get<IEventBus>());
        }

        [Test]
        public void Facade_ForwardsToActiveRegistry()
        {
            var foo = new Foo();
            Services.Register<IFoo>(foo);

            Assert.AreSame(foo, Services.Registry.Get<IFoo>());
            Assert.IsTrue(Services.TryGet<IFoo>(out var found));
            Assert.AreSame(foo, found);
            Assert.IsTrue(Services.Unregister<IFoo>(foo));
        }

        [Test]
        public void Push_IsolatesAndRestoresPreviousState()
        {
            var outerFoo = new Foo();
            Services.Register<IFoo>(outerFoo);
            var outerEvents = Services.Events;

            using (Services.Push())
            {
                Assert.IsFalse(Services.TryGet<IFoo>(out _));
                Assert.AreNotSame(outerEvents, Services.Events);
            }

            Assert.AreSame(outerFoo, Services.Get<IFoo>());
            Assert.AreSame(outerEvents, Services.Events);
        }

        [Test]
        public void Push_AcceptsGivenInstances()
        {
            var registry = new ServiceRegistry();
            var bus = new EventBus();
            using (Services.Push(registry, bus))
            {
                Assert.AreSame(registry, Services.Registry);
                Assert.AreSame(bus, Services.Events);
                Assert.AreSame(bus, registry.Get<IEventBus>());
            }
        }

        [Test]
        public void Events_PublishThroughFacade()
        {
            int count = 0;
            Services.Events.Subscribe<Ping>(_ => count++);
            Services.Events.Publish(new Ping());
            Assert.AreEqual(1, count);
        }
    }
}
