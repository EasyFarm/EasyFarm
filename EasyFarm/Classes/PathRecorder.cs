// ///////////////////////////////////////////////////////////////////
// This file is a part of EasyFarm for Final Fantasy XI
// Copyright (C) 2013-2017 Mykezero
// 
// EasyFarm is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
// 
// EasyFarm is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// If not, see <http://www.gnu.org/licenses/>.
// ///////////////////////////////////////////////////////////////////
using MemoryAPI;
using System;
using System.Threading;
using MemoryAPI.Navigation;
using Timer = System.Timers.Timer;

namespace EasyFarm.Classes
{
    /// <summary>
    /// Class for dealing with a character's path. 
    /// </summary>
    public class PathRecorder
    {
        /// <summary>
        /// Callback for handling position added. 
        /// </summary>
        /// <param name="recorder">The recorder that read the position.</param>
        /// <param name="position"></param>
        public delegate void PositionAdded(PathRecorder recorder, Position position);

        /// <summary>
        /// Fired when a position is recorded, on a background thread. Handlers must not wait for the
        /// UI thread, which may itself be waiting in <see cref="Stop"/>.
        /// </summary>
        public event PositionAdded OnPositionAdded;

        /// <summary>
        ///     Recorder to record new waypoints into our path.
        /// </summary>
        private readonly Timer _recorder;

        /// <summary>
        ///     Used by the recorder to avoid duplicate, successive waypoints.
        ///     (Identicle waypoints are allowed, just not in succession.)
        /// </summary>
        private Position _lastPosition;

        /// <summary>
        /// The memory source to retrieve the character's position from. 
        /// </summary>
        private readonly IMemoryAPI _memory;

        /// <summary>
        /// Held while a position is read and reported.
        /// </summary>
        private readonly object _tickLock = new object();

        private volatile bool _isRecording;

        /// <summary>
        /// Create a new <see cref="PathRecorder"/> with saving and 
        /// loading features. 
        /// </summary>
        /// <param name="memory"></param>
        public PathRecorder(IMemoryAPI memory)
        {
            _memory = memory;
            _recorder = new Timer(1000);
            _recorder.Elapsed += RouteRecorder_Tick;
        }

        /// <summary>
        /// Whether the path recorder is recording the character's path. 
        /// </summary>
        public bool IsRecording
        {
            get { return _isRecording; }
        }

        /// <summary>
        /// How long <see cref="Stop"/> waits for a position that is being read.
        /// </summary>
        public TimeSpan StopTimeout { get; set; } = TimeSpan.FromSeconds(10);

        /// <summary>
        /// The recording interval. 
        /// </summary>
        public double Interval
        {
            get { return _recorder.Interval; }
            set { _recorder.Interval = value; }
        }

        /// <summary>
        /// Starts recording of character's path. 
        /// </summary>
        public void Start()
        {
            _isRecording = true;
            _recorder.Start();
        }

        /// <summary>
        /// Stops recording of character's path and waits for a position that is being read.
        /// </summary>
        /// <returns>
        /// True when the game is no longer being read; false when a read did not end in time.
        /// </returns>
        public bool Stop()
        {
            _isRecording = false;
            _recorder.Stop();

            // Stopping the timer does not end a tick that has already begun.
            if (!Monitor.TryEnter(_tickLock, StopTimeout)) return false;
            Monitor.Exit(_tickLock);
            return true;
        }

        /// <summary>
        ///     Records a new path for the player to travel.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void RouteRecorder_Tick(object sender, EventArgs e)
        {
            // The previous tick is still reading.
            if (!Monitor.TryEnter(_tickLock)) return;

            try
            {
                // The timer can still deliver a tick after it was stopped.
                if (!_isRecording) return;

                // Add a new waypoint only when we are not standing at 
                // our last position. 
                var pos = _memory.Player.Position;

                Position position = new Position()
                {
                    H = pos.H,
                    X = pos.X,
                    Y = pos.Y,
                    Z = pos.Z
                };

                if (!_isRecording) return;

                AddNewPosition(position);
            }
            finally
            {
                Monitor.Exit(_tickLock);
            }
        }

        public void AddNewPosition(Position position)
        {
            // Update the path if we've changed out position. Rotating our heading does not
            // count as the player moving. 
            if (_lastPosition == null ||
                position.X != _lastPosition.X ||
                position.Z != _lastPosition.Z)
            {
                // Fire positon added event. 
                OnPositionAdded?.Invoke(this, position);
                _lastPosition = position;
            }
        }
    }
}