using System;

namespace Baristack.Core.Puzzle
{
    /// <summary>
    /// A single cup holding up to <see cref="Capacity"/> drink layers (bottom → top).
    /// Drink id 0 means empty; layers use 1..n.
    /// </summary>
    public sealed class Cup
    {
        private readonly byte[] _layers;
        private int _count;

        /// <summary>Creates an empty cup with the given capacity.</summary>
        public Cup(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _layers = new byte[capacity];
            _count = 0;
        }

        /// <summary>Creates a cup from bottom→top layers (length ≤ capacity; trailing unused slots are empty).</summary>
        public Cup(int capacity, byte[] layersBottomToTop)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            if (layersBottomToTop == null)
            {
                throw new ArgumentNullException(nameof(layersBottomToTop));
            }

            if (layersBottomToTop.Length > capacity)
            {
                throw new ArgumentException("Too many layers for capacity.", nameof(layersBottomToTop));
            }

            _layers = new byte[capacity];
            for (var i = 0; i < layersBottomToTop.Length; i++)
            {
                var drink = layersBottomToTop[i];
                if (drink == 0)
                {
                    throw new ArgumentException("Layer drink id cannot be 0.", nameof(layersBottomToTop));
                }

                _layers[i] = drink;
            }

            _count = layersBottomToTop.Length;
        }

        /// <summary>Maximum layers this cup can hold.</summary>
        public int Capacity => _layers.Length;

        /// <summary>Number of filled layers.</summary>
        public int Count => _count;

        /// <summary>Top drink id, or 0 when empty.</summary>
        public byte Top => _count == 0 ? (byte)0 : _layers[_count - 1];

        /// <summary>True when there are no layers.</summary>
        public bool IsEmpty => _count == 0;

        /// <summary>True when <see cref="Count"/> equals <see cref="Capacity"/>.</summary>
        public bool IsFull => _count == _layers.Length;

        /// <summary>True when full and every layer is the same drink.</summary>
        public bool IsComplete
        {
            get
            {
                if (!IsFull)
                {
                    return false;
                }

                var drink = _layers[0];
                for (var i = 1; i < _count; i++)
                {
                    if (_layers[i] != drink)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        internal uint PackLayers()
        {
            uint signature = 0;
            for (var layer = 0; layer < _count; layer++)
            {
                signature |= (uint)_layers[layer] << (layer * 8);
            }

            return signature;
        }

        /// <summary>Free slots remaining.</summary>
        public int FreeSpace => _layers.Length - _count;

        /// <summary>How many contiguous top layers share the same drink (0 if empty).</summary>
        public int ContiguousTopCount()
        {
            if (_count == 0)
            {
                return 0;
            }

            var drink = _layers[_count - 1];
            var n = 1;
            for (var i = _count - 2; i >= 0; i--)
            {
                if (_layers[i] != drink)
                {
                    break;
                }

                n++;
            }

            return n;
        }

        /// <summary>Copies bottom→top filled layers into <paramref name="destination"/>; returns count.</summary>
        public int CopyLayersTo(byte[] destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (destination.Length < _count)
            {
                throw new ArgumentException("Destination too small.", nameof(destination));
            }

            for (var i = 0; i < _count; i++)
            {
                destination[i] = _layers[i];
            }

            return _count;
        }

        /// <summary>Layer at index from the bottom (0 = bottom). Throws if out of range.</summary>
        public byte LayerAt(int indexFromBottom)
        {
            if (indexFromBottom < 0 || indexFromBottom >= _count)
            {
                throw new ArgumentOutOfRangeException(nameof(indexFromBottom));
            }

            return _layers[indexFromBottom];
        }

        /// <summary>Deep copy.</summary>
        public Cup Clone()
        {
            var clone = new Cup(_layers.Length);
            for (var i = 0; i < _count; i++)
            {
                clone._layers[i] = _layers[i];
            }

            clone._count = _count;
            return clone;
        }

        /// <summary>True when layer counts and drink ids match exactly.</summary>
        public bool LayersEqual(Cup other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            if (_count != other._count || _layers.Length != other._layers.Length)
            {
                return false;
            }

            for (var i = 0; i < _count; i++)
            {
                if (_layers[i] != other._layers[i])
                {
                    return false;
                }
            }

            return true;
        }

        internal void Push(byte drink, int amount)
        {
            if (drink == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(drink));
            }

            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (_count + amount > _layers.Length)
            {
                throw new InvalidOperationException("Cup does not have enough free space.");
            }

            for (var i = 0; i < amount; i++)
            {
                _layers[_count++] = drink;
            }
        }

        internal void Pop(byte drink, int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (amount > _count)
            {
                throw new InvalidOperationException("Cup does not have enough layers to pop.");
            }

            for (var i = 0; i < amount; i++)
            {
                if (_layers[_count - 1] != drink)
                {
                    throw new InvalidOperationException("Top layers do not match drink.");
                }

                _layers[--_count] = 0;
            }
        }
    }
}
