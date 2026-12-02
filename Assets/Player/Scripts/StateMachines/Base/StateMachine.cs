using System;
using System.Collections.Generic;
using Player.Scripts.StateMachines.Base;

namespace Player.StateMachines.Base
{
    /// <summary>
    /// Small deterministic state machine. Transitions are evaluated in the
    /// order they are registered so simultaneous predicates have predictable
    /// priority.
    /// </summary>
    public class StateMachine
    {
        public StateNode CurrentState { get; private set; }

        private readonly Dictionary<Type, StateNode> _nodes = new();
        private readonly List<ITransition> _anyTransitions = new();

        public void Update()
        {
            if (CurrentState?.State == null)
                return;

            var transition = GetTransition();
            if (transition != null)
                ChangeState(transition.To);

            CurrentState?.State?.OnUpdate();
        }

        public void FixedUpdate()
        {
            CurrentState?.State?.OnFixedUpdate();
        }

        public void SetState(IState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            if (!_nodes.TryGetValue(state.GetType(), out var nextState))
            {
                throw new InvalidOperationException(
                    $"State '{state.GetType().Name}' has not been registered. Add it through a transition before setting it.");
            }

            if (ReferenceEquals(CurrentState, nextState))
                return;

            CurrentState?.State?.OnExit();
            CurrentState = nextState;
            CurrentState.State?.OnEnter();
        }

        private void ChangeState(IState state)
        {
            if (state == null || CurrentState == null)
                return;

            if (!_nodes.TryGetValue(state.GetType(), out var nextState))
                return;

            if (ReferenceEquals(nextState, CurrentState))
                return;

            CurrentState.State?.OnExit();
            CurrentState = nextState;
            CurrentState.State?.OnEnter();
        }

        private ITransition GetTransition()
        {
            if (CurrentState == null)
                return null;

            foreach (var transition in _anyTransitions)
            {
                // A matching global transition back to the current state must not
                // prevent state-local transitions (such as landing) from running.
                if (ReferenceEquals(transition.To, CurrentState.State))
                    continue;

                if (transition.Condition.Evaluate())
                    return transition;
            }

            foreach (var transition in CurrentState.Transitions)
            {
                if (ReferenceEquals(transition.To, CurrentState.State))
                    continue;

                if (transition.Condition.Evaluate())
                    return transition;
            }

            return null;
        }

        public void AddTransition(IState from, IState to, IPredicate condition)
        {
            if (from == null)
                throw new ArgumentNullException(nameof(from));
            if (to == null)
                throw new ArgumentNullException(nameof(to));
            if (condition == null)
                throw new ArgumentNullException(nameof(condition));

            GetOrAddNode(from).AddTransition(GetOrAddNode(to).State, condition);
        }

        public void AddAnyTransition(IState to, IPredicate condition)
        {
            if (to == null)
                throw new ArgumentNullException(nameof(to));
            if (condition == null)
                throw new ArgumentNullException(nameof(condition));

            _anyTransitions.Add(new Transition(GetOrAddNode(to).State, condition));
        }

        private StateNode GetOrAddNode(IState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            if (_nodes.TryGetValue(state.GetType(), out var node))
                return node;

            node = new StateNode(state);
            _nodes.Add(state.GetType(), node);
            return node;
        }

        public class StateNode
        {
            public IState State { get; }
            public List<ITransition> Transitions { get; }

            public StateNode(IState state)
            {
                State = state ?? throw new ArgumentNullException(nameof(state));
                Transitions = new List<ITransition>();
            }

            public void AddTransition(IState to, IPredicate condition)
            {
                Transitions.Add(new Transition(to, condition));
            }
        }
    }
}