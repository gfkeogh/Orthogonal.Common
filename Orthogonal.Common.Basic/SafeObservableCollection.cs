using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Orthogonal.Common.Basic
{
	#region CLASS_START
	/// <summary>
	/// <para>
	/// An observable collection specifically designed to contain objects that implement <see cref="INotifyPropertyChanged"/>.
	/// </para>
	/// <para>
	/// As objects are added and removed from the collection, property changed handlers are automatically added and removed from the objects.
	/// As well as raising the standard collection changed event, it also raises the property changed event for any object in the collection
	/// that is changed. The collection effectively aggregates property changed handling for all of its items.
	/// </para>
	/// </summary>
	/// <typeparam name="T">A class type that implements <see cref="INotifyPropertyChanged"/>.</typeparam>
	public class SafeObservableCollection<T> : ObservableCollection<T>, IDisposable, INotifyItemPropertyChanged where T : INotifyPropertyChanged
	{
		public SafeObservableCollection()
			: base()
		{
		}

		public SafeObservableCollection(IEnumerable<T> items)
		{
			AddRange(items);
		}

		public SafeObservableCollection(List<T> items)
		{
			AddRange(items);
		}

		/// <summary>
		/// This event is raised when any of the items in the collection raise the <see cref="INotifyPropertyChanged.PropertyChanged"/> event.
		/// Events from collection items are aggregated and passed to listeners through this event. It allows callers
		/// to listen for change events from all collection items via this single collection-level event.
		/// </summary>
		public event PropertyChangedEventHandler ItemPropertyChanged;

		public void Dispose()
		{
			foreach (var item in Items)
			{
				RemoveWrap(item, "Dispose");
			}
			Items.Clear();
		}

		public void AddRange(IEnumerable<T> items)
		{
			foreach (var item in items)
			{
				Add(item);
			}
		}

		#region Collection Overrides

		protected override void ClearItems()
		{
			foreach (var item in Items)
			{
				RemoveWrap(item, "ClearItems");
			}
			base.ClearItems();
		}

		protected override void InsertItem(int index, T item)
		{
			base.InsertItem(index, AddWrap(item, "InsertItem"));
		}

		protected override void RemoveItem(int index)
		{
			RemoveWrap(Items[index], "RemoveItem");
			base.RemoveItem(index);
		}

		protected override void SetItem(int index, T item)
		{
			var oldItem = Items[index];
			RemoveWrap(oldItem, "SetItem");
			base.SetItem(index, AddWrap(item, "SetItem"));
		}

		#endregion

		#region Private

		PropertyChangedEventHandler _handler;

		T AddWrap(T item, string _)
		{
			//Console.WriteLine("@@ new handler");
			_handler ??= new PropertyChangedEventHandler(TrapItem_PropertyChanged);
			//Console.WriteLine("@@ AddWrap {0} {1}", reason, item);
			item.PropertyChanged += _handler;
			return item;
		}

		T RemoveWrap(T item, string _)
		{
			//Console.WriteLine("@@ RemoveWrap {0} {1}", reason, item);
			item.PropertyChanged -= _handler;
			return item;
		}

		void TrapItem_PropertyChanged(object sender, PropertyChangedEventArgs e)
		{
			ItemPropertyChanged?.Invoke(sender, e);
		}

		#endregion
	}
	#endregion CLASS_END
}
