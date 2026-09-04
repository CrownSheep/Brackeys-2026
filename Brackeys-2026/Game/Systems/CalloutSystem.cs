using System;
using System.Collections.Generic;
using System.Linq;
using Brackeys_2026.Entities;
using Microsoft.Xna.Framework;

namespace Brackeys_2026.Systems;

public class CalloutSystem
    {
        private readonly List<Patient> _queue;
        private readonly Vector2 _doorsPosition;
 
        private float _timer;
        private readonly float _intervalSeconds;
 
        private Patient _currentlyWalking;
        private float _walkTimeElapsed;
        private const float WalkTimeoutSeconds = 8f;
 
        public event Action<Patient> PatientCalled;
        public event Action<Patient> PatientClearedAndReturned;
        public event Action<Patient> CarrierReachedDoors;
 
        public CalloutSystem(List<Patient> allPatients, Vector2 doorsPosition, Random random, float intervalSeconds = 30f)
        {
            _doorsPosition = doorsPosition;
            _intervalSeconds = intervalSeconds;
            _queue = BuildFairQueue(allPatients, random);
        }
 
        /// <summary>
        /// Shuffles patients into a callout order, then guarantees the carrier
        /// isn't in slot 0 or 1 by swapping them further back if needed.
        /// </summary>
        private List<Patient> BuildFairQueue(List<Patient> patients, Random random)
        {
            var queue = patients.OrderBy(_ => random.Next()).ToList();
 
            int carrierIndex = queue.FindIndex(p => p.IsCarrier);
            if (carrierIndex >= 0 && carrierIndex < 2 && queue.Count > 2)
            {
                int swapWith = random.Next(2, queue.Count);
                (queue[carrierIndex], queue[swapWith]) = (queue[swapWith], queue[carrierIndex]);
            }
 
            return queue;
        }
 
        public void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
 
            if (_currentlyWalking != null)
            {
                UpdateWalkingPatient(dt);
                return;
            }
 
            _timer += dt;
            if (_timer >= _intervalSeconds && _queue.Count > 0)
            {
                _timer = 0f;
                CallNextPatient();
            }
        }
 
        private void CallNextPatient()
        {
            _currentlyWalking = _queue[0];
            _queue.RemoveAt(0);
            _currentlyWalking.SendToDoors(_doorsPosition);
            PatientCalled?.Invoke(_currentlyWalking);
        }
 
        private void UpdateWalkingPatient(float dt)
        {
            _walkTimeElapsed += dt;
 
            bool arrived = Vector2.Distance(_currentlyWalking.Position, _doorsPosition) < 4f;
            bool timedOut = _walkTimeElapsed > WalkTimeoutSeconds;
 
            if (arrived || timedOut)
            {
                _walkTimeElapsed = 0f;
                ResolveArrival(_currentlyWalking);
                _currentlyWalking = null;
            }
        }
 
        private void ResolveArrival(Patient patient)
        {
            if (patient.IsCarrier && !patient.IsCured)
            {
                CarrierReachedDoors?.Invoke(patient);
                return;
            }
 
            patient.ReturnToSeat();
            PatientClearedAndReturned?.Invoke(patient);
        }
    }