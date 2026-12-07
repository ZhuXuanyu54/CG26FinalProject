using System;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public sealed class TwoReceiverGoal : MonoBehaviour
    {
        private RayPropagationSystem _propagationSystem;
        private LightReceiver[] _requiredReceivers = Array.Empty<LightReceiver>();
        private Transform _door;
        private Vector3 _closedDoorPosition;
        private Vector3 _openDoorPosition;
        private float _twoStarThreshold = 1.0f;
        private float _threeStarThreshold = 1.2f;

        public event Action<bool> SolvedChanged;

        public bool IsSolved { get; private set; }
        public int CurrentStars { get; private set; }
        public float TotalReceivedIntensity { get; private set; }
        public float TwoStarThreshold => _twoStarThreshold;
        public float ThreeStarThreshold => _threeStarThreshold;

        public void Configure(
            RayPropagationSystem propagationSystem,
            LightReceiver[] requiredReceivers,
            Transform door,
            float openHeight,
            float twoStarTotal = 0f,
            float threeStarTotal = 0f)
        {
            Unsubscribe();

            _propagationSystem = propagationSystem;
            _requiredReceivers = requiredReceivers ?? Array.Empty<LightReceiver>();
            _door = door;

            float baseThresholdSum = 0f;
            for (int i = 0; i < _requiredReceivers.Length; i++)
            {
                if (_requiredReceivers[i] != null)
                {
                    baseThresholdSum += _requiredReceivers[i].ActivationThreshold;
                }
            }

            _twoStarThreshold = twoStarTotal > 0f ? twoStarTotal : baseThresholdSum * 1.04f;
            _threeStarThreshold = threeStarTotal > 0f ? threeStarTotal : baseThresholdSum * 1.09f;

            if (_door != null)
            {
                _closedDoorPosition = _door.localPosition;
                _openDoorPosition = _closedDoorPosition + Vector3.up * openHeight;
            }

            Subscribe();
            EvaluateGoal();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (_door == null)
            {
                return;
            }

            Vector3 target = IsSolved ? _openDoorPosition : _closedDoorPosition;
            _door.localPosition = Vector3.MoveTowards(_door.localPosition, target, 4.2f * Time.deltaTime);
        }

        private void Subscribe()
        {
            if (_propagationSystem != null)
            {
                _propagationSystem.TraceFrameCompleted -= EvaluateGoal;
                _propagationSystem.TraceFrameCompleted += EvaluateGoal;
            }
        }

        private void Unsubscribe()
        {
            if (_propagationSystem != null)
            {
                _propagationSystem.TraceFrameCompleted -= EvaluateGoal;
            }
        }

        private void EvaluateGoal()
        {
            bool solved = _requiredReceivers.Length > 0 &&
                          (_propagationSystem == null || !_propagationSystem.AnyHazardTriggered);
            float total = 0f;

            for (int index = 0; index < _requiredReceivers.Length; index++)
            {
                LightReceiver receiver = _requiredReceivers[index];
                if (receiver == null)
                {
                    solved = false;
                    continue;
                }

                total += receiver.ReceivedIntensity;
                if (!receiver.IsLit)
                {
                    solved = false;
                }
            }

            TotalReceivedIntensity = total;
            if (!solved)
            {
                CurrentStars = 0;
            }
            else if (total >= _threeStarThreshold)
            {
                CurrentStars = 3;
            }
            else if (total >= _twoStarThreshold)
            {
                CurrentStars = 2;
            }
            else
            {
                CurrentStars = 1;
            }

            if (solved == IsSolved)
            {
                return;
            }

            IsSolved = solved;
            SolvedChanged?.Invoke(IsSolved);
        }
    }
}
