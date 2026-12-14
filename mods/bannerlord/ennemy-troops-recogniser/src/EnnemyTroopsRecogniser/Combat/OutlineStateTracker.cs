using System;
using System.Collections.Generic;

namespace EnnemyTroopsRecogniser.Combat
{
	internal sealed class OutlineStateTracker<T> where T : class
	{
		private Dictionary<T, int> _current = new Dictionary<T, int>(128);
		private Dictionary<T, int> _wanted = new Dictionary<T, int>(128);
		private readonly List<T> _scratch = new List<T>(128);

		internal int Count => _current.Count;

		internal void Begin()
		{
			_wanted.Clear();
		}

		internal void Want(T item, int kind)
		{
			if (item != null)
			{
				_wanted[item] = kind;
			}
		}

		internal void Commit(Action<T, int> turnOn, Action<T> turnOff)
		{
			foreach (KeyValuePair<T, int> pair in _current)
			{
				if (!_wanted.ContainsKey(pair.Key))
				{
					turnOff(pair.Key);
				}
			}

			foreach (KeyValuePair<T, int> pair in _wanted)
			{
				if (!_current.TryGetValue(pair.Key, out int previous) || previous != pair.Value)
				{
					turnOn(pair.Key, pair.Value);
				}
			}

			Dictionary<T, int> swap = _current;
			_current = _wanted;
			_wanted = swap;
			_wanted.Clear();
		}

		internal bool Remove(T item)
		{
			return item != null && _current.Remove(item);
		}

		internal int ClearAll(Action<T> turnOff)
		{
			_scratch.Clear();
			foreach (KeyValuePair<T, int> pair in _current)
			{
				_scratch.Add(pair.Key);
			}

			_current.Clear();
			_wanted.Clear();

			for (int i = 0; i < _scratch.Count; i++)
			{
				turnOff(_scratch[i]);
			}

			int count = _scratch.Count;
			_scratch.Clear();
			return count;
		}
	}
}
