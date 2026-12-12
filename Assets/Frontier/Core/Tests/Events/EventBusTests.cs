using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Frontier.Core.Tests
{
    public class EventBusTests
    {
        private struct Ping : IGameEvent { public int Value; }
        private struct Pong : IGameEvent { public int Value; }

        private List<Exception> _errors;
        private EventBus _bus;

        [SetUp]
        public void SetUp()
        {
            _errors = new List<Exception>();
            _bus = new EventBus(_errors.Add);
        }

        [Test]
        public void Publish_WithNoSubscribers_DoesNothing()
        {
            Assert.DoesNotThrow(() => _bus.Publish(new Ping { Value = 1 }));
            Assert.AreEqual(0, _bus.SubscriberCount<Ping>());
        }

        [Test]
        public void Publish_DeliversPayload_OnlyToMatchingType()
        {
            int ping = 0, pong = 0;
            _bus.Subscribe<Ping>(e => ping += e.Value);
            _bus.Subscribe<Pong>(e => pong += e.Value);

            _bus.Publish(new Ping { Value = 5 });

            Assert.AreEqual(5, ping);
            Assert.AreEqual(0, pong);
        }

        [Test]
        public void Handlers_RunInOrderThenSubscriptionOrder()
        {
            var calls = new List<string>();
            _bus.Subscribe<Ping>(_ => calls.Add("a0"));
            _bus.Subscribe<Ping>(_ => calls.Add("late"), order: 10);
            _bus.Subscribe<Ping>(_ => calls.Add("early"), order: -10);
            _bus.Subscribe<Ping>(_ => calls.Add("b0"));

            _bus.Publish(new Ping());

            CollectionAssert.AreEqual(new[] { "early", "a0", "b0", "late" }, calls);
        }

        [Test]
        public void DisposingToken_Unsubscribes_AndIsIdempotent()
        {
            int count = 0;
            var token = _bus.Subscribe<Ping>(_ => count++);
            token.Dispose();
            token.Dispose();

            _bus.Publish(new Ping());

            Assert.AreEqual(0, count);
            Assert.AreEqual(0, _bus.SubscriberCount<Ping>());
        }

        [Test]
        public void Unsubscribe_ByHandler_Works()
        {
            int count = 0;
            Action<Ping> handler = _ => count++;
            _bus.Subscribe(handler);

            Assert.IsTrue(_bus.Unsubscribe(handler));
            Assert.IsFalse(_bus.Unsubscribe(handler));
            _bus.Publish(new Ping());
            Assert.AreEqual(0, count);
        }

        [Test]
        public void SameHandlerSubscribedTwice_RunsTwice_AndEachTokenRemovesOne()
        {
            int count = 0;
            Action<Ping> handler = _ => count++;
            var t1 = _bus.Subscribe(handler);
            _bus.Subscribe(handler);

            _bus.Publish(new Ping());
            Assert.AreEqual(2, count);

            t1.Dispose();
            _bus.Publish(new Ping());
            Assert.AreEqual(3, count);
        }

        [Test]
        public void ThrowingHandler_IsReported_AndOthersStillRun()
        {
            int after = 0;
            _bus.Subscribe<Ping>(_ => throw new InvalidOperationException("boom"));
            _bus.Subscribe<Ping>(_ => after++);

            _bus.Publish(new Ping());

            Assert.AreEqual(1, after);
            Assert.AreEqual(1, _errors.Count);
            Assert.AreEqual("boom", _errors[0].Message);
        }

        [Test]
        public void UnsubscribingLaterHandler_DuringPublish_SkipsIt()
        {
            int second = 0;
            IDisposable secondToken = null;
            _bus.Subscribe<Ping>(_ => secondToken.Dispose());
            secondToken = _bus.Subscribe<Ping>(_ => second++);

            _bus.Publish(new Ping());
            _bus.Publish(new Ping());

            Assert.AreEqual(0, second);
            Assert.IsEmpty(_errors);
        }

        [Test]
        public void UnsubscribingSelf_DuringPublish_IsSafe()
        {
            int count = 0;
            IDisposable token = null;
            token = _bus.Subscribe<Ping>(_ => { count++; token.Dispose(); });
            _bus.Subscribe<Ping>(_ => count++);

            _bus.Publish(new Ping());
            _bus.Publish(new Ping());

            Assert.AreEqual(3, count);
        }

        [Test]
        public void SubscribingDuringPublish_TakesEffectNextPublish()
        {
            int added = 0;
            bool subscribed = false;
            _bus.Subscribe<Ping>(_ =>
            {
                if (subscribed) return;
                subscribed = true;
                _bus.Subscribe<Ping>(__ => added++);
            });

            _bus.Publish(new Ping());
            Assert.AreEqual(0, added);

            _bus.Publish(new Ping());
            Assert.AreEqual(1, added);
        }

        [Test]
        public void NestedPublish_IsDeliveredImmediately()
        {
            var calls = new List<string>();
            _bus.Subscribe<Ping>(_ => { calls.Add("ping"); _bus.Publish(new Pong()); calls.Add("ping-end"); });
            _bus.Subscribe<Pong>(_ => calls.Add("pong"));

            _bus.Publish(new Ping());

            CollectionAssert.AreEqual(new[] { "ping", "pong", "ping-end" }, calls);
        }

        [Test]
        public void NestedPublishOfSameType_WithChangesInside_KeepsOuterSnapshotStable()
        {
            var calls = new List<string>();
            int depth = 0;
            _bus.Subscribe<Ping>(e =>
            {
                calls.Add("A" + e.Value);
                if (depth++ == 0)
                {
                    _bus.Publish(new Ping { Value = 2 });
                    _bus.Subscribe<Ping>(x => calls.Add("C" + x.Value));
                }
            });
            _bus.Subscribe<Ping>(e => calls.Add("B" + e.Value));

            _bus.Publish(new Ping { Value = 1 });

            CollectionAssert.AreEqual(new[] { "A1", "A2", "B2", "B1" }, calls);
            Assert.AreEqual(3, _bus.SubscriberCount<Ping>());
        }

        [Test]
        public void RunawayRecursion_IsStopped()
        {
            _bus.Subscribe<Ping>(e => _bus.Publish(e));

            _bus.Publish(new Ping());

            // The innermost publish throws; each level's handler exception is reported, then unwinds.
            Assert.IsNotEmpty(_errors);
            Assert.IsInstanceOf<InvalidOperationException>(_errors[0]);
        }

        [Test]
        public void Clear_RemovesEverything_AndOldTokensAreHarmless()
        {
            int count = 0;
            var token = _bus.Subscribe<Ping>(_ => count++);
            _bus.Subscribe<Pong>(_ => count++);

            _bus.Clear();
            token.Dispose();
            _bus.Publish(new Ping());
            _bus.Publish(new Pong());

            Assert.AreEqual(0, count);
            Assert.AreEqual(0, _bus.SubscriberCount<Ping>());
        }

        [Test]
        public void Subscribe_NullHandler_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _bus.Subscribe<Ping>(null));
        }

        [Test]
        public void EventSubscriptions_DisposesAllTokens_AndCanBeReused()
        {
            int count = 0;
            var subs = new EventSubscriptions();
            subs.Add(_bus.Subscribe<Ping>(_ => count++));
            subs.Add(_bus.Subscribe<Pong>(_ => count++));
            subs.Add(null);
            Assert.AreEqual(2, subs.Count);

            subs.Dispose();
            _bus.Publish(new Ping());
            _bus.Publish(new Pong());
            Assert.AreEqual(0, count);
            Assert.AreEqual(0, subs.Count);

            subs.Add(_bus.Subscribe<Ping>(_ => count++));
            _bus.Publish(new Ping());
            Assert.AreEqual(1, count);
        }
    }
}
